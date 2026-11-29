using Grpc.Core;
using WireVanta.Abstractions;
using WireVanta.Contracts.V1;

namespace WireVanta.IPC.Server;

internal sealed class AnalyticsEndpoint(IAnomalyStore anomalies, IServiceReadiness readiness) : Analytics.AnalyticsBase
{
    public override async Task<AnomalyList> Anomalies(AnomalyRequest request, ServerCallContext context)
    {
        var caller = RequireReady(context);
        var score = request.Sensitivity switch
        {
            "low" => 6,
            "" or "normal" => 4,
            "high" => 3,
            _ => throw Invalid()
        };
        var rows = await anomalies.ReadAnomaliesAsync(caller.Sid, score, context.CancellationToken);
        var reply = new AnomalyList();
        reply.Events.AddRange(rows.Select(row => new AnomalyEvent
        {
            Id = row.Id,
            AdapterName = row.AdapterName,
            StartUtcMs = row.StartUtcMs,
            MeasuredBytes = row.MeasuredBytes,
            AverageBytes = row.AverageBytes,
            DeviationBytes = row.StandardDeviationBytes,
            BaselineMinutes = row.BaselineMinutes,
            Score = row.Score,
            Dismissed = row.Dismissed
        }));
        return reply;
    }

    public override async Task<OperationsResult> Feedback(AnomalyFeedback request, ServerCallContext context)
    {
        var caller = RequireReady(context);
        if (request.Id.Length != 64 || !request.Id.All(char.IsAsciiHexDigit) ||
            !await anomalies.SetFeedbackAsync(caller.Sid, request.Id, request.Dismissed, context.CancellationToken))
        {
            throw Invalid();
        }
        return new OperationsResult { Outcome = request.Dismissed ? "dismissed" : "restored" };
    }

    private WindowsCaller RequireReady(ServerCallContext context)
    {
        var caller = LocalCaller.Read(context);
        return readiness.State == "ready" ? caller : throw new RpcException(new Status(StatusCode.Unavailable, "UNAVAILABLE"));
    }

    private static RpcException Invalid() => new(new Status(StatusCode.InvalidArgument, "INVALID_ARGUMENT"));
}
