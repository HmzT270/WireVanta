using System.ComponentModel;
using System.Runtime.InteropServices;
using Grpc.Core;
using WireVanta.Abstractions;
using WireVanta.Contracts.V1;

namespace WireVanta.IPC.Server;

internal sealed class FirewallEndpoint(IFirewallOperations firewall, IFirewallAuditStore audit,
    PrivilegeHandoffs handoffs, IServiceReadiness readiness, ITrafficReader traffic) : Firewall.FirewallBase
{
    public override Task<FirewallSnapshot> Get(FirewallRequest request, ServerCallContext context)
    {
        _ = RequireReady(context);
        try
        {
            var view = firewall.Read();
            var reply = new FirewallSnapshot { Status = view.Status, CanModify = view.CanModify };
            reply.Rules.AddRange(view.Rules.Select(rule => new OwnedFirewallRule
            { Id = rule.Id.ToString("N"), Name = rule.Name, Enabled = rule.Enabled }));
            return Task.FromResult(reply);
        }
        catch (Exception ex) when (IsWindowsReadFailure(ex))
        {
            return Task.FromResult(new FirewallSnapshot { Status = "unavailable" });
        }
    }

    public override async Task<SecurityTimeline> Security(FirewallRequest request, ServerCallContext context)
    {
        var caller = RequireReady(context);
        var since = DateTimeOffset.UtcNow.AddHours(-24).ToUnixTimeMilliseconds();
        var rows = await audit.ReadObservationsAsync(caller.Sid, since, context.CancellationToken);
        var result = new SecurityTimeline();
        result.Events.AddRange(rows.Select(row => new SecurityEvent
        {
            Kind = row.Kind,
            Label = row.Label,
            ObservedUtcMs = row.ObservedUtcMs
        }));
        return result;
    }

    public override async Task<FirewallTicket> Prepare(FirewallPrepare request, ServerCallContext context)
    {
        var caller = RequireReady(context);
        var ruleId = Guid.Empty;
        if (caller.SessionId == 0 || request.ProcessId < 0 ||
            (request.RuleId.Length > 0 && !Guid.TryParseExact(request.RuleId, "N", out ruleId)) ||
            (request.ProcessId > 0) == (ruleId != Guid.Empty) ||
            (ruleId == Guid.Empty && !traffic.Current.Applications.Any(app => app.ProcessId == request.ProcessId)))
        {
            throw new RpcException(new Status(StatusCode.InvalidArgument, "INVALID_ARGUMENT"));
        }
        FirewallTarget target;
        try
        {
            target = firewall.ResolveTarget(request.ProcessId, ruleId);
        }
        catch (UnauthorizedAccessException)
        {
            throw LocalCaller.Denied();
        }
        catch (Exception ex) when (IsWindowsReadFailure(ex) || ex is ArgumentException)
        {
            throw new RpcException(new Status(StatusCode.FailedPrecondition, "CONFLICT"));
        }
        if (target.Exists && !await audit.KnowsTargetAsync(target.Id, context.CancellationToken))
        {
            throw new RpcException(new Status(StatusCode.FailedPrecondition, "CONFLICT"));
        }
        var operation = request.Enable ? NativeOperation.EnableOwnedFirewallRule : NativeOperation.DisableOwnedFirewallRule;
        var ticket = handoffs.Prepare(caller, new NativeOperationRequest(operation, target.Id, 0, target.Path,
            target.OriginallyEnabled, target.Exists));
        var reply = ToTicket(ticket);
        reply.DisplayName = Path.GetFileName(target.Path);
        return reply;
    }

    public override Task<FirewallResult> Authorize(FirewallTicket request, ServerCallContext context) =>
        Task.FromResult(handoffs.Authorize(request.Id, request.Token, RequireReady(context))
            ? Result("authorized") : throw LocalCaller.Denied());

    public override Task<FirewallParameters> Describe(FirewallId request, ServerCallContext context) =>
        Task.FromResult(Parameters(handoffs.Describe(request.Id, RequireReady(context)) ?? throw LocalCaller.Denied()));

    public override Task<FirewallTicket> Approve(FirewallId request, ServerCallContext context) =>
        Task.FromResult(ToTicket(handoffs.Approve(request.Id, RequireReady(context)) ?? throw LocalCaller.Denied()));

    public override async Task<FirewallParameters> Claim(FirewallTicket request, ServerCallContext context)
    {
        var approval = handoffs.ClaimAuthenticated(new OperationTicket(request.Id, request.Token), RequireReady(context))
            ?? throw LocalCaller.Denied();
        var record = new FirewallAuditRecord(request.Id, approval.Requester.Sid, approval.Approver.Sid,
            approval.Approver.SessionId, approval.Request.TargetId,
            approval.Request.Operation == NativeOperation.EnableOwnedFirewallRule, approval.Request.OriginalEnabled,
            approval.Request.OriginallyExists,
            DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(), "needs-reconciliation");
        await audit.RecordClaimAsync(record, context.CancellationToken);
        return Parameters(approval);
    }

    public override async Task<FirewallResult> Complete(FirewallCompletion request, ServerCallContext context)
    {
        var caller = RequireReady(context);
        var record = await audit.FindAsync(request.Id, context.CancellationToken);
        if (record is null || !caller.ElevatedAdministrator || caller.Sid != record.ApproverSid || caller.SessionId != record.SessionId)
        {
            throw LocalCaller.Denied();
        }
        if (record.Outcome != "needs-reconciliation")
        {
            return Result(record.Outcome);
        }

        var outcome = "needs-reconciliation";
        try
        {
            if (request.Outcome is "applied" or "unchanged" &&
                firewall.Verify(record.Target, record.RequestedEnabled, record.OriginalExists || record.RequestedEnabled))
                outcome = "verified";
            else if (request.Outcome == "rolled-back" && firewall.Verify(record.Target, record.OriginalEnabled, record.OriginalExists))
                outcome = "rolled-back";
            else if (request.Outcome == "policy-restricted" && firewall.Read().Status == "policy-restricted")
                outcome = "policy-restricted";
            else if (request.Outcome == "conflict" && !firewall.Verify(record.Target, record.OriginalEnabled, record.OriginalExists))
                outcome = "conflict";
        }
        catch (Exception ex) when (IsWindowsReadFailure(ex))
        {
            // Retain the existing reconciliation record when readback is unavailable.
        }
        if (outcome != "needs-reconciliation")
        {
            if (!await audit.CompleteAsync(record.OperationId, outcome, context.CancellationToken))
            {
                outcome = (await audit.FindAsync(record.OperationId, context.CancellationToken))?.Outcome
                    ?? "needs-reconciliation";
            }
        }
        return Result(outcome);
    }

    public override async Task<FirewallResult> Status(FirewallId request, ServerCallContext context)
    {
        var caller = RequireReady(context);
        var record = await audit.FindAsync(request.Id, context.CancellationToken);
        return record is null ? Result("pending") : record.RequesterSid == caller.Sid && record.SessionId == caller.SessionId
            ? Result(record.Outcome) : throw LocalCaller.Denied();
    }

    public override Task<FirewallResult> Cancel(FirewallId request, ServerCallContext context) =>
        Task.FromResult(handoffs.Cancel(request.Id, RequireReady(context))
            ? Result("cancelled") : throw new RpcException(new Status(StatusCode.FailedPrecondition, "CONFLICT")));

    private WindowsCaller RequireReady(ServerCallContext context)
    {
        var caller = LocalCaller.Read(context);
        return readiness.State == "ready" ? caller : throw new RpcException(new Status(StatusCode.Unavailable, "UNAVAILABLE"));
    }

    private static FirewallResult Result(string state) => new() { Outcome = state };
    private static FirewallTicket ToTicket(OperationTicket ticket) => new() { Id = ticket.Id, Token = ticket.Token };
    private static bool IsWindowsReadFailure(Exception ex) => ex is COMException or Win32Exception or InvalidOperationException
        or UnauthorizedAccessException or Microsoft.CSharp.RuntimeBinder.RuntimeBinderException;

    private static FirewallParameters Parameters(OperationApproval approval) => new()
    {
        RuleId = approval.Request.TargetId.ToString("N"),
        Target = approval.Request.TargetPath,
        RequesterSid = approval.Requester.Sid,
        Enable = approval.Request.Operation == NativeOperation.EnableOwnedFirewallRule,
        OriginallyEnabled = approval.Request.OriginalEnabled,
        OriginallyExists = approval.Request.OriginallyExists
    };
}
