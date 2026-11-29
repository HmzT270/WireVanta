using WireVanta.Service;

try
{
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
