namespace BookingTicket.Application.Features.Admin.Tickets;

public sealed record CheckInRequest(string Value);
public sealed record CheckInResponse(int TicketId, string TicketCode, string Status, DateTime CheckedInAt,
    string MovieTitle, DateOnly ShowDate, TimeOnly StartTime, string CinemaName, string RoomName, string SeatLabel);
