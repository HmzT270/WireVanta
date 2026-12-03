using System.ComponentModel;
using System.Globalization;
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
        return Task.FromResult(ReadSnapshot());
    }

    internal FirewallSnapshot ReadSnapshot()
    {
        try
        {
            var view = firewall.Read();
            var reply = new FirewallSnapshot { Status = view.Status, CanModify = view.CanModify };
            reply.Rules.AddRange(view.Rules.Select(rule => new OwnedFirewallRule
            { Id = rule.Id.ToString("N"), Name = rule.Name, Enabled = rule.Enabled }));
            if (view.CanModify)
            {
                var frame = traffic.Current;
                reply.ObservedUtcMs = frame.ObservedUtcMs;
                foreach (var pid in ObservedProcesses(frame))
                {
                    if (firewall.ReadApplication(pid, out var result) is { } app)
                    {
                        if (WasRunningAt(frame, app.CreatedFileTime))
                            reply.Applications.Add(new FirewallApplicationCandidate
                            { ProcessId = pid, Name = app.Name, CreatedFileTime = app.CreatedFileTime.ToString(CultureInfo.InvariantCulture) });
                        else result = "after-sample";
                    }
                    else if (result == "open:5")
                    {
                        reply.CallerLookupPids.Add(pid);
                    }
                    reply.CandidateDiagnostics.Add(FormattableString.Invariant($"{pid}={result}"));
                    if (reply.CandidateDiagnostics.Count == 300) break;
                }
            }
            return reply;
        }
        catch (Exception ex) when (IsWindowsReadFailure(ex))
        {
            return new FirewallSnapshot { Status = "unavailable" };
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

    public override Task<FirewallTicket> Prepare(FirewallPrepare request, ServerCallContext context) =>
        PrepareForCaller(request, RequireReady(context), context.CancellationToken);

    internal async Task<FirewallTicket> PrepareForCaller(FirewallPrepare request, WindowsCaller caller, CancellationToken cancellationToken)
    {
        var ruleId = Guid.Empty;
        var created = 0L;
        var frame = traffic.Current;
        if (caller.SessionId == 0 || request.ProcessId < 0 ||
            (request.RuleId.Length > 0 && !Guid.TryParseExact(request.RuleId, "N", out ruleId)) ||
            (request.ProcessId > 0) == (ruleId != Guid.Empty) ||
            request.CallerImage.Length > 1024 ||
            (ruleId != Guid.Empty && (request.CreatedFileTime.Length != 0 || request.CallerImage.Length != 0)) ||
            (ruleId == Guid.Empty && (!long.TryParse(request.CreatedFileTime, NumberStyles.None, CultureInfo.InvariantCulture, out created) ||
                !WasRunningAt(frame, created) || !ObservedProcesses(frame).Contains(request.ProcessId))))
        {
            throw new RpcException(new Status(StatusCode.InvalidArgument, "INVALID_ARGUMENT"));
        }
        FirewallTarget target;
        try
        {
            target = firewall.ResolveTarget(request.ProcessId, ruleId, created, request.CallerImage);
        }
        catch (UnauthorizedAccessException)
        {
            throw LocalCaller.Denied();
        }
        catch (Exception ex) when (IsWindowsReadFailure(ex) || ex is ArgumentException)
        {
            throw new RpcException(new Status(StatusCode.FailedPrecondition, "CONFLICT"));
        }
        if (target.Exists && !await audit.KnowsTargetAsync(target.Id, cancellationToken))
        {
            throw new RpcException(new Status(StatusCode.FailedPrecondition, "CONFLICT"));
        }
        var operation = request.Enable ? NativeOperation.EnableOwnedFirewallRule : NativeOperation.DisableOwnedFirewallRule;
        var ticket = handoffs.Prepare(caller, new NativeOperationRequest(operation, target.Id, created, target.Path,
            target.OriginallyEnabled, target.Exists, request.ProcessId));
        var reply = ToTicket(ticket);
        reply.DisplayName = Path.GetFileName(target.Path);
        return reply;
    }

    private static IEnumerable<int> ObservedProcesses(TrafficFrame frame) =>
        (frame.ConnectionOwners ?? frame.Connections.Select(connection => connection.ProcessId))
        .Concat(frame.Applications.Select(app => app.ProcessId)).Where(pid => pid > 0).Distinct();

    private static bool WasRunningAt(TrafficFrame frame, long created) => frame.ObservedUtcMs > 0 && created > 0 &&
        created <= DateTimeOffset.FromUnixTimeMilliseconds(frame.ObservedUtcMs).ToFileTime();

    public override Task<FirewallResult> Authorize(FirewallTicket request, ServerCallContext context) =>
        Task.FromResult(handoffs.Authorize(request.Id, request.Token, RequireReady(context))
            ? Result("authorized") : throw LocalCaller.Denied());

    public override Task<FirewallParameters> Describe(FirewallId request, ServerCallContext context) =>
        Task.FromResult(Parameters(handoffs.Describe(request.Id, RequireReady(context)) ?? throw LocalCaller.Denied()));

    public override Task<FirewallTicket> Approve(FirewallId request, ServerCallContext context) =>
        Task.FromResult(ToTicket(handoffs.Approve(request.Id, RequireReady(context)) ?? throw LocalCaller.Denied()));

    public override Task<FirewallParameters> Claim(FirewallTicket request, ServerCallContext context) =>
        ClaimForCaller(request, RequireReady(context), context.CancellationToken);

    internal async Task<FirewallParameters> ClaimForCaller(FirewallTicket request, WindowsCaller caller, CancellationToken cancellationToken)
    {
        var approval = handoffs.ClaimAuthenticated(new OperationTicket(request.Id, request.Token), caller)
            ?? throw LocalCaller.Denied();
        var record = new FirewallAuditRecord(request.Id, approval.Requester.Sid, approval.Approver.Sid,
            approval.Approver.SessionId, approval.Request.TargetId,
            approval.Request.Operation == NativeOperation.EnableOwnedFirewallRule, approval.Request.OriginalEnabled,
            approval.Request.OriginallyExists,
            DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(), "needs-reconciliation");
        await audit.RecordClaimAsync(record, cancellationToken);
        return Parameters(approval);
    }

    public override Task<FirewallResult> Complete(FirewallCompletion request, ServerCallContext context) =>
        CompleteForCaller(request, RequireReady(context), context.CancellationToken);

    internal async Task<FirewallResult> CompleteForCaller(FirewallCompletion request, WindowsCaller caller, CancellationToken cancellationToken)
    {
        var record = await audit.FindAsync(request.Id, cancellationToken);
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
            if (!await audit.CompleteAsync(record.OperationId, outcome, cancellationToken))
            {
                outcome = (await audit.FindAsync(record.OperationId, cancellationToken))?.Outcome
                    ?? "needs-reconciliation";
            }
        }
        return Result(outcome);
    }

    public override Task<FirewallResult> Status(FirewallId request, ServerCallContext context) =>
        StatusForCaller(request, RequireReady(context), context.CancellationToken);

    internal async Task<FirewallResult> StatusForCaller(FirewallId request, WindowsCaller caller, CancellationToken cancellationToken)
    {
        var record = await audit.FindAsync(request.Id, cancellationToken);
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
        OriginallyExists = approval.Request.OriginallyExists,
        ProcessId = approval.Request.ProcessId,
        ProcessCreatedFileTime = approval.Request.Revision
    };
}
