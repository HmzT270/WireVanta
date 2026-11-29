using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using WireVanta.Abstractions;

namespace WireVanta.Modules.Analytics;

public static class AnomalyDetection
{
    public const int BaselineMinutes = 60;
    public const double LowestScore = 3;

    public static UsageAnomaly? Evaluate(string adapterId, string label, long minute, IReadOnlyList<UsagePoint> points)
    {
        var current = points.SingleOrDefault(point => point.StartUtcMs == minute);
        if (current is null || current.RecordedMinutes != 1) return null;
        var prior = points.Where(point => point.StartUtcMs >= minute - BaselineMinutes * 60_000L &&
                point.StartUtcMs < minute && point.RecordedMinutes == 1)
            .Select(point => (double)point.Download + point.Upload).ToArray();
        if (prior.Length < 30) return null;

        var mean = prior.Average();
        var deviation = Math.Sqrt(prior.Sum(bytes => Math.Pow(bytes - mean, 2)) / (prior.Length - 1));
        var measured = checked(current.Download + current.Upload);
        var score = (measured - mean) / Math.Max(deviation, 16 * 1024);
        if (measured < mean * 1.2 || score < LowestScore) return null;

        var key = adapterId + ":" + minute.ToString(CultureInfo.InvariantCulture);
        var id = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(key)));
        return new UsageAnomaly(id, adapterId, label, minute, measured, mean, deviation, prior.Length, score);
    }
}
