using System.Globalization;
using WireVanta.Contracts.V1;
using WireVanta.IPC.Client;
using WireVanta.Platform.Windows;
using Xunit;

namespace WireVanta.Service.Tests;

public sealed class FirewallCandidatesTests
{
    [Fact]
    public void SharedResolverUsesTheActualProcessImageAndItsExactCreationTime()
    {
        var pid = Environment.ProcessId;
        var snapshot = new FirewallSnapshot { ObservedUtcMs = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(), CanModify = true };
        snapshot.CallerLookupPids.Add(pid);
        snapshot.CandidateDiagnostics.Add($"{pid}=open:5");
        var records = new List<(int Pid, string Result)>();
        FirewallCandidates.Resolve(snapshot, FirewallPolicy.ReadRunningImage, (target, status) => records.Add((target, status)));

        var candidate = Assert.Single(snapshot.Applications);
        Assert.Equal(pid, candidate.ProcessId);
        Assert.Equal((pid, "verified"), Assert.Single(records));
        Assert.True(FirewallPolicy.MatchesRunningImage(pid,
            long.Parse(candidate.CreatedFileTime, CultureInfo.InvariantCulture), Environment.ProcessPath!));
        Assert.Empty(snapshot.CallerLookupPids);
        Assert.Empty(snapshot.CandidateDiagnostics);
    }

    [Fact]
    public void PrioritizesWindowsObservationOrderAndKeepsReactPayloadWithinItsLimit()
    {
        var observed = DateTimeOffset.UtcNow;
        var snapshot = new FirewallSnapshot { ObservedUtcMs = observed.ToUnixTimeMilliseconds() };
        snapshot.CallerLookupPids.AddRange([301, 302, 303]);
        snapshot.CandidateDiagnostics.AddRange(["301=open:5", "302=open:5", "303=open:5"]);
        snapshot.Applications.AddRange(Enumerable.Range(1, 200).Select(pid => new FirewallApplicationCandidate
        {
            ProcessId = pid,
            Name = "existing",
            CreatedFileTime = "1"
        }));
        var reasons = new List<string>();
        FirewallCandidates.Resolve(snapshot, ReadImage, (_, outcome) => reasons.Add(outcome));
        Assert.Equal(200, snapshot.Applications.Count);
        Assert.Equal(301, snapshot.Applications[0].ProcessId);
        Assert.DoesNotContain(snapshot.Applications, app => app.ProcessId is 200 or 302 or 303);
        Assert.Equal(new[] { "verified", "after-sample", "open:5" }, reasons);

        (string Path, long Created)? ReadImage(int pid, out string result)
        {
            result = pid == 303 ? "open:5" : "verified";
            if (pid == 303) return null;
            return (@"C:\Apps\worker.exe", (pid == 302 ? observed.AddSeconds(1) : observed.AddSeconds(-1)).ToFileTime());
        }
    }
}
