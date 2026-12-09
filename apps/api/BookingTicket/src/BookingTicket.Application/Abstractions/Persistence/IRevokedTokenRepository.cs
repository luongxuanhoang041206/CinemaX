using System;
using System.Collections.Generic;
using System.Text;

namespace BookingTicket.Application.Abstractions.Persistence;

public interface IRevokedTokenRepository
{
    Task RevokeAsync(
        string tokenId,
        DateTime expiresAtUtc,
        CancellationToken cancellationToken = default);

    Task<bool> IsRevokedAsync(
        string tokenId,
        CancellationToken cancellationToken = default);
}