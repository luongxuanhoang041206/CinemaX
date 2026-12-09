using BookingTicket.Application.Abstractions.Persistence;
using BookingTicket.Application.Features.Shared.Common;
using BookingTicket.Application.Features.Shared.Contracts;

namespace BookingTicket.Application.Features.Admin.Movies;

public sealed class AdminMovieHandler(IMovieRepository repository)
{
    public Task<PageResult<MovieDto>> ListAsync(
        string? search,
        string? status,
        int? genreId,
        int page,
        int pageSize,
        CancellationToken ct = default) =>
        repository.ListAsync(search, status, genreId, page, pageSize, ct);

    public Task<MovieDto?> GetByIdAsync(int id, CancellationToken ct = default) =>
        repository.GetByIdAsync(id, ct);

    public Task<MovieDto> CreateAsync(MovieRequest request, CancellationToken ct = default) =>
        repository.CreateAsync(request, ct);

    public Task<MovieDto?> UpdateAsync(int id, MovieRequest request, CancellationToken ct = default) =>
        repository.UpdateAsync(id, request, ct);

    public Task<bool> DeleteAsync(int id, CancellationToken ct = default) =>
        repository.DeleteAsync(id, ct);
}
