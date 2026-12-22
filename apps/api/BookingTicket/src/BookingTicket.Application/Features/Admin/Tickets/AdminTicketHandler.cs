using BookingTicket.Application.Abstractions.Persistence;

namespace BookingTicket.Application.Features.Admin.Tickets;

public sealed class AdminTicketHandler(ITicketRepository repository)
{
    public Task<CheckInResponse> CheckInAsync(int staffId, CheckInRequest request, CancellationToken ct) =>
        repository.CheckInAsync(staffId, request, ct);
}
