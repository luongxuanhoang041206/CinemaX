using System.ComponentModel.DataAnnotations;

namespace BookingTicket.Application.Features.Admin.Users;

public sealed record AdminCustomerDto(
    int Id,
    string FullName,
    string Email,
    string? Phone,
    string Role,
    bool Status,
    DateTime CreatedAt,
    int BookingCount,
    decimal TotalSpent);

public sealed record CustomerBookingHistoryDto(
    int BookingId,
    string MovieTitle,
    string StartTime,
    string ShowDate,
    IReadOnlyList<string> Seats,
    DateTime BookingDate,
    decimal TotalAmount,
    string Status);

public sealed record AdminUserDto(
    int Id,
    string FullName,
    string Email,
    string? Phone,
    string Role,
    bool Status,
    DateTime CreatedAt);

public sealed record CreateUserRequest(
    [Required, StringLength(100, MinimumLength = 1)] string FullName,
    [Required, EmailAddress, StringLength(100)] string Email,
    [Required, StringLength(100, MinimumLength = 6)] string Password,
    [StringLength(15)] string? Phone,
    [Required, StringLength(20)] string Role,
    bool Status = true);

public sealed record UpdateUserRequest(
    [Required, StringLength(100, MinimumLength = 1)] string FullName,
    [StringLength(100)] string? Password,
    [StringLength(15)] string? Phone,
    [Required, StringLength(20)] string Role,
    bool Status = true);

public sealed record UpdateUserRoleRequest(
    [Required, StringLength(20)] string Role);

public sealed record ToggleUserStatusDto(
    int Id,
    bool Status,
    bool IsActive,
    string Message);
