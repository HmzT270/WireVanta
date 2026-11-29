using System.Security.Cryptography;
using System.Text;

namespace WireVanta.Contracts;

public static class PipeAddress
{
    public const string Production = "WireVanta.Service.v1";

    public static string ForDevelopment(string dataRoot)
    {
        var normalized = Path.TrimEndingDirectorySeparator(Path.GetFullPath(dataRoot)).ToUpperInvariant();
        return "WireVanta.Dev." + Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(normalized)))[..24];
    }
}
