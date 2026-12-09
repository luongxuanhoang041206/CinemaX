using System;
using System.Collections.Generic;
using System.Text;

using BookingTicket.Application.Abstractions.Persistence;
using BookingTicket.Application.Features.Shared.Authentication;
using BookingTicket.Domain.Enums;
using BookingTicket.Infrastructure.Entities.Scaffolded;
using Microsoft.EntityFrameworkCore;
using ScaffoldedDbContext =
    BookingTicket.Infrastructure.Persistence.Scaffolded.AppDbContext;

namespace BookingTicket.Infrastructure.Persistence.Repositories;

public sealed class UserRepository(ScaffoldedDbContext db) : IUserRepository
{
    public async Task<AuthUser?> FindByEmailAsync(
        string normalizedEmail,
        CancellationToken cancellationToken = default)
    {
        var entity = await db.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(
                x => x.Email.ToUpper() == normalizedEmail,
                cancellationToken);

        return entity is null ? null : ToModel(entity);
    }

    public async Task<AuthUser?> FindByIdAsync(
        int userId,
        CancellationToken cancellationToken = default)
    {
        var entity = await db.Users
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.UserId == userId, cancellationToken);

        return entity is null ? null : ToModel(entity);
    }

    public async Task<bool> EmailExistsAsync(
        string normalizedEmail,
        CancellationToken cancellationToken = default)
    {
        return await db.Users.AnyAsync(
            x => x.Email.ToUpper() == normalizedEmail,
            cancellationToken);
    }

    public async Task<AuthUser> CreateCustomerAsync(
        string fullName,
        string email,
        string passwordHash,
        string? phone,
        CancellationToken cancellationToken = default)
    {
        var entity = new User
        {
            FullName = fullName.Trim(),
            Email = email.Trim(),
            PasswordHash = passwordHash,
            Phone = phone?.Trim(),
            Role = UserRole.Customer,
            IsActive = true
        };

        db.Users.Add(entity);

        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            // Phòng trường hợp hai request đăng ký cùng email đồng thời.
            if (await EmailExistsAsync(
                    email.Trim().ToUpperInvariant(),
                    cancellationToken))
            {
                throw new InvalidOperationException("Email đã được sử dụng.");
            }

            throw;
        }

        return ToModel(entity);
    }

    private static AuthUser ToModel(User entity) => new(
        entity.UserId,
        entity.FullName,
        entity.Email,
        entity.PasswordHash,
        entity.Phone,
        entity.Role,
        entity.IsActive,
        entity.CreatedAt,
        entity.UpdatedAt);
}