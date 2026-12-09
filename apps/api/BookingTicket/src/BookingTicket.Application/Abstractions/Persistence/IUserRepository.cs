using System;
using System.Collections.Generic;
using System.Text;
using BookingTicket.Application.Features.Shared.Authentication;

namespace BookingTicket.Application.Abstractions.Persistence;

public interface IUserRepository
{
    Task<AuthUser?> FindByEmailAsync(
        string normalizedEmail,
        CancellationToken cancellationToken = default);

    Task<AuthUser?> FindByIdAsync(
        int userId,
        CancellationToken cancellationToken = default);

    Task<AuthUser> CreateCustomerAsync(
        string fullName,
        string email,
        string passwordHash,
        string? phone,
        CancellationToken cancellationToken = default);

    Task<bool> EmailExistsAsync(
        string normalizedEmail,
        CancellationToken cancellationToken = default);
}
