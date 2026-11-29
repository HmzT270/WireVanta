using System.Collections;

namespace WireVanta.Service;

internal sealed record ServiceArguments(string DataRoot, bool CheckOnly)
{
    public static ServiceArguments Parse(string[] args, bool runsAsService, IDictionary environment)
    {
        foreach (DictionaryEntry variable in environment)
        {
            if (variable.Key is string key && variable.Value is string value &&
                !string.IsNullOrWhiteSpace(value) && IsEndpointSetting(key))
            {
                throw new ArgumentException("WireVanta does not support TCP endpoint configuration.");
            }
        }

        if (runsAsService)
        {
            if (args.Length != 0)
            {
                throw new ArgumentException("The installed service accepts no command-line options.");
            }

            return new ServiceArguments(Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "WireVanta"), false);
        }

        string? root = null;
        var checkOnly = false;
        for (var index = 0; index < args.Length; index++)
        {
            switch (args[index])
            {
                case "--data-dir" when root is null && index + 1 < args.Length &&
                    !args[index + 1].StartsWith("--", StringComparison.Ordinal):
                    root = args[++index];
                    break;
                case "--check" when !checkOnly:
                    checkOnly = true;
                    break;
                default:
                    throw new ArgumentException("Supported console options are --data-dir <local path> and --check.");
            }
        }

        var localRoot = Path.GetFullPath(root ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "WireVanta", "Development"));
        if (localRoot.StartsWith(@"\\", StringComparison.Ordinal))
        {
            throw new ArgumentException("SQLite storage requires a local path.");
        }

        return new ServiceArguments(localRoot, checkOnly);
    }

    private static bool IsEndpointSetting(string key) =>
        key.Equals("URLS", StringComparison.OrdinalIgnoreCase) ||
        key.Equals("HTTP_PORTS", StringComparison.OrdinalIgnoreCase) ||
        key.Equals("HTTPS_PORTS", StringComparison.OrdinalIgnoreCase) ||
        key.Equals("ASPNETCORE_URLS", StringComparison.OrdinalIgnoreCase) ||
        key.Equals("ASPNETCORE_HTTP_PORTS", StringComparison.OrdinalIgnoreCase) ||
        key.Equals("ASPNETCORE_HTTPS_PORTS", StringComparison.OrdinalIgnoreCase) ||
        key.Equals("DOTNET_URLS", StringComparison.OrdinalIgnoreCase) ||
        key.Equals("DOTNET_HTTP_PORTS", StringComparison.OrdinalIgnoreCase) ||
        key.Equals("DOTNET_HTTPS_PORTS", StringComparison.OrdinalIgnoreCase) ||
        key.Contains("Kestrel__Endpoints__", StringComparison.OrdinalIgnoreCase);
}
