using Serilog;
using Serilog.Events;

namespace WireVanta.Service;

internal static class ServiceLog
{
    internal const long TotalBudgetBytes = 100L * 1024 * 1024;
    internal const int RetainedFiles = 10;

    // The file sink checks the size before it writes, so a file can exceed its limit by one record.
    // The reserve keeps the sum of all files within the budget.
    internal const long FileLimitBytes = TotalBudgetBytes / RetainedFiles - 64 * 1024;

    internal static LoggerConfiguration Configure(LoggerConfiguration logger, string directory) => logger
        // The desktop polls the pipe every second. Request records would push real warnings out of the retained files.
        .MinimumLevel.Override("Microsoft.AspNetCore", LogEventLevel.Warning)
        .MinimumLevel.Override("Grpc", LogEventLevel.Warning)
        .WriteTo.File(Path.Combine(directory, "wirevanta-.log"), rollingInterval: RollingInterval.Day,
            fileSizeLimitBytes: FileLimitBytes, rollOnFileSizeLimit: true, retainedFileCountLimit: RetainedFiles);
}
