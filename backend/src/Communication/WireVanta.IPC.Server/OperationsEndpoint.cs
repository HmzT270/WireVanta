using Google.Protobuf;
using Grpc.Core;
using WireVanta.Abstractions;
using WireVanta.Contracts.V1;

namespace WireVanta.IPC.Server;

internal sealed class OperationsEndpoint(IUserOperationsStore operations, INetworkDiagnostics diagnostics,
    IUsageStore usage, IServiceReadiness readiness) : Operations.OperationsBase
{
    public override async Task<DiagnosticHistory> ListDiagnostics(OperationsRequest request, ServerCallContext context)
    {
        var caller = RequireReady(context);
        var rows = await operations.ReadDiagnosticsAsync(caller.Sid, context.CancellationToken);
        var result = new DiagnosticHistory();
        result.Runs.AddRange(rows.Select(DiagnosticReply));
        return result;
    }

    public override async Task<DiagnosticView> RunDiagnostics(DiagnosticInput request, ServerCallContext context)
    {
        var caller = RequireReady(context);
        if (request.AllowExternal != (request.ExternalHost.Length > 0)) throw Invalid();
        try
        {
            return DiagnosticReply(await diagnostics.RunAsync(caller.Sid,
                request.AllowExternal ? request.ExternalHost : null, context.CancellationToken));
        }
        catch (ArgumentException)
        {
            throw Invalid();
        }
        catch (InvalidOperationException)
        {
            throw new RpcException(new Status(StatusCode.ResourceExhausted, "DIAGNOSTIC_BUSY"));
        }
    }

    public override async Task<NotificationInbox> Notifications(OperationsRequest request, ServerCallContext context)
    {
        var caller = RequireReady(context);
        var result = new NotificationInbox();
        result.Events.AddRange((await operations.ReadNotificationsAsync(caller.Sid, context.CancellationToken))
            .Select(row => new Notice
            {
                Id = row.Id,
                Kind = row.Kind,
                Code = row.Code,
                ObservedUtcMs = row.ObservedUtcMs,
                Read = row.Read
            }));
        return result;
    }

    public override async Task<OperationsResult> MarkRead(NoticeRequest request, ServerCallContext context)
    {
        var caller = RequireReady(context);
        if (request.Id.Length != 64 || !request.Id.All(char.IsAsciiHexDigit) ||
            !(await operations.ReadNotificationsAsync(caller.Sid, context.CancellationToken)).Any(row => row.Id == request.Id))
        {
            throw Invalid();
        }
        await operations.MarkReadAsync(caller.Sid, request.Id, context.CancellationToken);
        return new OperationsResult { Outcome = "read" };
    }

    public override async Task Export(ReportInput request, IServerStreamWriter<ReportChunk> stream, ServerCallContext context)
    {
        _ = RequireReady(context);
        if (request.Window is null || request.Format is not ("csv" or "json")) throw Invalid();
        var query = UsageEndpoint.ReadWindow(request.Window);
        var data = await usage.QueryUsageAsync(query, context.CancellationToken);
        var label = query.Category;
        if (request.IncludeLabel)
        {
            var series = await usage.ListSeriesAsync(query.Category, context.CancellationToken);
            label = series.FirstOrDefault(row => row.Key == query.Key)?.Label ?? label;
        }
        var payload = UsageReport.Render(data, request.Format, label);
        const int maxChunk = 64 * 1024;
        for (var offset = 0; offset < payload.Length; offset += maxChunk)
        {
            var chunk = ByteString.CopyFrom(payload, offset, Math.Min(maxChunk, payload.Length - offset));
            await stream.WriteAsync(new ReportChunk { Content = chunk }, context.CancellationToken);
        }
    }

    private static DiagnosticView DiagnosticReply(DiagnosticRecord result)
    {
        var reply = new DiagnosticView
        {
            Id = result.Id,
            ObservedUtcMs = result.ObservedUtcMs,
            Adapter = result.Adapter,
            Gateway = result.Gateway,
            Dns = result.Dns
        };
        if (result.RoundTripMs is { } latency) reply.RoundTripMs = latency;
        return reply;
    }

    private WindowsCaller RequireReady(ServerCallContext context)
    {
        var caller = LocalCaller.Read(context);
        return readiness.State == "ready" ? caller : throw new RpcException(new Status(StatusCode.Unavailable, "UNAVAILABLE"));
    }

    private static RpcException Invalid() => new(new Status(StatusCode.InvalidArgument, "INVALID_ARGUMENT"));
}
