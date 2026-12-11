using System.ComponentModel.DataAnnotations;

namespace BookingTicket.Application.Features.Admin.Showtimes;

public sealed record ShowtimeDto(
    int ShowtimeId,
    int MovieId,
    string MovieTitle,
    int RoomId,
    string RoomName,
    int CinemaId,
    DateOnly ShowDate,
    TimeOnly StartTime,
    TimeOnly EndTime,
    decimal BasePrice,
    decimal VipMultiplier,
    string Status,
    DateTime CreatedAt,
    DateTime? UpdatedAt);

public sealed record ShowtimeRequest(
    [Range(1, int.MaxValue)] int MovieId,
    [Range(1, int.MaxValue)] int RoomId,
    DateOnly ShowDate,
    TimeOnly StartTime,
    [Range(typeof(decimal), "0.01", "100000000")] decimal BasePrice,
    [Range(typeof(decimal), "1.00", "10.00")] decimal VipMultiplier);

public sealed record ShowtimeSeatDto(
    int SeatId,
    string SeatRow,
    int SeatNumber,
    string SeatType,
    string Status);
