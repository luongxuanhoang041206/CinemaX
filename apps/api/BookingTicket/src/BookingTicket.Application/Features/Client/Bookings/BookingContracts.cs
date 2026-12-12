using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text;

namespace BookingTicket.Application.Features.Client.Bookings
{

    public sealed record HoldSeatsRequest(
        [Required, MinLength(1), MaxLength(10)]
        IReadOnlyCollection<int> SeatIds);

    public sealed record HoldSeatsResponse(
        int BookingId,
        int ShowtimeId,
        DateTime HeldUntilUtc,
        IReadOnlyCollection<int> SeatIds);

    public sealed record BookingItemRequest(
    [Range(1, int.MaxValue)] int ItemId,
    [Range(1, 20)] int Quantity);

    public sealed record CreateBookingRequest(
        [Range(1, int.MaxValue)] int BookingId,
        IReadOnlyCollection<BookingItemRequest>? Foods = null,
        IReadOnlyCollection<BookingItemRequest>? Combos = null);

    public sealed record BookingSeatDto(
        int SeatId,
        string SeatRow,
        int SeatNumber,
        string SeatType,
        decimal Price);

    public sealed record BookingProductDto(
        int ItemId,
        string Name,
        int Quantity,
        decimal UnitPrice,
        decimal LineTotal);

    public sealed record BookingDto(
        int BookingId,
        string? BookingCode,
        int UserId,
        int ShowtimeId,
        string MovieTitle,
        string CinemaName,
        string RoomName,
        DateOnly ShowDate,
        TimeOnly StartTime,
        string Status,
        decimal SubtotalAmount,
        decimal DiscountAmount,
        decimal? TotalAmount,
        DateTime? ExpiresAt,
        DateTime CreatedAt,
        IReadOnlyList<BookingSeatDto> Seats,
        IReadOnlyList<BookingProductDto> Foods,
        IReadOnlyList<BookingProductDto> Combos);

    public sealed record AdminBookingFilter(
        DateOnly? FromDate,
        DateOnly? ToDate,
        string? Status,
        int? CinemaId,
        int Page = 1,
        int PageSize = 20);
}
