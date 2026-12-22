using BookingTicket.Application.Features.Admin.Users;

namespace BookingTicket.Application.Abstractions.Persistence;

public interface IUserManagementRepository
{
    Task<IReadOnlyList<AdminCustomerDto>> ListCustomersAsync(
        string? search,
        CancellationToken ct = default);

    Task<IReadOnlyList<CustomerBookingHistoryDto>> GetCustomerBookingsAsync(
        int customerId,
        CancellationToken ct = default);

    Task<IReadOnlyList<AdminUserDto>> ListStaffAsync(
        CancellationToken ct = default);

    Task<AdminUserDto> CreateUserAsync(
        string fullName,
        string email,
        string passwordHash,
        string? phone,
        string role,
        bool isActive,
        int actorUserId,
        CancellationToken ct = default);

    Task<AdminUserDto?> UpdateUserAsync(
        int userId,
        string fullName,
        string? newPasswordHash,
        string? phone,
        string role,
        bool isActive,
        int actorUserId,
        CancellationToken ct = default);

    Task<ToggleUserStatusDto?> ToggleUserStatusAsync(
        int userId,
        int actorUserId,
        CancellationToken ct = default);

    Task<AdminUserDto?> UpdateUserRoleAsync(
        int userId,
        string role,
        int actorUserId,
        CancellationToken ct = default);
}
