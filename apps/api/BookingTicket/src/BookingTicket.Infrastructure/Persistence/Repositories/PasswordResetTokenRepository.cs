using System;
using System.Collections.Generic;
using System.Text;

using BookingTicket.Application.Abstractions.Persistence;
using BookingTicket.Infrastructure.Entities.Scaffolded;
using Microsoft.EntityFrameworkCore;
using ScaffoldedDbContext =
    BookingTicket.Infrastructure.Persistence.Scaffolded.AppDbContext;

namespace BookingTicket.Infrastructure.Persistence.Repositories;

public sealed class PasswordResetTokenRepository(ScaffoldedDbContext db)
    : IPasswordResetTokenRepository
{
    public async Task SaveAsync(
        int userId,
        string tokenHash,
        DateTime expiresAtUtc,
        CancellationToken cancellationToken = default)
    {
        // Vô hiệu hóa token cũ chưa dùng của user trước khi cấp token mới.
        var oldTokens = await db.PasswordResetTokens
            .Where(x => x.UserId == userId &&
                        x.UsedAt == null &&
                        x.ExpiresAt > DateTime.UtcNow)
            .ToListAsync(cancellationToken);

        foreach (var oldToken in oldTokens)
        {
            oldToken.UsedAt = DateTime.UtcNow;
        }

        db.PasswordResetTokens.Add(new PasswordResetToken
        {
            UserId = userId,
            TokenHash = tokenHash,
            ExpiresAt = expiresAtUtc
        });

        await db.SaveChangesAsync(cancellationToken);
    }

    public async Task<bool> ResetPasswordAsync(
        string tokenHash,
        string newPasswordHash,
        DateTime nowUtc,
        CancellationToken cancellationToken = default)
    {
        await using var transaction =
            await db.Database.BeginTransactionAsync(cancellationToken);

        var resetToken = await db.PasswordResetTokens
            .Include(x => x.User)
            .FirstOrDefaultAsync(
                x => x.TokenHash == tokenHash &&
                     x.UsedAt == null &&
                     x.ExpiresAt > nowUtc,
                cancellationToken);

        if (resetToken is null || !resetToken.User.IsActive)
        {
            await transaction.RollbackAsync(cancellationToken);
            return false;
        }

        resetToken.UsedAt = nowUtc;
        resetToken.User.PasswordHash = newPasswordHash;
        resetToken.User.UpdatedAt = nowUtc;

        await db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return true;
    }
}
