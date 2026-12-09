using System;
using System.Collections.Generic;
using System.Text;

namespace BookingTicket.Application.DTOs
{
    public sealed record AuthResponse(
        string AccessToken,
        DateTime ExpiresAtUtc,
        UserDto User);
}
