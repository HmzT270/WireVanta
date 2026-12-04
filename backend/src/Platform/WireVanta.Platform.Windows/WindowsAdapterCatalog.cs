using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Runtime.InteropServices;

namespace WireVanta.Platform.Windows;

internal static class WindowsAdapterCatalog
{
    internal static IEnumerable<Adapter> Read()
    {
        var ipv4 = DefaultInterfaces(AddressFamily.InterNetwork);
        var ipv6 = DefaultInterfaces(AddressFamily.InterNetworkV6);
        foreach (var item in NetworkInterface.GetAllNetworkInterfaces())
        {
            if (!Guid.TryParse(item.Id, out var id) || ConvertInterfaceGuidToLuid(in id, out var luid) != 0)
                continue;
            var row = new InterfaceRow { Luid = luid };
            if (GetIfEntry2(ref row) != 0 || row.Id != id) continue;
            var classification = Classify(item.NetworkInterfaceType, row.Flags, row.TunnelType);
            if (classification == "filter") continue;
            yield return new Adapter(item, classification, ipv4.Contains(row.Index), ipv6.Contains(row.Index),
                row.OperStatus == OperationalStatus.Up, row.Received, row.Sent, row.TransmitLinkSpeed);
        }
    }

    internal static string Classify(NetworkInterfaceType type, byte flags, uint tunnelType)
    {
        if ((flags & 2) != 0) return "filter";
        if (type == NetworkInterfaceType.Loopback) return "loopback";
        if (type is NetworkInterfaceType.Tunnel or NetworkInterfaceType.Ppp || tunnelType != 0) return "tunnel";
        if ((flags & 1) == 0) return "virtual";
        return type switch
        {
            NetworkInterfaceType.Wireless80211 => "wifi",
            NetworkInterfaceType.Ethernet or NetworkInterfaceType.GigabitEthernet or
                NetworkInterfaceType.FastEthernetFx or NetworkInterfaceType.FastEthernetT => "ethernet",
            _ => "physical"
        };
    }

    private static HashSet<uint> DefaultInterfaces(AddressFamily family)
    {
        var result = new HashSet<uint>();
        if (GetIpForwardTable2((ushort)family, out var table) != 0 || table == IntPtr.Zero) return result;
        try
        {
            var count = Marshal.ReadInt32(table);
            var rowSize = Marshal.SizeOf<RouteRow>();
            // MIB_IPFORWARD_TABLE2 aligns the first row to its 64-bit LUID.
            for (var index = 0; index < count; index++)
            {
                var row = Marshal.PtrToStructure<RouteRow>(IntPtr.Add(table, 8 + index * rowSize));
                if (row.PrefixLength == 0 && row.InterfaceIndex != 0) result.Add(row.InterfaceIndex);
            }
            return result;
        }
        finally { FreeMibTable(table); }
    }

    internal sealed record Adapter(NetworkInterface Interface, string Classification, bool DefaultV4, bool DefaultV6,
        bool Up, long Received, long Sent, long TransmitLinkSpeed);

    // MIB_IF_ROW2 and MIB_IPFORWARD_ROW2 Windows layouts, projecting only fields in use.
    [StructLayout(LayoutKind.Explicit, Size = 1352)]
    private struct InterfaceRow
    {
        [FieldOffset(0)] public ulong Luid;
        [FieldOffset(8)] public uint Index;
        [FieldOffset(12)] public Guid Id;
        [FieldOffset(1132)] public uint TunnelType;
        [FieldOffset(1152)] public byte Flags;
        [FieldOffset(1156)] public OperationalStatus OperStatus;
        [FieldOffset(1192)] public long TransmitLinkSpeed;
        [FieldOffset(1208)] public long Received;
        [FieldOffset(1280)] public long Sent;
    }

    [StructLayout(LayoutKind.Explicit, Size = 104)]
    private struct RouteRow
    {
        [FieldOffset(8)] public uint InterfaceIndex;
        [FieldOffset(40)] public byte PrefixLength;
    }

    [DllImport("iphlpapi.dll", ExactSpelling = true)]
    private static extern uint ConvertInterfaceGuidToLuid(in Guid interfaceGuid, out ulong interfaceLuid);

    [DllImport("iphlpapi.dll", ExactSpelling = true)]
    private static extern uint GetIfEntry2(ref InterfaceRow row);

    [DllImport("iphlpapi.dll", ExactSpelling = true)]
    private static extern uint GetIpForwardTable2(ushort family, out IntPtr table);

    [DllImport("iphlpapi.dll", ExactSpelling = true)]
    private static extern void FreeMibTable(IntPtr table);
}
