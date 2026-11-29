using System.Buffers.Binary;
using System.ComponentModel;
using System.Net;
using System.Net.NetworkInformation;
using System.Runtime.InteropServices;
using WireVanta.Abstractions;

namespace WireVanta.Platform.Windows;

public static class WindowsNetwork
{
    public static IReadOnlyList<InterfaceCounters> ReadInterfaces()
    {
        var rows = new List<InterfaceCounters>();
        foreach (var adapter in NetworkInterface.GetAllNetworkInterfaces())
        {
            try
            {
                var counters = adapter.GetIPStatistics();
                if (counters.BytesReceived < 0 || counters.BytesSent < 0)
                {
                    continue;
                }
                rows.Add(new InterfaceCounters(adapter.Id, adapter.Name, adapter.NetworkInterfaceType.ToString(),
                    adapter.OperationalStatus == OperationalStatus.Up, counters.BytesReceived,
                    counters.BytesSent, Math.Max(0, adapter.Speed)));
            }
            catch (NetworkInformationException)
            {
                // An interface can disappear between enumeration and counter retrieval.
            }
        }
        return rows;
    }

    public static IReadOnlyList<NetworkConnection> ReadConnections(int limit = 200)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(limit, 4);
        var rows = new List<NetworkConnection>();
        var quota = limit / 4;
        ReadTable(rows, 2, tcp: true, rows.Count + quota);
        ReadTable(rows, 23, tcp: true, rows.Count + quota);
        ReadTable(rows, 2, tcp: false, rows.Count + quota);
        ReadTable(rows, 23, tcp: false, rows.Count + quota);
        return rows;
    }

    private static void ReadTable(List<NetworkConnection> result, int family, bool tcp, int limit)
    {
        var size = 0;
        var error = QueryTable(IntPtr.Zero, ref size, family, tcp);
        for (var attempt = 0; error == 122 && attempt < 3 && size is >= 4 and <= 32 * 1024 * 1024; attempt++)
        {
            var capacity = size;
            var buffer = Marshal.AllocHGlobal(capacity);
            try
            {
                error = QueryTable(buffer, ref size, family, tcp);
                if (error != 0)
                {
                    continue;
                }

                var ipv6 = family == 23;
                var stride = tcp ? (ipv6 ? 56 : 24) : (ipv6 ? 28 : 12);
                var count = Math.Min(Math.Max(0, Marshal.ReadInt32(buffer)), (capacity - 4) / stride);
                var remaining = Math.Min(limit - result.Count, count);
                for (var index = 0; index < remaining; index++)
                {
                    var row = buffer + 4 + index * stride;
                    result.Add(ParseRow(row, ipv6, tcp));
                }
                return;
            }
            finally
            {
                Marshal.FreeHGlobal(buffer);
            }
        }

        if (error is not (0 or 50))
        {
            throw new Win32Exception(error);
        }
    }

    private static int QueryTable(IntPtr buffer, ref int size, int family, bool tcp) =>
        tcp ? GetExtendedTcpTable(buffer, ref size, false, family, 5, 0) :
            GetExtendedUdpTable(buffer, ref size, false, family, 1, 0);

    private static NetworkConnection ParseRow(IntPtr row, bool ipv6, bool tcp)
    {
        if (!ipv6 && tcp)
        {
            return new NetworkConnection(Marshal.ReadInt32(row, 20), "TCP", Address(row + 4, false),
                Port(row + 8), Address(row + 12, false), Port(row + 16), ((TcpState)Marshal.ReadInt32(row)).ToString());
        }
        if (ipv6 && tcp)
        {
            return new NetworkConnection(Marshal.ReadInt32(row, 52), "TCP", Address(row, true),
                Port(row + 20), Address(row + 24, true), Port(row + 44), ((TcpState)Marshal.ReadInt32(row, 48)).ToString());
        }
        return ipv6
            ? new NetworkConnection(Marshal.ReadInt32(row, 24), "UDP", Address(row, true), Port(row + 20), null, null, null)
            : new NetworkConnection(Marshal.ReadInt32(row, 8), "UDP", Address(row, false), Port(row + 4), null, null, null);
    }

    private static string Address(IntPtr address, bool ipv6)
    {
        var bytes = new byte[ipv6 ? 16 : 4];
        Marshal.Copy(address, bytes, 0, bytes.Length);
        return ipv6 ? new IPAddress(bytes, unchecked((uint)Marshal.ReadInt32(address, 16))).ToString()
            : new IPAddress(bytes).ToString();
    }

    private static int Port(IntPtr port) => BinaryPrimitives.ReverseEndianness(unchecked((ushort)Marshal.ReadInt32(port)));

    [DllImport("iphlpapi.dll")]
    private static extern int GetExtendedTcpTable(IntPtr table, ref int size, [MarshalAs(UnmanagedType.Bool)] bool order,
        int family, int tableClass, int reserved);

    [DllImport("iphlpapi.dll")]
    private static extern int GetExtendedUdpTable(IntPtr table, ref int size, [MarshalAs(UnmanagedType.Bool)] bool order,
        int family, int tableClass, int reserved);
}
