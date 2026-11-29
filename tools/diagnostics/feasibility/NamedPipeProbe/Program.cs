using System.Diagnostics;
using System.IO.Pipes;
using System.Security.AccessControl;
using System.Security.Principal;
using Grpc.Core;
using Grpc.Net.Client;
using Microsoft.AspNetCore.Server.Kestrel.Core;
using Microsoft.Extensions.Hosting.WindowsServices;
using WireVanta.Feasibility.Pipes;

if (args is ["--client", var servicePipe, var expectedPidText, var resultPath] &&
    int.TryParse(expectedPidText, out var expectedPid) && expectedPid > 0)
{
    try
    {
        using var identity = WindowsIdentity.GetCurrent();
        if (new WindowsPrincipal(identity).IsInRole(WindowsBuiltInRole.Administrator) ||
            ProbeEndpoint.IsLocalService())
        {
            throw new InvalidOperationException("The client must run as the designated standard user.");
        }

        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        for (var attempt = 0; attempt < 3; attempt++)
        {
            var reply = await CheckAsync(servicePipe, deadline.Token);
            if (!reply.LocalService || reply.ServerPid != expectedPid)
            {
                throw new InvalidOperationException("The probe reply does not match the LocalService SCM process.");
            }
        }

        await AssertNoTcpListenerAsync(expectedPid, deadline.Token);
        File.WriteAllText(resultPath, $"PASS: standard client {identity.User?.Value}; " +
            $"three LocalService gRPC round-trips to SCM PID {expectedPid}; zero TCP sockets.");
    }
    catch (Exception ex)
    {
        File.WriteAllText(resultPath, $"FAIL: {ex.GetType().Name}: {ex.Message}");
        Environment.ExitCode = 1;
    }
    return;
}

if (args is ["--closed", var stoppedPipe])
{
    await AssertPipeClosedAsync(stoppedPipe);
    return;
}

var serviceMode = args is ["--service", _, _] && WindowsServiceHelpers.IsWindowsService();
if ((args.Length != 0 && !serviceMode) || (serviceMode && !ProbeEndpoint.IsLocalService()))
{
    throw new InvalidOperationException("Use no arguments for a console test. Service mode requires its approved LocalService VM.");
}

var pipeName = serviceMode ? args[1] : $"WireVanta.Feasibility.{Guid.NewGuid():N}";
var builder = WebApplication.CreateEmptyBuilder(new WebApplicationOptions { Args = [] });
builder.WebHost.UseKestrelCore();
builder.WebHost.ConfigureKestrel(options => options.ListenNamedPipe(pipeName, pipe => pipe.Protocols = HttpProtocols.Http2));
builder.WebHost.UseNamedPipes(_ => { });
builder.Services.AddGrpc();
if (serviceMode)
{
    builder.Services.AddWindowsService(options => options.ServiceName = "WireVantaFeasibilityPipe");
    builder.Logging.ClearProviders();
    using var identity = WindowsIdentity.GetCurrent();
    var serverSid = identity.User ?? throw new InvalidOperationException("Missing server SID.");
    var clientSid = new SecurityIdentifier(args[2]);
    builder.WebHost.UseNamedPipes(options =>
    {
        var acl = new PipeSecurity();
        acl.AddAccessRule(new PipeAccessRule(serverSid, PipeAccessRights.ReadWrite | PipeAccessRights.CreateNewInstance, AccessControlType.Allow));
        acl.AddAccessRule(new PipeAccessRule(clientSid, PipeAccessRights.ReadWrite, AccessControlType.Allow));
        options.CurrentUserOnly = false;
        options.PipeSecurity = acl;
    });
}

await using var app = builder.Build();
app.MapGrpcService<ProbeEndpoint>();
if (serviceMode)
{
    await app.RunAsync();
    return;
}

using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));
await app.StartAsync(timeout.Token);
try
{
    for (var attempt = 0; attempt < 3; attempt++)
    {
        var result = await CheckAsync(pipeName, timeout.Token);
        if (result.ServerPid != Environment.ProcessId || result.LocalService)
        {
            throw new InvalidOperationException("Unexpected console probe identity.");
        }
    }

    await AssertNoTcpListenerAsync(Environment.ProcessId, timeout.Token);
    Console.WriteLine("Three standard-user HTTP/2 gRPC Named Pipe round-trips. Zero TCP listeners.");
}
finally
{
    await app.StopAsync(CancellationToken.None);
}

await AssertPipeClosedAsync(pipeName);

static async Task AssertPipeClosedAsync(string pipeName)
{
    using var closed = new NamedPipeClientStream(".", pipeName, PipeDirection.InOut, PipeOptions.Asynchronous);
    try
    {
        await closed.ConnectAsync(500);
        throw new InvalidOperationException("The test pipe still accepts connections after shutdown.");
    }
    catch (TimeoutException)
    {
        Console.WriteLine("Named Pipe closed after shutdown.");
    }
}

static async Task<ProbeReply> CheckAsync(string pipeName, CancellationToken cancellationToken)
{
    using var handler = new SocketsHttpHandler
    {
        ConnectCallback = async (_, token) =>
        {
            var client = new NamedPipeClientStream(".", pipeName, PipeDirection.InOut, PipeOptions.Asynchronous,
                TokenImpersonationLevel.Identification);
            try
            {
                await client.ConnectAsync(token);
                return client;
            }
            catch
            {
                await client.DisposeAsync();
                throw;
            }
        }
    };
    using var channel = GrpcChannel.ForAddress("http://localhost", new GrpcChannelOptions { HttpHandler = handler });
    return await new Probe.ProbeClient(channel).CheckAsync(new ProbeRequest(), cancellationToken: cancellationToken);
}

static async Task AssertNoTcpListenerAsync(int pid, CancellationToken token)
{
    using var command = Process.Start(new ProcessStartInfo
    {
        FileName = Path.Combine(Environment.SystemDirectory, "netstat.exe"),
        ArgumentList = { "-ano" },
        RedirectStandardOutput = true,
        UseShellExecute = false,
        CreateNoWindow = true
    }) ?? throw new InvalidOperationException("netstat could not start.");
    var output = await command.StandardOutput.ReadToEndAsync(token);
    await command.WaitForExitAsync(token);
    if (command.ExitCode != 0)
    {
        throw new InvalidOperationException($"netstat exited with {command.ExitCode}.");
    }

    foreach (var line in output.Split('\n'))
    {
        var fields = line.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);
        if (fields.Length == 5 && fields[0] == "TCP" && int.TryParse(fields[4], out var owner) && owner == pid)
        {
            throw new InvalidOperationException($"The Named Pipe probe unexpectedly opened a TCP socket (PID {pid}).");
        }
    }
}

internal sealed class ProbeEndpoint : Probe.ProbeBase
{
    public override Task<ProbeReply> Check(ProbeRequest request, ServerCallContext context)
    {
        return Task.FromResult(new ProbeReply { ServerPid = Environment.ProcessId, LocalService = IsLocalService() });
    }

    internal static bool IsLocalService()
    {
        using var identity = WindowsIdentity.GetCurrent();
        return identity.User?.IsWellKnown(WellKnownSidType.LocalServiceSid) == true;
    }
}
