using System;
using System.Collections.Generic;

namespace BookingTicket.Infrastructure.Entities.Scaffolded;

public partial class ShowtimeSeat
{
    public int ShowtimeSeatId { get; set; }

    public int ShowtimeId { get; set; }

    public int SeatId { get; set; }

    public string Status { get; set; } = null!;

    public int? BookingId { get; set; }

    public DateTime? HeldUntil { get; set; }

    public byte[] RowVersion { get; set; } = null!;

    public int? HeldByUserId { get; set; }

    public virtual Booking? Booking { get; set; }

    public virtual ICollection<BookingDetail> BookingDetails { get; set; } = new List<BookingDetail>();

    public virtual User? HeldByUser { get; set; }

    public virtual Seat Seat { get; set; } = null!;

    public virtual Showtime Showtime { get; set; } = null!;
}
