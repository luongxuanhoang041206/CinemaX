using System;
using System.Collections.Generic;
using System.Text;

namespace BookingTicket.Application.Features.Shared.Authentication;

public sealed record AuthUser(
    int UserId,
    string FullName,
    string Email,
    string PasswordHash,
    string? Phone,
    string Role,
    bool IsActive,
    DateTime CreatedAt,
    DateTime? UpdatedAt);