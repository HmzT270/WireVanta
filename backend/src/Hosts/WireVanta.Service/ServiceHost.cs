using Microsoft.Extensions.Hosting.WindowsServices;
using Serilog;
using WireVanta.Abstractions;
using WireVanta.Contracts;
using WireVanta.IPC.Server;
using WireVanta.Modules.Traffic;
using WireVanta.Persistence;
using WireVanta.Platform.Windows;

namespace WireVanta.Service;

public static class ServiceHost
{
    public const string ServiceName = "WireVanta";

    public static IHost Build(string[] args)
    {
        var serviceMode = WindowsServiceHelpers.IsWindowsService();
        var settings = ServiceArguments.Parse(args, serviceMode, Environment.GetEnvironmentVariables());
        var builder = WebApplication.CreateEmptyBuilder(new WebApplicationOptions
        {
            Args = [],
            ContentRootPath = AppContext.BaseDirectory
        });
        PipeTransport.Configure(builder, serviceMode ? PipeAddress.Production : PipeAddress.ForDevelopment(settings.DataRoot),
            serviceMode, InstallerReaders.ReadOwnedSid);

        builder.Services.AddWindowsService(options => options.ServiceName = ServiceName);
        builder.Logging.ClearProviders();
        Directory.CreateDirectory(Path.Combine(settings.DataRoot, "Logs"));
        builder.Services.AddSerilog((_, logger) =>
        {
            logger.WriteTo.File(Path.Combine(settings.DataRoot, "Logs", "wirevanta-.log"),
                rollingInterval: RollingInterval.Day, fileSizeLimitBytes: 10 * 1024 * 1024,
                rollOnFileSizeLimit: true, retainedFileCountLimit: 10);
            if (!serviceMode)
            {
                logger.WriteTo.Console(standardErrorFromLevel: Serilog.Events.LogEventLevel.Warning);
            }
        });
        builder.Services.AddSingleton(settings);
        builder.Services.AddSingleton(_ => new SqliteStore(settings.DataRoot));
        builder.Services.AddSingleton<IMachineSettingsStore>(services => services.GetRequiredService<SqliteStore>());
        builder.Services.AddSingleton<IFirewallAuditStore>(services => services.GetRequiredService<SqliteStore>());
        builder.Services.AddSingleton<IUsageStore>(services => services.GetRequiredService<SqliteStore>());
        builder.Services.AddSingleton<IUserOperationsStore>(services => services.GetRequiredService<SqliteStore>());
        builder.Services.AddSingleton<IAnomalyStore>(services => services.GetRequiredService<SqliteStore>());
        builder.Services.AddSingleton<INetworkDiagnostics, NetworkDiagnostics>();
        builder.Services.AddSingleton<IQuotaService, QuotaService>();
        builder.Services.AddSingleton<IFirewallOperations>(new FirewallPolicy(serviceMode));
        builder.Services.AddSingleton(new PrivilegeHandoffs(TimeProvider.System));
        builder.Services.AddSingleton<ServiceReadiness>();
        builder.Services.AddSingleton<IServiceReadiness>(services => services.GetRequiredService<ServiceReadiness>());
        builder.Services.AddHostedService<StartupWorker>();
        builder.Services.AddSingleton<TrafficState>();
        builder.Services.AddSingleton<ITrafficReader>(services => services.GetRequiredService<TrafficState>());
        builder.Services.AddSingleton<IConnectionObservationSource, WindowsConnectionObservations>();
        builder.Services.AddSingleton<ApplicationMetadataWorker>();
        builder.Services.AddSingleton<IApplicationMetadata>(services => services.GetRequiredService<ApplicationMetadataWorker>());
        builder.Services.AddSingleton<NetworkWorker>();
        builder.Services.AddSingleton<INetworkReader>(services => services.GetRequiredService<NetworkWorker>());
        if (!settings.CheckOnly)
        {
            builder.Services.AddHostedService<TrafficWorker>();
            builder.Services.AddHostedService(services => services.GetRequiredService<ApplicationMetadataWorker>());
            builder.Services.AddHostedService(services => services.GetRequiredService<NetworkWorker>());
            builder.Services.AddHostedService<UsageMaintenance>();
            builder.Services.AddHostedService<AnomalyWorker>();
        }
        var app = builder.Build();
        PipeTransport.Map(app);
        return app;
    }
}

public sealed class ServiceReadiness : IServiceReadiness
{
    private volatile string state = "starting";

    public string State => state;

    internal void Update(string value) => state = value;
}

internal sealed class StartupWorker(
    SqliteStore store, ServiceReadiness readiness, ServiceArguments arguments,
    IHostApplicationLifetime lifetime, ILogger<StartupWorker> logger) : IHostedService
{
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        try
        {
            await store.InitializeAsync(cancellationToken);
            readiness.Update("ready");
            logger.LogInformation("WIREVANTA_READY");
            if (arguments.CheckOnly)
            {
                lifetime.ApplicationStarted.Register(lifetime.StopApplication);
            }
        }
        catch (Exception ex)
        {
            readiness.Update("degraded");
            logger.LogError("Database startup failed ({Failure}).", ex.GetType().Name);
            throw;
        }
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        readiness.Update("stopped");
        logger.LogInformation("WIREVANTA_STOPPED");
        return Task.CompletedTask;
    }
}
