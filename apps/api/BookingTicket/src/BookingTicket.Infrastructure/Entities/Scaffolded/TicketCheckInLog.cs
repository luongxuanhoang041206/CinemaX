using System;
using System.Collections.Generic;

namespace BookingTicket.Infrastructure.Entities.Scaffolded;

public partial class TicketCheckInLog
{
    public long TicketCheckInLogId { get; set; }

    public int TicketId { get; set; }

    public int? StaffId { get; set; }

    public string Action { get; set; } = null!;

    public string? Message { get; set; }

    public DateTime CreatedAt { get; set; }

    public virtual User? Staff { get; set; }

    public virtual Ticket Ticket { get; set; } = null!;
}
