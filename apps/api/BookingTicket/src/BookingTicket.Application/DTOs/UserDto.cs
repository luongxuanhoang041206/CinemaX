using System;
using System.Collections.Generic;
using System.Text;

namespace BookingTicket.Application.DTOs
{
    public sealed record UserDto(
        int UserId,
        string FullName,
        string Email,
        string? Phone,
        string Role,
        bool IsActive,
        DateTime CreatedAt);
}
