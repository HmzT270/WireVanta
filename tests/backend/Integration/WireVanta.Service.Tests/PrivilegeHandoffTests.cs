using WireVanta.IPC.Server;
using Xunit;

namespace WireVanta.Service.Tests;

public sealed class PrivilegeHandoffTests
{
    private static readonly WindowsCaller Requester = new("S-1-5-21-1001", 3, false);
    private static readonly WindowsCaller Admin = new("S-1-5-21-1002", 3, true);

    [Fact]
    public void RequiresIndependentSameSessionApprovalAndOneTimeUse()
    {
        var approvals = new PrivilegeHandoffs(TimeProvider.System);
        var request = new NativeOperationRequest(NativeOperation.DisableOwnedFirewallRule, Guid.NewGuid(), 17,
            @"C:\Test\fixture.exe", true, true);
        var prepared = approvals.Prepare(Requester, request);
        Assert.Equal(32, prepared.Id.Length);
        Assert.Equal(64, prepared.Token.Length);
        Assert.Null(approvals.Approve(prepared.Id, Admin));
        Assert.False(approvals.Authorize(prepared.Id, prepared.Token, Admin));
        Assert.False(approvals.Authorize(prepared.Id, new string('0', 64), Requester));
        Assert.True(approvals.Authorize(prepared.Id, prepared.Token, Requester));
        Assert.False(approvals.Authorize(prepared.Id, prepared.Token, Requester));
        Assert.Null(approvals.Approve(prepared.Id, Admin with { SessionId = 4 }));
        Assert.Null(approvals.Describe(prepared.Id, Admin with { SessionId = 4 }));
        Assert.Null(approvals.Approve(prepared.Id, Admin with { ElevatedAdministrator = false }));
        Assert.Equal(request, approvals.Describe(prepared.Id, Admin)?.Request);
        var approved = Assert.IsType<OperationTicket>(approvals.Approve(prepared.Id, Admin));
        Assert.Null(approvals.Claim(approved, Admin with { Sid = "S-1-5-21-1234" }));
        Assert.Equal(request, approvals.Claim(approved, Admin));
        Assert.Null(approvals.Claim(approved, Admin));
    }

    [Fact]
    public void RejectsNonInteractiveCallersAndUndefinedActions()
    {
        var approvals = new PrivilegeHandoffs(TimeProvider.System);
        var request = new NativeOperationRequest(NativeOperation.EnableOwnedFirewallRule, Guid.NewGuid(), 0);
        Assert.Throws<ArgumentException>(() => approvals.Prepare(Requester with { SessionId = 0 }, request));
        Assert.Throws<ArgumentException>(() => approvals.Prepare(Requester, request with { Operation = (NativeOperation)99 }));
    }

    [Fact]
    public void RejectsExpiredAndCancelledHandoffs()
    {
        var clock = new ManualClock();
        var approvals = new PrivilegeHandoffs(clock);
        var request = new NativeOperationRequest(NativeOperation.EnableOwnedFirewallRule, Guid.NewGuid(), 0);
        var prepared = approvals.Prepare(Requester, request);
        clock.UtcNow = clock.UtcNow.AddSeconds(121);
        Assert.False(approvals.Authorize(prepared.Id, prepared.Token, Requester));

        prepared = approvals.Prepare(Requester, request);
        Assert.True(approvals.Authorize(prepared.Id, prepared.Token, Requester));
        var approved = Assert.IsType<OperationTicket>(approvals.Approve(prepared.Id, Admin));
        clock.UtcNow = clock.UtcNow.AddSeconds(31);
        Assert.Null(approvals.Claim(approved, Admin));
        Assert.False(approvals.Cancel(prepared.Id, Admin));
        Assert.True(approvals.Cancel(prepared.Id, Requester));
    }

    [Fact]
    public void ConcurrentReplaysHaveOnlyOneWinnerAndCancellationInvalidatesAnApprovedTicket()
    {
        var approvals = new PrivilegeHandoffs(new ManualClock());
        var request = new NativeOperationRequest(NativeOperation.EnableOwnedFirewallRule, Guid.NewGuid(), 0);
        var prepared = approvals.Prepare(Requester, request);
        Assert.Equal(1, WinCount(() => approvals.Authorize(prepared.Id, prepared.Token, Requester)));
        var approved = Assert.IsType<OperationTicket>(approvals.Approve(prepared.Id, Admin));
        Assert.Null(approvals.Approve(prepared.Id, Admin));
        Assert.Null(approvals.Claim(approved with { Token = prepared.Token }, Admin));
        Assert.Equal(1, WinCount(() => approvals.Claim(approved, Admin) == request));

        prepared = approvals.Prepare(Requester, request);
        Assert.True(approvals.Authorize(prepared.Id, prepared.Token, Requester));
        approved = Assert.IsType<OperationTicket>(approvals.Approve(prepared.Id, Admin));
        Assert.True(approvals.Cancel(prepared.Id, Requester));
        Assert.Null(approvals.Claim(approved, Admin));
    }

    private static int WinCount(Func<bool> attempt)
    {
        var winners = 0;
        Parallel.For(0, 8, _ =>
        {
            if (attempt()) Interlocked.Increment(ref winners);
        });
        return winners;
    }

    private sealed class ManualClock : TimeProvider
    {
        public DateTimeOffset UtcNow { get; set; } = DateTimeOffset.UnixEpoch;
        public override DateTimeOffset GetUtcNow() => UtcNow;
    }
}
