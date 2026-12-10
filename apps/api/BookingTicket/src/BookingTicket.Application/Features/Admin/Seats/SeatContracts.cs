using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text;

namespace BookingTicket.Application.Features.Admin.Seats
{
    public sealed record SeatDto(
        int SeatId,
        int RoomId,
        string SeatRow,
        int SeatNumber,
        string SeatType,
        bool IsActive);

    public sealed record GenerateSeatsRequest(
        [Required, RegularExpression("^(Normal|VIP|Couple)$")] string DefaultSeatType,
        [Range(1,30)] int Rows,
        [Range(1,50)] int SeatsPerRow,
        IReadOnlyCollection<string>? CoupleRows = null);

    public sealed record UpdateSeatTypeRequest(
        [Required, RegularExpression("^(Normal|VIP|Couple)$")] string SeatType);

    public sealed record UpdateSeatActiveRequest(bool IsActive);
}
