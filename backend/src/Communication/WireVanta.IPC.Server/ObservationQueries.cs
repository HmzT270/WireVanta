using System.ComponentModel;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Grpc.Core;
using WireVanta.Abstractions;
using WireVanta.Contracts.V1;

namespace WireVanta.IPC.Server;

internal sealed class ObservationQueries(TimeProvider clock)
{
    private readonly ObservationPages<ApplicationGroup> applicationPages = new(clock, 2 * 1024 * 1024);
    private readonly ObservationPages<ConnectionRow> connectionPages = new(clock, 6 * 1024 * 1024);

    internal ApplicationPage Applications(ObservationQuery request, string sid, ITrafficReader traffic, IApplicationMetadata? metadata)
    {
        var query = Validate(request, applications: true);
        var page = applicationPages.Read(sid, query.Key, query.Size, request.Cursor, () =>
        {
            var frame = traffic.Current;
            var observed = frame.ObservedProcesses ??
                frame.Applications.Select(row =>
                    new AppProcessTraffic(row.ProcessId, row.Name, 0, row.Download, row.Upload)).ToArray();
            var grouped = observed.Select(row =>
            {
                var verified = metadata?.FindOrSchedule(row);
                var id = verified?.Id ?? RowId(FormattableString.Invariant($"process\u001f{row.ProcessId}\u001f{row.CreatedFileTime}\u001f{row.Name}"));
                return (Id: id, Label: verified?.DisplayName ?? row.Name, Verified: verified is not null, Process: row);
            }).GroupBy(row => row.Id);
            var observedCount = 0;
            var rows = new List<ApplicationGroup>();
            foreach (var group in grouped)
            {
                observedCount++;
                var first = group.First();
                if (query.Search.Length > 0 &&
                    !group.Any(row => Matches(query.Search, row.Label, row.Process.Name, Number(row.Process.ProcessId)))) continue;
                var processes = group.Select(row => row.Process).OrderBy(row => row.ProcessId).ThenBy(row => row.CreatedFileTime).ToArray();
                rows.Add(new ApplicationGroup(group.Key, first.Label, first.Verified,
                    processes.Length, processes.Sum(row => row.Download), processes.Sum(row => row.Upload), processes.Take(16).ToArray()));
            }
            var ranked = request.Sort == "name"
                ? rows.OrderBy(row => row.Name, StringComparer.OrdinalIgnoreCase)
                : rows.OrderByDescending(row => (ulong)row.Download + (ulong)row.Upload);
            var matched = ranked.ThenBy(row => row.Processes[0].ProcessId).ThenBy(row => row.Id, StringComparer.Ordinal).ToArray();
            return new(frame.ObservedUtcMs, observedCount, matched, frame.ApplicationsTruncated,
                frame.AttributionStatus, matched.Sum(row => 144 + row.Name.Length * 2 + row.Processes.Count * 80));
        });
        var result = new ApplicationPage { Info = Describe(page) };
        foreach (var row in page.Rows)
        {
            var item = new ObservedApplication
            {
                Id = row.Id,
                MetadataVerified = row.Verified,
                ProcessCount = (uint)row.ProcessCount,
                Application = ToApplication(new AppTraffic(row.ProcessCount == 1 ? row.Processes[0].ProcessId : 0, row.Name, row.Download, row.Upload))
            };
            if (row.Verified && metadata?.ReadIcon(row.Id) is { } icon) item.IconData = icon;
            item.Processes.AddRange(row.Processes.Select(process => new ObservedProcess
            {
                ProcessId = process.ProcessId,
                CreatedFileTime = process.CreatedFileTime,
                DownloadBytes = process.Download.ToString(CultureInfo.InvariantCulture),
                UploadBytes = process.Upload.ToString(CultureInfo.InvariantCulture)
            }));
            result.Items.Add(item);
        }
        return result;
    }

    internal ConnectionPage Connections(ObservationQuery request, string sid, ITrafficReader traffic,
        IConnectionObservationSource? source, IApplicationMetadata? metadata = null)
    {
        var query = Validate(request, applications: false);
        var page = connectionPages.Read(sid, query.Key, query.Size, request.Cursor, () =>
        {
            var frame = traffic.Current;
            if (frame.ConnectionStatus != "ready")
                return new ObservationWindow<ConnectionRow>(frame.ObservedUtcMs, 0, [], false, frame.ConnectionStatus, 0);
            ConnectionObservation observation;
            try
            {
                observation = source?.Read() ?? throw new InvalidOperationException();
            }
            catch (Exception ex) when (ex is Win32Exception or InvalidOperationException)
            {
                return new(frame.ObservedUtcMs, 0, [], false, "unavailable", 0);
            }

            var rows = observation.Connections.Where(row =>
                (request.Protocol.Length == 0 || row.Protocol == request.Protocol) &&
                (request.Family.Length == 0 || (row.LocalAddress.Contains(':') ? "6" : "4") == request.Family) &&
                (!request.ListenersOnly || row.State == "Listen" || row.Protocol == "UDP") &&
                Matches(query.Search, row.Protocol, row.LocalAddress, row.RemoteAddress, row.State,
                    Number(row.LocalPort), Number(row.RemotePort), Number(row.ProcessId)));
            var ranked = request.Sort == "pid"
                ? rows.OrderBy(row => row.ProcessId)
                : rows.OrderBy(row => row.Protocol, StringComparer.Ordinal);
            var matched = ranked.ThenBy(row => row.LocalAddress, StringComparer.Ordinal).ThenBy(row => row.LocalPort)
                .ThenBy(row => row.RemoteAddress, StringComparer.Ordinal).ThenBy(row => row.RemotePort)
                .ThenBy(row => row.ProcessId).ThenBy(row => row.State, StringComparer.Ordinal)
                .Select(row => new ConnectionRow(row, observation.StartedFileTime)).ToArray();
            return new(observation.ObservedUtcMs, observation.Connections.Count, matched, observation.Truncated, "ready",
                matched.Sum(row => 160 + 2 * (row.Connection.LocalAddress.Length + (row.Connection.RemoteAddress?.Length ?? 0))));
        });
        var result = new ConnectionPage { Info = Describe(page) };
        var owners = new Dictionary<int, ConnectionOwner?>();
        foreach (var pageRow in page.Rows)
        {
            var row = pageRow.Connection;
            var item = new ObservedConnection
            {
                Id = RowId(FormattableString.Invariant($"{row.Protocol}\u001f{row.ProcessId}\u001f{row.LocalAddress}\u001f{row.LocalPort}\u001f{row.RemoteAddress}\u001f{row.RemotePort}")),
                Connection = ToConnection(row)
            };
            if (row.State is "Closed" or "TimeWait" or "DeleteTcb")
            {
                result.Items.Add(item);
                continue;
            }
            if (!owners.TryGetValue(row.ProcessId, out var owner))
            {
                owner = source?.ReadOwner(row.ProcessId, pageRow.StartedFileTime);
                owners.Add(row.ProcessId, owner);
            }
            if (owner is not null)
            {
                item.OwnerName = owner.Name;
                var identity = metadata?.FindOrSchedule(new(row.ProcessId, owner.Name, owner.CreatedFileTime, 0, 0));
                if (identity is not null && metadata?.ReadIcon(identity.Id) is { } icon) item.IconData = icon;
            }
            result.Items.Add(item);
        }
        return result;
    }

    internal static ApplicationSnapshot ToApplication(AppTraffic row) => new()
    {
        ProcessId = row.ProcessId,
        Name = row.Name,
        DownloadBytes = row.Download.ToString(CultureInfo.InvariantCulture),
        UploadBytes = row.Upload.ToString(CultureInfo.InvariantCulture)
    };

    internal static ConnectionSnapshot ToConnection(NetworkConnection row)
    {
        var message = new ConnectionSnapshot
        {
            ProcessId = row.ProcessId,
            Protocol = row.Protocol,
            LocalAddress = row.LocalAddress,
            LocalPort = row.LocalPort
        };
        if (row.State is { } state) message.State = state;
        if (row.RemoteAddress is { } address) message.RemoteAddress = address;
        if (row.RemotePort is { } port) message.RemotePort = port;
        return message;
    }

    private static ObservationPageInfo Describe<T>(ObservationPage<T> page) => new()
    {
        ObservedUtcMs = page.Window.ObservedUtcMs,
        ObservedCount = (uint)page.Window.ObservedCount,
        MatchedCount = (uint)page.Window.Matched.Count,
        Truncated = page.Window.Truncated,
        SourceState = page.Window.SourceState,
        NextCursor = page.NextCursor,
        PreviousCursor = page.PreviousCursor
    };

    private static (string Search, string Key, int Size) Validate(ObservationQuery request, bool applications)
    {
        if (request.Search.Length > 128 || request.Search.Any(char.IsControl) || request.PageSize > 100 ||
            request.Protocol is not ("" or "TCP" or "UDP") || request.Family is not ("" or "4" or "6") ||
            (applications
                ? request.Sort is not ("" or "traffic" or "name") || request.Protocol.Length != 0 || request.Family.Length != 0 || request.ListenersOnly
                : request.Sort is not ("" or "protocol" or "pid")))
            throw new RpcException(new Status(StatusCode.InvalidArgument, "INVALID_ARGUMENT"));
        var search = request.Search.Trim();
        return (search, string.Join('\0', search, request.Sort, request.Protocol, request.Family, request.ListenersOnly ? "1" : "0"),
            request.PageSize == 0 ? 50 : (int)request.PageSize);
    }

    private static string? Number(int? value) => value?.ToString(CultureInfo.InvariantCulture);
    private static bool Matches(string search, params string?[] values) => search.Length == 0 ||
        values.Any(value => value?.Contains(search, StringComparison.OrdinalIgnoreCase) == true);
    private static string RowId(string value) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)));

    private sealed record ApplicationGroup(string Id, string Name, bool Verified, int ProcessCount, long Download, long Upload,
        IReadOnlyList<AppProcessTraffic> Processes);
    private sealed record ConnectionRow(NetworkConnection Connection, long StartedFileTime);
}
