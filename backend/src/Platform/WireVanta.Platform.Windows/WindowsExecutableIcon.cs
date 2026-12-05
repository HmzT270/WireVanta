using System.Buffers.Binary;
using System.Runtime.InteropServices;

namespace WireVanta.Platform.Windows;

public static class WindowsExecutableIcon
{
    private const int Size = 32;
    private const int PixelBytes = Size * Size * 4;
    private const int HeaderBytes = 122;

    public static string? Read(string canonicalImagePath)
    {
        var root = Path.GetPathRoot(canonicalImagePath);
        if (root is not { Length: 3 } || root[1] != ':' || new DriveInfo(root).DriveType != DriveType.Fixed) return null;
        var path = root;
        foreach (var segment in canonicalImagePath[root.Length..].Split(Path.DirectorySeparatorChar))
        {
            path = Path.Combine(path, segment);
            if ((File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0) return null;
        }
        if (ExtractIconExW(canonicalImagePath, 0, IntPtr.Zero, out var icon, 1) != 1 || icon == IntPtr.Zero)
            return null;

        try
        {
            var dc = CreateCompatibleDC(IntPtr.Zero);
            if (dc == IntPtr.Zero) return null;
            try
            {
                var info = new BitmapHeader { HeaderSize = 40, Width = Size, Height = -Size, Planes = 1, Bits = 32 };
                var bitmap = CreateDIBSection(dc, in info, 0, out var pixels, IntPtr.Zero, 0);
                if (bitmap == IntPtr.Zero) return null;
                try
                {
                    var previous = SelectObject(dc, bitmap);
                    if (previous == IntPtr.Zero || previous == new IntPtr(-1)) return null;
                    try
                    {
                        var data = new byte[HeaderBytes + PixelBytes];
                        Marshal.Copy(data, HeaderBytes, pixels, PixelBytes);
                        if (!DrawIconEx(dc, 0, 0, icon, Size, Size, 0, IntPtr.Zero, 3)) return null;
                        Marshal.Copy(pixels, data, HeaderBytes, PixelBytes);
                        WriteBitmapHeader(data);
                        return "data:image/bmp;base64," + Convert.ToBase64String(data);
                    }
                    finally { _ = SelectObject(dc, previous); }
                }
                finally { _ = DeleteObject(bitmap); }
            }
            finally { _ = DeleteDC(dc); }
        }
        finally { _ = DestroyIcon(icon); }
    }

    private static void WriteBitmapHeader(byte[] data)
    {
        data[0] = (byte)'B';
        data[1] = (byte)'M';
        BinaryPrimitives.WriteInt32LittleEndian(data.AsSpan(2), data.Length);
        BinaryPrimitives.WriteInt32LittleEndian(data.AsSpan(10), HeaderBytes);
        BinaryPrimitives.WriteInt32LittleEndian(data.AsSpan(14), 108);
        BinaryPrimitives.WriteInt32LittleEndian(data.AsSpan(18), Size);
        BinaryPrimitives.WriteInt32LittleEndian(data.AsSpan(22), -Size);
        BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(26), 1);
        BinaryPrimitives.WriteUInt16LittleEndian(data.AsSpan(28), 32);
        BinaryPrimitives.WriteInt32LittleEndian(data.AsSpan(30), 3);
        BinaryPrimitives.WriteInt32LittleEndian(data.AsSpan(34), PixelBytes);
        BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(54), 0x00ff0000);
        BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(58), 0x0000ff00);
        BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(62), 0x000000ff);
        BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(66), 0xff000000);
        BinaryPrimitives.WriteUInt32LittleEndian(data.AsSpan(70), 0x73524742);
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct BitmapHeader
    {
        public uint HeaderSize;
        public int Width, Height;
        public ushort Planes, Bits;
        public uint Compression, SizeImage;
        public int XPixelsPerMeter, YPixelsPerMeter;
        public uint ColorsUsed, ColorsImportant;
    }

    [DllImport("shell32.dll", CharSet = CharSet.Unicode, ExactSpelling = true)]
    private static extern uint ExtractIconExW(string file, int index, IntPtr large, out IntPtr small, uint count);
    [DllImport("gdi32.dll")]
    private static extern IntPtr CreateCompatibleDC(IntPtr dc);
    [DllImport("gdi32.dll")]
    private static extern IntPtr CreateDIBSection(IntPtr dc, in BitmapHeader header, uint usage, out IntPtr pixels, IntPtr section, uint offset);
    [DllImport("gdi32.dll")]
    private static extern IntPtr SelectObject(IntPtr dc, IntPtr item);
    [DllImport("gdi32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool DeleteObject(IntPtr item);
    [DllImport("gdi32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool DeleteDC(IntPtr dc);
    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool DrawIconEx(IntPtr dc, int x, int y, IntPtr icon, int width, int height, uint frame, IntPtr brush, uint flags);
    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool DestroyIcon(IntPtr icon);
}
