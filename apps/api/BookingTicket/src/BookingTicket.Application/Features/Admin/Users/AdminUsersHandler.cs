using BookingTicket.Application.Abstractions.Identity;
using BookingTicket.Application.Abstractions.Persistence;
using BookingTicket.Domain.Enums;
using BookingTicket.Domain.Exceptions;

namespace BookingTicket.Application.Features.Admin.Users;

public sealed class AdminUsersHandler(
    IUserManagementRepository repository,
    IPasswordHasher passwordHasher)
{
    public Task<IReadOnlyList<AdminCustomerDto>> ListCustomersAsync(
        string? search,
        CancellationToken ct = default) =>
        repository.ListCustomersAsync(search, ct);

    public Task<IReadOnlyList<CustomerBookingHistoryDto>> GetCustomerBookingsAsync(
        int customerId,
        CancellationToken ct = default) =>
        repository.GetCustomerBookingsAsync(customerId, ct);

    public Task<IReadOnlyList<AdminUserDto>> ListStaffAsync(CancellationToken ct = default) =>
        repository.ListStaffAsync(ct);

    public Task<AdminUserDto> CreateUserAsync(
        CreateUserRequest request,
        int actorUserId,
        CancellationToken ct = default)
    {
        var role = NormalizeRole(request.Role);
        var passwordHash = passwordHasher.Hash(request.Password);
        return repository.CreateUserAsync(
            request.FullName,
            request.Email,
            passwordHash,
            request.Phone,
            role,
            request.Status,
            actorUserId,
            ct);
    }

    public Task<AdminUserDto?> UpdateUserAsync(
        int userId,
        UpdateUserRequest request,
        int actorUserId,
        CancellationToken ct = default)
    {
        var role = NormalizeRole(request.Role);
        string? newHash = null;
        if (!string.IsNullOrWhiteSpace(request.Password))
        {
            if (request.Password.Length < 6)
            {
                throw new AppValidationException("Mật khẩu mới phải có ít nhất 6 ký tự.");
            }
            newHash = passwordHasher.Hash(request.Password);
        }

        return repository.UpdateUserAsync(
            userId,
            request.FullName,
            newHash,
            request.Phone,
            role,
            request.Status,
            actorUserId,
            ct);
    }

    public Task<ToggleUserStatusDto?> ToggleUserStatusAsync(
        int userId,
        int actorUserId,
        CancellationToken ct = default) =>
        repository.ToggleUserStatusAsync(userId, actorUserId, ct);

    public Task<AdminUserDto?> UpdateUserRoleAsync(
        int userId,
        UpdateUserRoleRequest request,
        int actorUserId,
        CancellationToken ct = default)
    {
        var role = NormalizeRole(request.Role);
        return repository.UpdateUserRoleAsync(userId, role, actorUserId, ct);
    }

    private static string NormalizeRole(string? role)
    {
        var value = (role ?? string.Empty).Trim();
        if (string.Equals(value, UserRole.Admin, StringComparison.OrdinalIgnoreCase)) return UserRole.Admin;
        if (string.Equals(value, UserRole.Staff, StringComparison.OrdinalIgnoreCase)) return UserRole.Staff;
        if (string.Equals(value, UserRole.Customer, StringComparison.OrdinalIgnoreCase)) return UserRole.Customer;

        throw new AppValidationException("Role phải là một trong các giá trị: Admin, Staff, Customer.");
    }
}
