using System;
using System.Collections.Generic;

namespace BookingTicket.Infrastructure.Entities.Scaffolded;

public partial class Booking
{
    public int BookingId { get; set; }

    public int UserId { get; set; }

    public int ShowtimeId { get; set; }

    public string? BookingCode { get; set; }

    public string Status { get; set; } = null!;

    public decimal SubtotalAmount { get; set; }

    public decimal DiscountAmount { get; set; }

    public decimal? TotalAmount { get; set; }

    public DateTime? ExpiresAt { get; set; }

    public DateTime? TicketEmailSentAt { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }

    public byte[] RowVersion { get; set; } = null!;

    public virtual ICollection<BookingCombo> BookingCombos { get; set; } = new List<BookingCombo>();

    public virtual ICollection<BookingDetail> BookingDetails { get; set; } = new List<BookingDetail>();

    public virtual ICollection<BookingFood> BookingFoods { get; set; } = new List<BookingFood>();

    public virtual Payment? Payment { get; set; }

    public virtual PromotionRedemption? PromotionRedemption { get; set; }

    public virtual Showtime Showtime { get; set; } = null!;

    public virtual ICollection<ShowtimeSeat> ShowtimeSeats { get; set; } = new List<ShowtimeSeat>();

    public virtual User User { get; set; } = null!;
}
