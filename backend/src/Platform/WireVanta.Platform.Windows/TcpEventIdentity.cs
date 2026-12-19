using System.Buffers.Binary;

namespace WireVanta.Platform.Windows;

internal readonly record struct TcpEndpoints(UInt128 Destination, UInt128 Source, uint Ports)
{
    public bool IsComplete => Destination != 0 && Source != 0 && (Ports & 0xffff) != 0 && (Ports >> 16) != 0;
}

internal enum TcpIdField { NotRead, Truncated, Zero, Present }

internal readonly record struct TcpEventIdentity(uint Id, TcpEndpoints Endpoints, TcpIdField IdField)
{
    public bool IsKnown => Id != 0 || Endpoints.IsComplete;

    // The IPv6 manifest uses two length-16 Binary fields instead of the IPv4 UInt32s.
    // Receive (11/27) and disconnect (13/29) share the template: PID, size, daddr, saddr, dport, sport, seqnum, connid.
    // Every event of one socket carries the same local/remote orientation, so a receive matches its connect key.
    private static int IdOffset(int eventId) => eventId switch
    {
        10 => 32,
        11 => 24,
        12 => 40,
        13 => 24,
        26 => 56,
        27 => 48,
        28 => 64,
        29 => 48,
        _ => 0
    };

    public static int CaptureLength(int eventId) => Math.Max(8, IdOffset(eventId) + sizeof(uint));

    public static TcpEventIdentity Read(int eventId, ReadOnlySpan<byte> payload)
    {
        var offset = IdOffset(eventId);
        if (offset == 0) return default;
        var hasId = payload.Length >= offset + sizeof(uint);
        var id = hasId ? BinaryPrimitives.ReadUInt32LittleEndian(payload[offset..]) : 0;
        var field = !hasId ? TcpIdField.Truncated : id == 0 ? TcpIdField.Zero : TcpIdField.Present;

        // Only compare the ordered addresses and ports in memory. Do not format or export them.
        var endpoints = ReadEndpoints(payload, eventId is >= 26 and <= 29);
        return new(id, endpoints.IsComplete ? endpoints : default, field);
    }

    private static TcpEndpoints ReadEndpoints(ReadOnlySpan<byte> payload, bool ipv6)
    {
        if (ipv6)
        {
            if (payload.Length < 44 || IsScopedIpv6(payload[8..]) || IsScopedIpv6(payload[24..])) return default;
            return new(BinaryPrimitives.ReadUInt128LittleEndian(payload[8..]),
                BinaryPrimitives.ReadUInt128LittleEndian(payload[24..]), BinaryPrimitives.ReadUInt32LittleEndian(payload[40..]));
        }
        if (payload.Length < 20) return default;
        return new(BinaryPrimitives.ReadUInt32LittleEndian(payload[8..]), BinaryPrimitives.ReadUInt32LittleEndian(payload[12..]),
            BinaryPrimitives.ReadUInt32LittleEndian(payload[16..]));
    }

    // The event prefix has no zone ID for scoped IPv6 addresses.
    private static bool IsScopedIpv6(ReadOnlySpan<byte> address) =>
        address[0] == 0xff || (address[0] == 0xfe && (address[1] & 0x80) != 0);
}
