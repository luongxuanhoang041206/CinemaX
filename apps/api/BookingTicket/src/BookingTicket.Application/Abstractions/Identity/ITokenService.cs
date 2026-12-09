using System;
using System.Collections.Generic;
using System.Text;

namespace BookingTicket.Application.Abstractions.Identity
{
    public sealed record IssuedToken(string Value, DateTime ExpiresAtUtc);

    public interface ITokenService
    {
        IssuedToken CreateAccessToken(int userId, string email, string role);
    }
}
