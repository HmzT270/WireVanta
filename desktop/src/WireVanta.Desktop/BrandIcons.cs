using System.Drawing;
using System.IO;
using System.Windows.Media.Imaging;

namespace WireVanta.Desktop;

internal static class BrandIcons
{
    public static BitmapFrame Application()
    {
        using var stream = Open("WireVanta.ico");
        return BitmapFrame.Create(stream, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
    }

    public static Icon Tray()
    {
        using var stream = Open("WireVanta.Tray.ico");
        using var icon = new Icon(stream);
        return (Icon)icon.Clone();
    }

    private static Stream Open(string file) =>
        typeof(BrandIcons).Assembly.GetManifestResourceStream("WireVanta.Desktop.Branding." + file)
        ?? throw new InvalidOperationException("Brand icon is missing.");
}
