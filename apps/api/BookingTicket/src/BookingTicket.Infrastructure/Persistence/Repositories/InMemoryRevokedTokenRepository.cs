using System.Collections.Concurrent;
using BookingTicket.Application.Abstractions.Persistence;

namespace BookingTicket.Infrastructure.Persistence.Repositories;

public sealed class InMemoryRevokedTokenRepository : IRevokedTokenRepository
{
    private readonly ConcurrentDictionary<string, DateTime> _revokedTokens = new();

    public Task RevokeAsync(string tokenId, DateTime expiresAtUtc, CancellationToken cancellationToken = default)
    {
        _revokedTokens[tokenId] = expiresAtUtc;
        return Task.CompletedTask;
    }

    public Task<bool> IsRevokedAsync(string tokenId, CancellationToken cancellationToken = default)
    {
        // Prune expired tokens opportunistically
        var now = DateTime.UtcNow;
        foreach (var key in _revokedTokens.Keys.ToArray())
        {
            if (_revokedTokens.TryGetValue(key, out var exp) && exp <= now)
                _revokedTokens.TryRemove(key, out _);
        }

        return Task.FromResult(
            _revokedTokens.TryGetValue(tokenId, out var expiresAt) && expiresAt > now);
    }
}
