using System;
using System.Collections.Generic;
using System.Text;

namespace BookingTicket.Application.Abstractions.Persistence
{
    public interface IPasswordResetTokenRepository
    {
        Task SaveAsync(
            int userId,
            string tokenHash,
            DateTime expiresAtUtc,
            CancellationToken cancellationToken = default);

        Task<bool> ResetPasswordAsync(
            string tokenHash,
            string newPasswordHash,
            DateTime nowUtc,
            CancellationToken cancellationToken = default);
    }
}
