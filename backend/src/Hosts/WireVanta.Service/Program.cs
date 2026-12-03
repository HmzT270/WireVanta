using WireVanta.Service;

try
{
    if (args is ["--installer", ..])
    {
        await InstallerLifecycle.RunAsync(args);
        return 0;
    }
    using var host = ServiceHost.Build(args);
    await host.RunAsync();
    return 0;
}
catch (ArgumentException ex)
{
    Console.Error.WriteLine(ex.Message);
    return 2;
}
catch (Exception ex)
{
    Console.Error.WriteLine($"WireVanta failed to start ({ex.GetType().Name}).");
    return 1;
}
