using Grpc.Core;
using WireVanta.Abstractions;
using WireVanta.Contracts.V1;

namespace WireVanta.IPC.Server;

internal sealed class UsageEndpoint(IUsageStore usage, IQuotaService quotas, IServiceReadiness readiness) : Usage.UsageBase
{
    public override async Task<UsageSeriesList> List(UsageSeriesRequest request, ServerCallContext context)
    {
        _ = RequireReady(context);
        ValidateCategory(request.Category);
        var rows = await usage.ListSeriesAsync(request.Category, context.CancellationToken);
        var result = new UsageSeriesList();
        result.Series.AddRange(rows.Select(row => new UsageSeriesInfo { Key = row.Key, Label = row.Label }));
        return result;
    }

    public override async Task<UsageWindowSnapshot> Query(UsageWindowRequest request, ServerCallContext context)
    {
        _ = RequireReady(context);
        var response = await usage.QueryUsageAsync(ReadWindow(request), context.CancellationToken);
        var reply = new UsageWindowSnapshot
        {
            Download = response.Download,
            Upload = response.Upload,
            RecordedMinutes = response.RecordedMinutes
        };
        reply.Points.AddRange(response.Points.Select(row => new UsageBucket
        {
            StartUtcMs = row.StartUtcMs,
            Download = row.Download,
            Upload = row.Upload,
            RecordedMinutes = row.RecordedMinutes
        }));
        return reply;
    }

    internal static UsageQuery ReadWindow(UsageWindowRequest request)
    {
        ValidateCategory(request.Category);
        if (request.Key.Length is < 1 or > 128 || request.FromUtcMs < 0 || request.ToUtcMs <= request.FromUtcMs ||
            request.FromUtcMs % 900000 != 0 || request.ToUtcMs % 900000 != 0 ||
            request.ToUtcMs > DateTimeOffset.MaxValue.ToUnixTimeMilliseconds() ||
            request.GrainMinutes is not (15 or 60 or 1440) ||
            request.ToUtcMs / (request.GrainMinutes * 60000L) - request.FromUtcMs / (request.GrainMinutes * 60000L) > 199)
        {
            throw Invalid();
        }
        return new UsageQuery(request.Category, request.Key, request.FromUtcMs, request.ToUtcMs, request.GrainMinutes);
    }

    public override async Task<QuotaInfo> ReadQuota(QuotaRequest request, ServerCallContext context)
    {
        var caller = RequireReady(context);
        return ToReply(await quotas.ReadAsync(caller.Sid, context.CancellationToken));
    }

    public override async Task<QuotaInfo> SaveQuota(QuotaPolicyInput request, ServerCallContext context)
    {
        var caller = RequireReady(context);
        try
        {
            var policy = new QuotaPolicy(request.AdapterId, request.LimitBytes, request.Schedule, request.BillDay,
                request.TimeZone, request.CustomStartUtcMs, request.CustomEndUtcMs, request.Revision);
            if (!await quotas.SaveAsync(caller.Sid, policy, context.CancellationToken))
            {
                throw new RpcException(new Status(StatusCode.FailedPrecondition, "CONFLICT"));
            }
            return ToReply(await quotas.ReadAsync(caller.Sid, context.CancellationToken));
        }
        catch (ArgumentException)
        {
            throw Invalid();
        }
    }

    private static QuotaInfo ToReply(QuotaMeasurement? measurement)
    {
        if (measurement is null) return new QuotaInfo();
        var policy = measurement.Policy;
        var result = new QuotaInfo
        {
            Policy = new QuotaPolicyInput
            {
                AdapterId = policy.AdapterId,
                LimitBytes = policy.LimitBytes,
                Schedule = policy.Schedule,
                BillDay = policy.BillDay,
                TimeZone = policy.TimeZone,
                CustomStartUtcMs = policy.CustomStartUtcMs,
                CustomEndUtcMs = policy.CustomEndUtcMs,
                Revision = policy.Revision
            }
        };
        if (measurement.Period is { } period)
        {
            result.PeriodStartUtcMs = period.StartUtcMs;
            result.PeriodEndUtcMs = period.EndUtcMs;
        }
        if (measurement.UsedBytes is { } used) result.UsedBytes = used;
        if (measurement.ProjectedBytes is { } projected) result.ProjectedBytes = projected;
        result.Thresholds.AddRange(measurement.Thresholds);
        return result;
    }

    private WindowsCaller RequireReady(ServerCallContext context)
    {
        var caller = LocalCaller.Read(context);
        return readiness.State == "ready" ? caller : throw new RpcException(new Status(StatusCode.Unavailable, "UNAVAILABLE"));
    }

    private static void ValidateCategory(string category)
    {
        if (category is not ("adapter" or "application")) throw Invalid();
    }

    private static RpcException Invalid() => new(new Status(StatusCode.InvalidArgument, "INVALID_ARGUMENT"));
}
