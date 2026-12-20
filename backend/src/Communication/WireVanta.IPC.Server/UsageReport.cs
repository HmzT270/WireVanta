using System.Globalization;
using System.Text;
using System.Text.Json;
using WireVanta.Abstractions;

namespace WireVanta.IPC.Server;

public static class UsageReport
{
    public static byte[] Render(UsageWindow data, string format, string label)
    {
        if (format == "json")
        {
            return JsonSerializer.SerializeToUtf8Bytes(new
            {
                schemaVersion = 1,
                source = label,
                points = data.Points.Select(point => new
                {
                    timeUtc = Time(point.StartUtcMs),
                    downloadBytes = Number(point.Download),
                    uploadBytes = Number(point.Upload),
                    recordedMinutes = point.RecordedMinutes
                })
            });
        }
        if (format != "csv") throw new ArgumentException("Unknown report format.", nameof(format));

        var text = new StringBuilder("timeUtc,source,downloadBytes,uploadBytes,recordedMinutes\r\n");
        var source = CsvText(label);
        foreach (var point in data.Points)
        {
            text.Append(Time(point.StartUtcMs)).Append(',').Append(source).Append(',')
                .Append(Number(point.Download)).Append(',').Append(Number(point.Upload)).Append(',')
                .Append(Number(point.RecordedMinutes)).Append("\r\n");
        }
        // Excel reads a CSV file without a byte order mark in the ANSI code page.
        return [.. Encoding.UTF8.Preamble, .. Encoding.UTF8.GetBytes(text.ToString())];
    }

    private static string Time(long timestamp) =>
        DateTimeOffset.FromUnixTimeMilliseconds(timestamp).UtcDateTime.ToString("O", CultureInfo.InvariantCulture);

    private static string Number(long value) => value.ToString(CultureInfo.InvariantCulture);

    private static string CsvText(string text)
    {
        var clean = text.Replace("\r", " ", StringComparison.Ordinal).Replace("\n", " ", StringComparison.Ordinal);
        var trimmed = clean.TrimStart();
        if (trimmed.Length > 0 && trimmed[0] is '=' or '+' or '-' or '@')
        {
            clean = "'" + clean;
        }
        return "\"" + clean.Replace("\"", "\"\"", StringComparison.Ordinal) + "\"";
    }
}
