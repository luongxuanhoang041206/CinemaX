using BookingTicket.Application.Abstractions.Persistence;
using BookingTicket.Infrastructure.Entities.Scaffolded;
using Microsoft.EntityFrameworkCore;
using ScaffoldedDbContext = BookingTicket.Infrastructure.Persistence.Scaffolded.AppDbContext;

namespace BookingTicket.Infrastructure.Persistence.Repositories;

public sealed class DbRevokedTokenRepository(ScaffoldedDbContext db) : IRevokedTokenRepository
{
    public async Task RevokeAsync(string tokenId, DateTime expiresAtUtc, CancellationToken cancellationToken = default)
    {
        db.RevokedAccessTokens.Add(new RevokedAccessToken
        {
            Jti = tokenId,
            ExpiresAtUtc = expiresAtUtc,
            RevokedAtUtc = DateTime.UtcNow
        });
        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task<bool> IsRevokedAsync(string tokenId, CancellationToken cancellationToken = default)
    {
        return await db.RevokedAccessTokens
            .AnyAsync(t => t.Jti == tokenId && t.ExpiresAtUtc > DateTime.UtcNow, cancellationToken);
    }
}
