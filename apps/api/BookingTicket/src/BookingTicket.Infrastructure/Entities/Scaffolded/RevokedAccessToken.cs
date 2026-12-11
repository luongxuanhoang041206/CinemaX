using System;
using System.Collections.Generic;

namespace BookingTicket.Infrastructure.Entities.Scaffolded;

public partial class RevokedAccessToken
{
    public string Jti { get; set; } = null!;

    public DateTime ExpiresAtUtc { get; set; }

    public DateTime RevokedAtUtc { get; set; }
}
