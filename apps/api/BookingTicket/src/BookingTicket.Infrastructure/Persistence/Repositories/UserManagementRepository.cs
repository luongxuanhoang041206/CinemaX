using BookingTicket.Application.Abstractions.Persistence;
using BookingTicket.Application.Features.Admin.Users;
using BookingTicket.Domain.Enums;
using BookingTicket.Domain.Exceptions;
using BookingTicket.Infrastructure.Entities.Scaffolded;
using Microsoft.EntityFrameworkCore;
using ScaffoldedDbContext = BookingTicket.Infrastructure.Persistence.Scaffolded.AppDbContext;

namespace BookingTicket.Infrastructure.Persistence.Repositories;

public sealed class UserManagementRepository(ScaffoldedDbContext db) : IUserManagementRepository
{
    public async Task<IReadOnlyList<AdminCustomerDto>> ListCustomersAsync(
        string? search,
        CancellationToken ct = default)
    {
        var query = db.Users
            .AsNoTracking()
            .Where(u => u.Role == UserRole.Customer);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(u =>
                u.FullName.Contains(term) ||
                u.Email.Contains(term) ||
                (u.Phone != null && u.Phone.Contains(term)));
        }

        return await query
            .OrderByDescending(u => u.UserId)
            .Select(u => new AdminCustomerDto(
                u.UserId,
                u.FullName,
                u.Email,
                u.Phone,
                u.Role,
                u.IsActive,
                u.CreatedAt,
                u.Bookings.Count(),
                u.Bookings
                    .Where(b => b.Status == "Confirmed" || b.Status == "Paid")
                    .Sum(b => (decimal?)b.TotalAmount) ?? 0m))
            .ToListAsync(ct);
    }

    public async Task<IReadOnlyList<CustomerBookingHistoryDto>> GetCustomerBookingsAsync(
        int customerId,
        CancellationToken ct = default)
    {
        var rows = await db.Bookings
            .AsNoTracking()
            .Where(b => b.UserId == customerId)
            .OrderByDescending(b => b.CreatedAt)
            .Select(b => new
            {
                b.BookingId,
                MovieTitle = b.Showtime.Movie.Title,
                b.Showtime.StartTime,
                b.Showtime.ShowDate,
                Seats = b.BookingDetails
                    .Select(d => d.ShowtimeSeat.Seat.SeatRow + d.ShowtimeSeat.Seat.SeatNumber)
                    .ToList(),
                b.CreatedAt,
                b.TotalAmount,
                b.Status
            })
            .ToListAsync(ct);

        return rows
            .Select(r => new CustomerBookingHistoryDto(
                r.BookingId,
                r.MovieTitle,
                r.StartTime.ToString("HH:mm"),
                r.ShowDate.ToString("yyyy-MM-dd"),
                r.Seats,
                r.CreatedAt,
                r.TotalAmount ?? 0m,
                r.Status))
            .ToArray();
    }

    public async Task<IReadOnlyList<AdminUserDto>> ListStaffAsync(CancellationToken ct = default) =>
        await db.Users
            .AsNoTracking()
            .Where(u => u.Role != UserRole.Customer)
            .OrderByDescending(u => u.UserId)
            .Select(u => new AdminUserDto(
                u.UserId,
                u.FullName,
                u.Email,
                u.Phone,
                u.Role,
                u.IsActive,
                u.CreatedAt))
            .ToListAsync(ct);

    public async Task<AdminUserDto> CreateUserAsync(
        string fullName,
        string email,
        string passwordHash,
        string? phone,
        string role,
        bool isActive,
        int actorUserId,
        CancellationToken ct = default)
    {
        var normalizedEmail = email.Trim().ToUpperInvariant();
        if (await db.Users.AnyAsync(u => u.Email.ToUpper() == normalizedEmail, ct))
        {
            throw new AppConflictException("Email đã được sử dụng.");
        }

        var entity = new User
        {
            FullName = fullName.Trim(),
            Email = email.Trim(),
            PasswordHash = passwordHash,
            Phone = string.IsNullOrWhiteSpace(phone) ? null : phone.Trim(),
            Role = role,
            IsActive = isActive
        };

        db.Users.Add(entity);
        await db.SaveChangesAsync(ct);

        db.AuditLogs.Add(new AuditLog
        {
            UserId = actorUserId,
            Action = "CreateUser",
            EntityType = "User",
            EntityId = entity.UserId.ToString(),
            Details = $"Role={entity.Role}; IsActive={entity.IsActive}",
            Status = "Success"
        });
        await db.SaveChangesAsync(ct);

        return ToUserDto(entity);
    }

    public async Task<AdminUserDto?> UpdateUserAsync(
        int userId,
        string fullName,
        string? newPasswordHash,
        string? phone,
        string role,
        bool isActive,
        int actorUserId,
        CancellationToken ct = default)
    {
        var entity = await db.Users.FirstOrDefaultAsync(u => u.UserId == userId, ct);
        if (entity is null) return null;

        if (userId == actorUserId && !isActive)
        {
            throw new AppValidationException("Không thể tự khóa tài khoản của chính mình.");
        }

        if (userId == actorUserId && !string.Equals(role, UserRole.Admin, StringComparison.Ordinal))
        {
            throw new AppValidationException("Không thể tự hạ quyền Admin của chính mình.");
        }

        await EnsureNotLastActiveAdminAsync(entity, role, isActive, ct);

        entity.FullName = fullName.Trim();
        entity.Phone = string.IsNullOrWhiteSpace(phone) ? null : phone.Trim();
        entity.Role = role;
        entity.IsActive = isActive;
        if (!string.IsNullOrWhiteSpace(newPasswordHash))
        {
            entity.PasswordHash = newPasswordHash;
        }
        entity.UpdatedAt = DateTime.UtcNow;

        db.AuditLogs.Add(new AuditLog
        {
            UserId = actorUserId,
            Action = "UpdateUser",
            EntityType = "User",
            EntityId = entity.UserId.ToString(),
            Details = $"Role={entity.Role}; IsActive={entity.IsActive}",
            Status = "Success"
        });

        await db.SaveChangesAsync(ct);
        return ToUserDto(entity);
    }

    public async Task<ToggleUserStatusDto?> ToggleUserStatusAsync(
        int userId,
        int actorUserId,
        CancellationToken ct = default)
    {
        var entity = await db.Users.FirstOrDefaultAsync(u => u.UserId == userId, ct);
        if (entity is null) return null;

        if (userId == actorUserId && entity.IsActive)
        {
            throw new AppValidationException("Không thể tự khóa tài khoản của chính mình.");
        }

        var nextActive = !entity.IsActive;
        await EnsureNotLastActiveAdminAsync(entity, entity.Role, nextActive, ct);

        entity.IsActive = nextActive;
        entity.UpdatedAt = DateTime.UtcNow;

        db.AuditLogs.Add(new AuditLog
        {
            UserId = actorUserId,
            Action = nextActive ? "UnlockUser" : "LockUser",
            EntityType = "User",
            EntityId = entity.UserId.ToString(),
            Details = $"IsActive={nextActive}",
            Status = "Success"
        });

        await db.SaveChangesAsync(ct);

        var message = nextActive ? "Đã mở khóa tài khoản." : "Đã khóa tài khoản.";
        return new ToggleUserStatusDto(entity.UserId, entity.IsActive, entity.IsActive, message);
    }

    public async Task<AdminUserDto?> UpdateUserRoleAsync(
        int userId,
        string role,
        int actorUserId,
        CancellationToken ct = default)
    {
        var entity = await db.Users.FirstOrDefaultAsync(u => u.UserId == userId, ct);
        if (entity is null) return null;

        if (userId == actorUserId && !string.Equals(role, UserRole.Admin, StringComparison.Ordinal))
        {
            throw new AppValidationException("Không thể tự hạ quyền Admin của chính mình.");
        }

        await EnsureNotLastActiveAdminAsync(entity, role, entity.IsActive, ct);

        entity.Role = role;
        entity.UpdatedAt = DateTime.UtcNow;

        db.AuditLogs.Add(new AuditLog
        {
            UserId = actorUserId,
            Action = "UpdateUserRole",
            EntityType = "User",
            EntityId = entity.UserId.ToString(),
            Details = $"Role={role}",
            Status = "Success"
        });

        await db.SaveChangesAsync(ct);
        return ToUserDto(entity);
    }

    private async Task EnsureNotLastActiveAdminAsync(
        User target,
        string nextRole,
        bool nextActive,
        CancellationToken ct)
    {
        var wasActiveAdmin = target.Role == UserRole.Admin && target.IsActive;
        var staysActiveAdmin = nextRole == UserRole.Admin && nextActive;

        if (wasActiveAdmin && !staysActiveAdmin)
        {
            var otherActiveAdmins = await db.Users.AnyAsync(
                u => u.UserId != target.UserId && u.Role == UserRole.Admin && u.IsActive,
                ct);

            if (!otherActiveAdmins)
            {
                throw new AppConflictException("Không thể khóa hoặc hạ quyền Admin hoạt động cuối cùng.");
            }
        }
    }

    private static AdminUserDto ToUserDto(User entity) =>
        new(
            entity.UserId,
            entity.FullName,
            entity.Email,
            entity.Phone,
            entity.Role,
            entity.IsActive,
            entity.CreatedAt);
}
