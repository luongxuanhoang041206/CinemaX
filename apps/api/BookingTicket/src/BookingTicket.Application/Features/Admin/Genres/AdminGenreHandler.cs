using BookingTicket.Application.Abstractions.Persistence;
using BookingTicket.Application.Features.Shared.Contracts;

namespace BookingTicket.Application.Features.Admin.Genres;

public sealed class AdminGenreHandler(IGenreRepository repository)
{
    public Task<IReadOnlyList<GenreDto>> ListAsync(CancellationToken ct = default) =>
        repository.ListAsync(ct);

    public Task<GenreDto?> GetByIdAsync(int id, CancellationToken ct = default) =>
        repository.GetByIdAsync(id, ct);

    public Task<GenreDto> CreateAsync(GenreRequest request, CancellationToken ct = default) =>
        repository.CreateAsync(request, ct);

    public Task<GenreDto?> UpdateAsync(int id, GenreRequest request, CancellationToken ct = default) =>
        repository.UpdateAsync(id, request, ct);

    public Task<bool> DeleteAsync(int id, CancellationToken ct = default) =>
        repository.DeleteAsync(id, ct);
}
