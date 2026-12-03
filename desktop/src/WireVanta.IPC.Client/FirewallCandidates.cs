using System.Globalization;
using WireVanta.Contracts.V1;

namespace WireVanta.IPC.Client;

public static class FirewallCandidates
{
    public delegate (string Path, long Created)? ReadImage(int processId, out string result);

    public static void Resolve(FirewallSnapshot snapshot, ReadImage readImage, Action<int, string>? report = null)
    {
        var resolved = snapshot.Applications.ToDictionary(item => item.ProcessId);
        if (snapshot.ObservedUtcMs > 0)
        {
            var observed = DateTimeOffset.FromUnixTimeMilliseconds(snapshot.ObservedUtcMs).ToFileTime();
            foreach (var pid in snapshot.CallerLookupPids)
            {
                var image = readImage(pid, out var result);
                if (image is { } actual)
                {
                    if (actual.Created > 0 && actual.Created <= observed)
                        resolved.TryAdd(pid, new FirewallApplicationCandidate
                        {
                            ProcessId = pid,
                            Name = Path.GetFileNameWithoutExtension(actual.Path),
                            CreatedFileTime = actual.Created.ToString(CultureInfo.InvariantCulture)
                        });
                    else result = "after-sample";
                }
                report?.Invoke(pid, result);
            }
        }

        // Keep the OS observation order across service-resolved and caller-resolved candidates.
        var candidates = snapshot.CandidateDiagnostics.Select(ObservedPid)
            .Concat(resolved.Keys).Distinct().Where(resolved.ContainsKey).Take(200).Select(pid => resolved[pid]).ToArray();
        snapshot.Applications.Clear();
        snapshot.Applications.AddRange(candidates);
        snapshot.CallerLookupPids.Clear();
        snapshot.CandidateDiagnostics.Clear();
    }

    private static int ObservedPid(string row)
    {
        var separator = row.IndexOf('=');
        return separator > 0 && int.TryParse(row.AsSpan(0, separator), NumberStyles.None,
            CultureInfo.InvariantCulture, out var pid) ? pid : 0;
    }
}
