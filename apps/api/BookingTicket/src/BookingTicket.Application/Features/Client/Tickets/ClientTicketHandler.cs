using BookingTicket.Application.Abstractions.Persistence;

namespace BookingTicket.Application.Features.Client.Tickets;

public sealed class ClientTicketHandler(ITicketRepository repository)
{
    public Task<IReadOnlyList<TicketDto>> MineAsync(int userId, CancellationToken ct) =>
        repository.MineAsync(userId, ct);
    public Task<IReadOnlyList<TicketDto>> BookingAsync(int userId, int bookingId, CancellationToken ct) =>
        repository.BookingAsync(userId, bookingId, ct);
}
