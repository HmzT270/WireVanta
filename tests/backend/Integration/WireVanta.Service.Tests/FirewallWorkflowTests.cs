using System.ComponentModel;
using System.Globalization;
using Grpc.Core;
using WireVanta.Abstractions;
using WireVanta.Contracts.V1;
using WireVanta.IPC.Server;
using WireVanta.Persistence;
using WireVanta.Service;
using Xunit;

namespace WireVanta.Service.Tests;

public sealed class FirewallWorkflowTests : IDisposable
{
    private static readonly WindowsCaller Reader = new("reader-sid", 2, false);
    private static readonly WindowsCaller Approver = new("different-admin-sid", 2, true);
    private static readonly DateTimeOffset Observed = DateTimeOffset.FromUnixTimeSeconds(1700000000);
    private static readonly CancellationToken Token = CancellationToken.None;
    private readonly string root = Path.Combine(Path.GetTempPath(), "WireVanta firewall " + Guid.NewGuid().ToString("N"));
    private readonly TestPolicy policy = new();
    private readonly PrivilegeHandoffs handoffs = new(TimeProvider.System);
    private readonly TrafficFrame frame = new(Observed.ToUnixTimeMilliseconds(), [], [],
        [new(42, "TCP", "127.0.0.1", 23456, null, null, "Listen")], "ready", "unavailable", "ready", 0);

    [Fact]
    public async Task OnlyAccessDeniedObservedCandidatesCanBeResolvedByTheDesktop()
    {
        using var store = new SqliteStore(root);
        await store.InitializeAsync(Token);
        var sample = frame with
        {
            Connections = [],
            ConnectionOwners = [43, 44]
        };
        var endpoint = new FirewallEndpoint(policy, store, handoffs, new ServiceReadiness(), new FrameReader(sample));
        var snapshot = endpoint.ReadSnapshot();
        Assert.Empty(snapshot.Applications);
        Assert.Equal(43, Assert.Single(snapshot.CallerLookupPids));
        Assert.Contains("43=open:5", snapshot.CandidateDiagnostics);
        Assert.Contains("44=path-policy", snapshot.CandidateDiagnostics);
        Assert.Equal(frame.ObservedUtcMs, snapshot.ObservedUtcMs);
        var request = new FirewallPrepare { ProcessId = 43, CreatedFileTime = FileTime, CallerImage = policy.Path, Enable = true };
        var ticket = await endpoint.PrepareForCaller(request, Reader, Token);
        Assert.True(handoffs.Authorize(ticket.Id, ticket.Token, Reader));
        request.CallerImage = @"C:\Fixtures\replacement.exe";
        var frozen = Assert.IsType<OperationApproval>(handoffs.Describe(ticket.Id, Approver));
        Assert.Equal((43, policy.Created, policy.Path), (frozen.Request.ProcessId, frozen.Request.Revision, frozen.Request.TargetPath));
        request.ProcessId = 45;
        await Denied(StatusCode.InvalidArgument, () => endpoint.PrepareForCaller(request, Reader, Token));
    }

    [Fact]
    public async Task ARealStoreRecordsOneClaimAndRequiresIndependentReadback()
    {
        using var store = new SqliteStore(root);
        await store.InitializeAsync(Token);
        var endpoint = Endpoint(store);
        var candidate = Assert.Single(endpoint.ReadSnapshot().Applications);
        Assert.Equal(42, candidate.ProcessId);
        Assert.Equal("sample", candidate.Name);
        Assert.Equal(FileTime, candidate.CreatedFileTime);

        var process = new FirewallPrepare { ProcessId = 42, CreatedFileTime = candidate.CreatedFileTime, Enable = true };
        var unobserved = process.Clone();
        unobserved.ProcessId = 99;
        await Denied(StatusCode.InvalidArgument, () => endpoint.PrepareForCaller(unobserved, Reader, Token));
        await Denied(StatusCode.InvalidArgument, () => endpoint.PrepareForCaller(new FirewallPrepare { ProcessId = 42 }, Reader, Token));
        await Denied(StatusCode.FailedPrecondition, () => endpoint.PrepareForCaller(new FirewallPrepare
        { ProcessId = 42, CreatedFileTime = (policy.Created - 1).ToString(CultureInfo.InvariantCulture), Enable = true }, Reader, Token));

        var ticket = await endpoint.PrepareForCaller(process, Reader, Token);
        Assert.Equal("sample.exe", ticket.DisplayName);
        var key = new FirewallId { Id = ticket.Id };
        Assert.Equal("pending", (await endpoint.StatusForCaller(key, Reader, Token)).Outcome);
        Assert.True(handoffs.Authorize(ticket.Id, ticket.Token, Reader));
        var approval = Assert.IsType<OperationTicket>(handoffs.Approve(ticket.Id, Approver));
        var execution = new FirewallTicket { Id = approval.Id, Token = approval.Token };
        await Denied(StatusCode.PermissionDenied, () => endpoint.ClaimForCaller(execution, Approver with { SessionId = 3 }, Token));
        var claimed = await endpoint.ClaimForCaller(execution, Approver, Token);
        Assert.Equal(policy.Target, Guid.ParseExact(claimed.RuleId, "N"));
        Assert.Equal(policy.Path, claimed.Target);
        Assert.Equal(42, claimed.ProcessId);
        Assert.Equal(policy.Created, claimed.ProcessCreatedFileTime);
        Assert.Equal(Reader.Sid, claimed.RequesterSid);
        Assert.True(claimed.Enable);
        await Denied(StatusCode.PermissionDenied, () => endpoint.ClaimForCaller(execution, Approver, Token));
        await Denied(StatusCode.PermissionDenied, () => endpoint.StatusForCaller(key, Approver, Token));

        var complete = new FirewallCompletion { Id = ticket.Id, Outcome = "applied" };
        await Denied(StatusCode.PermissionDenied, () => endpoint.CompleteForCaller(complete, Reader, Token));
        Assert.Equal("needs-reconciliation", (await endpoint.CompleteForCaller(complete, Approver, Token)).Outcome);
        Assert.False(await store.KnowsTargetAsync(policy.Target, Token));
        policy.Exists = true;
        policy.Enabled = true;
        Assert.Equal("verified", (await endpoint.CompleteForCaller(complete, Approver, Token)).Outcome);
        Assert.Equal("verified", (await endpoint.CompleteForCaller(complete, Approver, Token)).Outcome);
        Assert.Equal("verified", (await endpoint.StatusForCaller(key, Reader, Token)).Outcome);
        Assert.True(await store.KnowsTargetAsync(policy.Target, Token));
        var item = Assert.IsType<FirewallAuditRecord>(await store.FindAsync(ticket.Id, Token));
        Assert.Equal((Reader.Sid, Approver.Sid, 2u), (item.RequesterSid, item.ApproverSid, item.SessionId));
    }

    [Theory]
    [InlineData("rolled-back", false, "ready")]
    [InlineData("conflict", true, "ready")]
    [InlineData("policy-restricted", false, "policy-restricted")]
    public async Task ReadsBackOtherOutcomesAndRejectsUnownedRules(string outcome, bool exists, string policyStatus)
    {
        using var store = new SqliteStore(root);
        await store.InitializeAsync(Token);
        var endpoint = Endpoint(store);
        policy.Exists = true;
        await Denied(StatusCode.FailedPrecondition, () => endpoint.PrepareForCaller(
            new FirewallPrepare { RuleId = policy.Target.ToString("N") }, Reader, Token));
        var record = new FirewallAuditRecord("claimed", Reader.Sid, Approver.Sid, 2, policy.Target, true, false, false,
            Observed.ToUnixTimeMilliseconds(), "needs-reconciliation");
        await store.RecordClaimAsync(record, Token);
        policy.Exists = exists;
        policy.Status = policyStatus;
        Assert.Equal(outcome, (await endpoint.CompleteForCaller(
            new FirewallCompletion { Id = record.OperationId, Outcome = outcome }, Approver, Token)).Outcome);

        policy.FailReads = true;
        Assert.Equal("unavailable", endpoint.ReadSnapshot().Status);
        await Denied(StatusCode.PermissionDenied, () => endpoint.PrepareForCaller(new FirewallPrepare
        { ProcessId = 42, CreatedFileTime = FileTime, Enable = true }, Reader, Token));
    }

    private static async Task Denied(StatusCode expected, Func<Task> call) =>
        Assert.Equal(expected, (await Assert.ThrowsAsync<RpcException>(call)).StatusCode);

    private string FileTime => policy.Created.ToString(CultureInfo.InvariantCulture);
    private FirewallEndpoint Endpoint(SqliteStore store) => new(policy, store, handoffs, new ServiceReadiness(), new FrameReader(frame));

    public void Dispose()
    {
        if (Directory.Exists(root)) Directory.Delete(root, true);
    }

    private sealed record FrameReader(TrafficFrame Current) : ITrafficReader;

    private sealed class TestPolicy : IFirewallOperations
    {
        public Guid Target { get; } = Guid.NewGuid();
        public long Created { get; } = Observed.AddSeconds(-2).ToFileTime();
        public string Path { get; } = @"C:\Fixtures\sample.exe";
        public bool Enabled { get; set; }
        public bool Exists { get; set; }
        public bool FailReads { get; set; }
        public string Status { get; set; } = "ready";
        public FirewallOverview Read() => FailReads ? throw new Win32Exception(5) : new(Status, Status == "ready", []);
        public FirewallApplication? ReadApplication(int processId, out string result)
        {
            result = processId switch { 42 => "verified", 43 => "open:5", _ => "path-policy" };
            return processId == 42 ? new(42, "sample", Created) : null;
        }
        public FirewallTarget ResolveTarget(int processId, Guid ruleId, long createdFileTime = 0, string callerImage = "")
        {
            if (FailReads) throw new UnauthorizedAccessException();
            if (ruleId != Target && (createdFileTime != Created ||
                !(processId == 42 || processId == 43 && callerImage == Path))) throw new ArgumentException();
            return new(Target, Path, Enabled, Exists);
        }
        public bool Verify(Guid ruleId, bool expectedEnabled, bool expectedExists) =>
            ruleId == Target && Exists == expectedExists && Enabled == expectedEnabled;
    }
}
