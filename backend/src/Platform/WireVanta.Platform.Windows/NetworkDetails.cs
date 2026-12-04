using System.ComponentModel;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using WireVanta.Abstractions;

namespace WireVanta.Platform.Windows;

public static class NetworkDetails
{
    public static IReadOnlyList<NetworkAdapterInfo> ReadAdapters()
    {
        var adapters = new List<NetworkAdapterInfo>();
        foreach (var entry in WindowsAdapterCatalog.Read().Take(128))
        {
            var adapter = entry.Interface;
            try
            {
                var properties = adapter.GetIPProperties();
                var index4 = adapter.Supports(NetworkInterfaceComponent.IPv4) ? properties.GetIPv4Properties()?.Index ?? 0 : 0;
                var index6 = adapter.Supports(NetworkInterfaceComponent.IPv6) ? properties.GetIPv6Properties()?.Index ?? 0 : 0;
                adapters.Add(new NetworkAdapterInfo(adapter.Id, adapter.Name, adapter.NetworkInterfaceType.ToString(),
                    entry.Up, index4, index6,
                    properties.UnicastAddresses.Select(value => value.Address.ToString()).Take(24).ToArray(),
                    properties.GatewayAddresses.Select(value => value.Address.ToString()).Take(8).ToArray(),
                    properties.DnsAddresses.Select(value => value.ToString()).Take(8).ToArray(),
                    entry.Classification, entry.DefaultV4, entry.DefaultV6));
            }
            catch (NetworkInformationException)
            {
                // The interface changed while reading its configuration.
            }
        }
        return adapters;
    }

    public static IReadOnlyList<NeighborObservation> ReadNeighbors(NetworkAdapterInfo adapter)
    {
        if (!adapter.CanReadNeighbors)
        {
            throw new UnauthorizedAccessException("Passive device collection is restricted to an active Ethernet or Wi-Fi adapter.");
        }

        var error = GetIpNetTable2(0, out var table);
        if (error is 1168 or 50)
        {
            return [];
        }
        if (error != 0)
        {
            throw new Win32Exception(error);
        }

        var observations = new List<NeighborObservation>();
        try
        {
            var count = Math.Clamp(Marshal.ReadInt32(table), 0, 100_000);
            var first = table + Marshal.OffsetOf<NativeTable>(nameof(NativeTable.First)).ToInt32();
            var stride = Marshal.SizeOf<NativeRow>();
            for (var index = 0; index < count && observations.Count < 200; index++)
            {
                var pointer = first + index * stride;
                var row = Marshal.PtrToStructure<NativeRow>(pointer);
                var eligible = row.Family switch
                {
                    2 => adapter.IndexV4 > 0 && row.InterfaceIndex == adapter.IndexV4,
                    23 => adapter.IndexV6 > 0 && row.InterfaceIndex == adapter.IndexV6,
                    _ => false
                };
                if (!eligible || row.PhysicalLength is not 6 || row.State < 1 || row.State >= 7)
                {
                    continue;
                }
                var address = Address(pointer, row.Family);
                var hardware = new byte[6];
                Marshal.Copy(pointer + Marshal.OffsetOf<NativeRow>(nameof(NativeRow.PhysicalAddress)).ToInt32(), hardware, 0, hardware.Length);
                if (address.IsIPv6Multicast || (hardware[0] & 1) != 0 || hardware.All(value => value == 0))
                {
                    continue;
                }
                var mac = Convert.ToHexString(hardware);
                var id = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(adapter.Id + ":" + mac)));
                observations.Add(new NeighborObservation(id, address.ToString(),
                    string.Join(':', Enumerable.Range(0, 6).Select(position => mac.Substring(position * 2, 2))),
                    ((NeighborState)row.State).ToString()));
            }
        }
        finally
        {
            FreeMibTable(table);
        }
        return observations;
    }

    public static (NetworkAdapterInfo Adapter, IPAddress Address)? FindGateway(IReadOnlyList<NetworkAdapterInfo> adapters)
    {
        foreach (var adapter in adapters.Where(item => item.CanReadNeighbors).OrderByDescending(item => item.DefaultV4 || item.DefaultV6))
        {
            foreach (var value in adapter.Gateways)
            {
                if (!IPAddress.TryParse(value, out var address) || !IsPrivateGateway(address))
                {
                    continue;
                }
                var familyIndex = address.AddressFamily == AddressFamily.InterNetwork ? adapter.IndexV4 : adapter.IndexV6;
                if (familyIndex > 0 && TryGetRouteInterface(address, out var routeIndex) && routeIndex == familyIndex)
                {
                    return (adapter, address);
                }
            }
        }
        return null;
    }

    private static bool IsPrivateGateway(IPAddress address)
    {
        if (address.AddressFamily == AddressFamily.InterNetworkV6)
        {
            return address.IsIPv6LinkLocal && address.ScopeId > 0;
        }
        var bytes = address.GetAddressBytes();
        return bytes[0] == 10 || (bytes[0] == 192 && bytes[1] == 168) ||
            (bytes[0] == 172 && bytes[1] is >= 16 and <= 31);
    }

    private static bool TryGetRouteInterface(IPAddress address, out int index) =>
        GetBestInterfaceEx(address.AddressFamily == AddressFamily.InterNetwork
            ? new IPEndPoint(address, 0).Serialize().Buffer.Span[..16].ToArray()
            : new IPEndPoint(address, 0).Serialize().Buffer.Span[..28].ToArray(), out index) == 0;

    private static IPAddress Address(IntPtr row, ushort family)
    {
        var bytes = new byte[family == 2 ? 4 : 16];
        Marshal.Copy(row + (family == 2 ? 4 : 8), bytes, 0, bytes.Length);
        return family == 2 ? new IPAddress(bytes) : new IPAddress(bytes, unchecked((uint)Marshal.ReadInt32(row, 24)));
    }

    private enum NeighborState { Unreachable, Incomplete, Probe, Delay, Stale, Reachable, Permanent }

    [StructLayout(LayoutKind.Explicit, Size = 88)]
    private struct NativeRow
    {
        [FieldOffset(0)] public ushort Family;
        [FieldOffset(28)] public int InterfaceIndex;
        [FieldOffset(32)] public ulong InterfaceLuid;
        [FieldOffset(40)] public byte PhysicalAddress;
        [FieldOffset(72)] public int PhysicalLength;
        [FieldOffset(76)] public int State;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct NativeTable
    {
        public int Count;
        public NativeRow First;
    }

    [DllImport("iphlpapi.dll")]
    private static extern int GetIpNetTable2(ushort family, out IntPtr table);

    [DllImport("iphlpapi.dll")]
    private static extern void FreeMibTable(IntPtr table);

    [DllImport("iphlpapi.dll")]
    private static extern int GetBestInterfaceEx(byte[] destination, out int bestInterfaceIndex);
}
