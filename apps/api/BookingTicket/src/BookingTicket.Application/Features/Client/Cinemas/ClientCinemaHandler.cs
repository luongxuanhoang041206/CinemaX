using BookingTicket.Application.Abstractions.Persistence;
using BookingTicket.Application.Features.Shared.Contracts;

namespace BookingTicket.Application.Features.Client.Cinemas;

public sealed class ClientCinemaHandler(ICinemaRepository repository)
{
    public Task<IReadOnlyList<CinemaDto>> ListActiveAsync(
        string? city,
        string? search,
        CancellationToken ct = default) =>
        repository.ListActiveAsync(city, search, ct);

    public Task<CinemaDto?> GetActiveByIdAsync(int id, CancellationToken ct = default) =>
        repository.GetByIdAsync(id, activeOnly: true, ct);
}
