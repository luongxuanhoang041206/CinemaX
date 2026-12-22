using BookingTicket.Application.Features.Admin.Tickets;
using BookingTicket.Application.Features.Client.Tickets;

namespace BookingTicket.Application.Abstractions.Persistence;

public interface ITicketRepository
{
    Task<IReadOnlyList<TicketDto>> MineAsync(int userId, CancellationToken ct);
    Task<IReadOnlyList<TicketDto>> BookingAsync(int userId, int bookingId, CancellationToken ct);
    Task<CheckInResponse> CheckInAsync(int staffId, CheckInRequest request, CancellationToken ct);
}
