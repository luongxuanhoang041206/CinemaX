namespace BookingTicket.Application.Features.Client.Tickets;

public sealed record TicketDto(
    int TicketId, int BookingId, string TicketCode, string QrToken, string Status,
    string MovieTitle, string CinemaName, string RoomName, DateOnly ShowDate,
    TimeOnly StartTime, string SeatRow, int SeatNumber, DateTime IssuedAt, DateTime? CheckedInAt);
