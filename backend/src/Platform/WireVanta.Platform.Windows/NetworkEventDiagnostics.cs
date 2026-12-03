namespace WireVanta.Platform.Windows;

internal readonly record struct NetworkHeader(int Level, ulong Keywords, int Length);

internal sealed class NetworkEventDiagnostics
{
    private const int MaximumShapes = 64;
    private readonly Dictionary<Shape, long> counts = [];
    private long omitted;

    public void Add(int id, int version, int opcode, NetworkHeader header, string outcome, TcpEventIdentity identity)
    {
        var key = new Shape(id, version, opcode, header, outcome, identity.IdField, identity.Endpoints.IsComplete);
        lock (counts)
        {
            if (counts.TryGetValue(key, out var count)) counts[key] = count + 1;
            else if (counts.Count < MaximumShapes) counts.Add(key, 1);
            else omitted++;
        }
    }

    public string[] Snapshot()
    {
        lock (counts)
        {
            var rows = counts.OrderBy(entry => entry.Key.Id).Select(entry =>
            {
                var (id, version, opcode, header, outcome, idField, hasEndpoints) = entry.Key;
                return FormattableString.Invariant(
                    $"id={id}; version={version}; opcode={opcode}; level={header.Level}; keywords=0x{header.Keywords:X16}; length={header.Length}; connid={idField}; endpoints={hasEndpoints}; outcome={outcome}; count={entry.Value}");
            }).ToList();
            if (omitted != 0) rows.Add(FormattableString.Invariant($"omittedShapeEvents={omitted}"));
            return rows.ToArray();
        }
    }

    private readonly record struct Shape(int Id, int Version, int Opcode, NetworkHeader Header, string Outcome,
        TcpIdField IdField, bool HasEndpoints);
}
