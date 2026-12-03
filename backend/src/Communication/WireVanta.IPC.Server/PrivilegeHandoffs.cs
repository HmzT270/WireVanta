using System.Security.Cryptography;
using System.Text;

namespace WireVanta.IPC.Server;

public enum NativeOperation
{
    EnableOwnedFirewallRule,
    DisableOwnedFirewallRule
}

public sealed record NativeOperationRequest(NativeOperation Operation, Guid TargetId, long Revision,
    string TargetPath = "", bool OriginalEnabled = false, bool OriginallyExists = false, int ProcessId = 0);
public sealed record WindowsCaller(string Sid, uint SessionId, bool ElevatedAdministrator);
public sealed record OperationTicket(string Id, string Token);
public sealed record OperationApproval(NativeOperationRequest Request, WindowsCaller Requester, WindowsCaller Approver);

public sealed class PrivilegeHandoffs(TimeProvider clock)
{
    private readonly Dictionary<string, Entry> entries = new(StringComparer.Ordinal);
    private readonly object gate = new();

    public OperationTicket Prepare(WindowsCaller requester, NativeOperationRequest request)
    {
        if (string.IsNullOrWhiteSpace(requester.Sid) || requester.SessionId == 0 || request.TargetId == Guid.Empty ||
            request.Revision < 0 || !Enum.IsDefined(request.Operation))
        {
            throw new ArgumentException("INVALID_ARGUMENT", nameof(request));
        }

        lock (gate)
        {
            var now = clock.GetUtcNow();
            foreach (var expired in entries.Where(item => item.Value.Expires <= now).Select(item => item.Key).ToArray())
            {
                entries.Remove(expired);
            }
            if (entries.Count >= 64)
            {
                throw new InvalidOperationException("RESOURCE_EXHAUSTED");
            }

            var id = CreateSecret(16);
            var token = CreateSecret(32);
            entries.Add(id, new Entry(requester, request, Digest(token), now.AddSeconds(120)));
            return new OperationTicket(id, token);
        }
    }

    public bool Authorize(string id, string token, WindowsCaller requester)
    {
        lock (gate)
        {
            var entry = GetActive(id);
            if (entry is null || entry.Requester != requester || entry.Authorized ||
                !Verify(entry.RequestDigest, token))
            {
                return false;
            }

            entry.Authorized = true;
            return true;
        }
    }

    public OperationTicket? Approve(string id, WindowsCaller administrator)
    {
        lock (gate)
        {
            var entry = GetActive(id);
            if (entry is null || !CanApprove(entry, administrator) || entry.Approver is not null)
            {
                return null;
            }

            var token = CreateSecret(32);
            entry.Approver = administrator;
            entry.ExecutionDigest = Digest(token);
            entry.ExecutionExpires = clock.GetUtcNow().AddSeconds(30);
            return new OperationTicket(id, token);
        }
    }

    public OperationApproval? Describe(string id, WindowsCaller administrator)
    {
        lock (gate)
        {
            var entry = GetActive(id);
            return entry is not null && CanApprove(entry, administrator)
                ? new OperationApproval(entry.Request, entry.Requester, administrator) : null;
        }
    }

    public NativeOperationRequest? Claim(OperationTicket ticket, WindowsCaller administrator) =>
        ClaimAuthenticated(ticket, administrator)?.Request;

    public OperationApproval? ClaimAuthenticated(OperationTicket ticket, WindowsCaller administrator)
    {
        lock (gate)
        {
            var entry = GetActive(ticket.Id);
            if (entry?.ExecutionDigest is null || administrator != entry.Approver ||
                entry.ExecutionExpires <= clock.GetUtcNow() || !Verify(entry.ExecutionDigest, ticket.Token))
            {
                return null;
            }

            entries.Remove(ticket.Id);
            return new OperationApproval(entry.Request, entry.Requester, administrator);
        }
    }

    public bool Cancel(string id, WindowsCaller requester)
    {
        lock (gate)
        {
            return GetActive(id)?.Requester == requester && entries.Remove(id);
        }
    }

    private Entry? GetActive(string id) => entries.TryGetValue(id, out var entry) && clock.GetUtcNow() < entry.Expires
        ? entry
        : null;

    private static bool CanApprove(Entry entry, WindowsCaller admin) =>
        entry.Authorized && admin.ElevatedAdministrator && !string.IsNullOrWhiteSpace(admin.Sid) &&
        admin.SessionId == entry.Requester.SessionId;

    private static bool Verify(byte[] digest, string token) =>
        token.Length == 64 && CryptographicOperations.FixedTimeEquals(digest, Digest(token));

    private static string CreateSecret(int bytes) => Convert.ToHexString(RandomNumberGenerator.GetBytes(bytes));
    private static byte[] Digest(string token) => SHA256.HashData(Encoding.ASCII.GetBytes(token));

    private sealed class Entry(WindowsCaller requester, NativeOperationRequest request, byte[] digest, DateTimeOffset expires)
    {
        public WindowsCaller Requester { get; } = requester;
        public NativeOperationRequest Request { get; } = request;
        public byte[] RequestDigest { get; } = digest;
        public DateTimeOffset Expires { get; } = expires;
        public bool Authorized { get; set; }
        public WindowsCaller? Approver { get; set; }
        public byte[]? ExecutionDigest { get; set; }
        public DateTimeOffset ExecutionExpires { get; set; }
    }
}
