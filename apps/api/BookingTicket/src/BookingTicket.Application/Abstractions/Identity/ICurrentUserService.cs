using System;
using System.Collections.Generic;
using System.Text;

namespace BookingTicket.Application.Abstractions.Identity
{
    public interface ICurrentUserService
    {
        int? UserId { get; }
    }
}
