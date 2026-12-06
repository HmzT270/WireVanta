using System.Security.Principal;
using WireVanta.Platform.Windows;
using Xunit;

namespace WireVanta.Service.Tests;

public sealed class ReadersClaimTests
{
    private static readonly SecurityIdentifier User = new("S-1-5-21-11-22-33-1001");
    private static readonly SecurityIdentifier Admin = new("S-1-5-21-11-22-33-1002");
    private static readonly SecurityIdentifier Group = new("S-1-5-21-11-22-33-1003");
    private static readonly SecurityIdentifier Other = new("S-1-5-21-11-22-33-1004");
    private static readonly ReadersBinding Binding = new(User, Admin, Group, 2, 234, 1234567);

    [Theory]
    [InlineData("requester")]
    [InlineData("approver")]
    [InlineData("group")]
    [InlineData("session")]
    [InlineData("pid")]
    [InlineData("recycled")]
    public void ChangesInWindowsEvidenceInvalidateTheWholeClaim(string field)
    {
        var current = field switch
        {
            "requester" => Binding with { Requester = Other },
            "approver" => Binding with { Approver = Other },
            "group" => Binding with { Group = Other },
            "session" => Binding with { Session = 3 },
            "pid" => Binding with { ProcessId = 235 },
            _ => Binding with { CreatedFileTime = 1234568 }
        };
        using var claim = new ReadersClaim(Binding, new Clock());
        var token = claim.ReadToken();
        Assert.False(claim.TryConsume(token, current));
        Assert.False(claim.TryConsume(token, Binding));
    }

    [Fact]
    public void ExpiredCancelledAndModifiedClaimsCannotBeReplayed()
    {
        var clock = new Clock();
        using var expiring = new ReadersClaim(Binding, clock);
        var original = expiring.ReadToken();
        Assert.Equal(32, original.Length);
        clock.Advance(TimeSpan.FromSeconds(30));
        Assert.False(expiring.TryConsume(original, Binding));

        using var cancelled = new ReadersClaim(Binding, clock);
        var beforeCancel = cancelled.ReadToken();
        cancelled.Dispose();
        Assert.Empty(cancelled.ReadToken());
        Assert.False(cancelled.TryConsume(beforeCancel, Binding));

        using var modified = new ReadersClaim(Binding, clock);
        var captured = modified.ReadToken();
        captured[0] ^= 1;
        Assert.False(modified.TryConsume(captured, Binding));

        var sameUser = Binding with { Approver = User };
        using var improper = new ReadersClaim(sameUser, clock);
        Assert.False(improper.TryConsume(improper.ReadToken(), sameUser));
    }

    [Fact]
    public async Task OnlyOneConcurrentValidClaimIsAccepted()
    {
        using var claim = new ReadersClaim(Binding, new Clock());
        var token = claim.ReadToken();
        var results = await Task.WhenAll(Enumerable.Range(0, 8).Select(_ => Task.Run(() => claim.TryConsume(token, Binding))))
            .WaitAsync(TimeSpan.FromSeconds(5));
        Assert.Single(results, result => result);
        Assert.Empty(claim.ReadToken());
    }

    [Fact]
    public void MembershipPreservesExistingUsersAndRequiresIndependentReadback()
    {
        var members = new HashSet<SecurityIdentifier> { Other };
        var operations = 0;
        bool ReadMembership(SecurityIdentifier group, SecurityIdentifier user)
        {
            Assert.Equal(Group, group);
            return members.Contains(user);
        }
        Assert.True(InstallerReaders.GrantVerifiedReader(Group, Other, () => Group, ReadMembership, _ => operations++));
        Assert.Equal(0, operations);
        Assert.False(InstallerReaders.GrantVerifiedReader(Group, User, () => Group, ReadMembership, _ => operations++));
        Assert.Equal(1, operations);
        Assert.True(InstallerReaders.GrantVerifiedReader(Group, User, () => Group, ReadMembership, user =>
        {
            Assert.Equal(User, user);
            members.Add(user);
        }));
        Assert.Contains(Other, members);
    }

    [Fact]
    public void AChangedGroupOrNonAccountSidCannotAuthorizeMembership()
    {
        var observed = 0;
        var writes = 0;
        Assert.False(InstallerReaders.GrantVerifiedReader(Group, User, () => ++observed == 1 ? Group : Other,
            (_, _) => false, _ => writes++));
        var everyone = new SecurityIdentifier(WellKnownSidType.WorldSid, null);
        Assert.False(InstallerReaders.GrantVerifiedReader(Group, everyone, () => Group, (_, _) => false, _ => writes++));
        Assert.Equal(0, writes);
    }

    [Fact]
    public void MembershipIsUnconfirmedWhenOwnershipChangesAfterTheWrite()
    {
        var owner = Group;
        var written = false;
        var confirmed = InstallerReaders.GrantVerifiedReader(Group, User, () => owner,
            (_, _) =>
            {
                Assert.False(written);
                return false;
            },
            _ =>
            {
                written = true;
                owner = Other;
            });
        Assert.True(written);
        Assert.False(confirmed);
    }

    [Fact]
    public void DifferentGroupOwnershipRejectsBeforeReadingOrWritingMembership()
    {
        var membershipReads = 0;
        var writes = 0;
        Assert.False(InstallerReaders.GrantVerifiedReader(Group, User, () => Other,
            (_, _) => ++membershipReads > 0, _ => writes++));
        Assert.Equal(0, membershipReads);
        Assert.Equal(0, writes);
    }

    [Fact]
    public void UnavailableIndependentMembershipReadbackDoesNotConfirmGrant()
    {
        var writes = 0;
        var failure = new InvalidOperationException("Membership readback unavailable.");
        var error = Assert.Throws<InvalidOperationException>(() =>
            InstallerReaders.GrantVerifiedReader(Group, User, () => Group,
                (_, _) => writes == 0 ? false : throw failure, _ => writes++));
        Assert.Same(failure, error);
        Assert.Equal(1, writes);
    }

    private sealed class Clock : TimeProvider
    {
        private long ticks;
        public override long TimestampFrequency => TimeSpan.TicksPerSecond;
        public override long GetTimestamp() => ticks;
        public void Advance(TimeSpan duration) => ticks += duration.Ticks;
    }
}
