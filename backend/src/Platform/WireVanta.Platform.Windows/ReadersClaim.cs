using System.Security.Cryptography;
using System.Security.Principal;

namespace WireVanta.Platform.Windows;

public sealed record ReadersBinding(SecurityIdentifier Requester, SecurityIdentifier Approver, SecurityIdentifier Group,
    uint Session, int ProcessId, long CreatedFileTime);

public sealed class ReadersClaim(ReadersBinding approved, TimeProvider clock) : IDisposable
{
    private readonly object gate = new();
    private readonly byte[] token = RandomNumberGenerator.GetBytes(32);
    private readonly long created = clock.GetTimestamp();
    private bool finished;

    public byte[] ReadToken()
    {
        lock (gate) return finished ? [] : token.ToArray();
    }

    public bool TryConsume(ReadOnlySpan<byte> supplied, ReadersBinding current)
    {
        lock (gate)
        {
            if (finished) return false;
            var valid = approved == current && !approved.Requester.Equals(approved.Approver) &&
                approved.Session != 0 && approved.ProcessId > 0 && approved.CreatedFileTime > 0 &&
                clock.GetElapsedTime(created) < TimeSpan.FromSeconds(30) &&
                CryptographicOperations.FixedTimeEquals(token, supplied);
            finished = true;
            CryptographicOperations.ZeroMemory(token);
            return valid;
        }
    }

    public void Dispose()
    {
        lock (gate)
        {
            finished = true;
            CryptographicOperations.ZeroMemory(token);
        }
    }
}
