using System.Security.Cryptography;
using Microsoft.EntityFrameworkCore;

namespace WireVanta.Persistence;

public sealed partial class SqliteStore
{
    public async Task<byte[]> ReadApplicationIdentityKeyAsync(CancellationToken cancellationToken)
    {
        EnsureOpen();
        await using var db = new StoreDbContext(options);
        var key = await db.ApplicationIdentityKeys.Select(row => row.Key).SingleOrDefaultAsync(cancellationToken);
        if (key is not null) return key;

        var candidate = RandomNumberGenerator.GetBytes(32);
        try
        {
            await db.Database.ExecuteSqlInterpolatedAsync(
                $"INSERT OR IGNORE INTO ApplicationIdentityKeys (Id, Key) VALUES (1, {candidate})", cancellationToken);
        }
        finally
        {
            CryptographicOperations.ZeroMemory(candidate);
        }
        return await db.ApplicationIdentityKeys.Select(row => row.Key).SingleAsync(cancellationToken);
    }
}
