using System.Globalization;
using System.Resources;

namespace WireVanta.Desktop;

internal static class NativeText
{
    private static readonly ResourceManager Text = new("WireVanta.Desktop.Resources", typeof(NativeText).Assembly);

    public static string Get(string key, CultureInfo culture) => Text.GetString(key, culture) ?? key;
}
