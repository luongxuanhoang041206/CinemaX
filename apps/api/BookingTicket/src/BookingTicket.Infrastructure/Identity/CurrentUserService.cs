using System;
using System.Collections.Generic;
using System.Text;

using System.Security.Claims;
using BookingTicket.Application.Abstractions.Identity;
using Microsoft.AspNetCore.Http;

namespace BookingTicket.Infrastructure.Identity;

public sealed class CurrentUserService(IHttpContextAccessor accessor) : ICurrentUserService
{
    public int? UserId
    {
        get
        {
            var value = accessor.HttpContext?.User
                .FindFirstValue(ClaimTypes.NameIdentifier);

            return int.TryParse(value, out var id) ? id : null;
        }
    }
}