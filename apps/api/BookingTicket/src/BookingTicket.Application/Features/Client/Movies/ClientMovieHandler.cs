using BookingTicket.Application.Abstractions.Persistence;
using BookingTicket.Application.Features.Shared.Common;
using BookingTicket.Application.Features.Shared.Contracts;
using BookingTicket.Domain.Enums;

namespace BookingTicket.Application.Features.Client.Movies;

public sealed class ClientMovieHandler(IMovieRepository movieRepository, IGenreRepository genreRepository)
{
    public Task<PageResult<MovieDto>> ListAsync(
        string? search,
        string? status,
        int? genreId,
        int page,
        int pageSize,
        CancellationToken ct = default) =>
        movieRepository.ListAsync(search, status, genreId, page, pageSize, ct);

    public Task<IReadOnlyList<MovieDto>> ListNowShowingAsync(CancellationToken ct = default) =>
        movieRepository.ListByStatusAsync(MovieStatus.NowShowing, ct);

    public Task<IReadOnlyList<MovieDto>> ListComingSoonAsync(CancellationToken ct = default) =>
        movieRepository.ListByStatusAsync(MovieStatus.ComingSoon, ct);

    public Task<IReadOnlyList<GenreDto>> ListGenresAsync(CancellationToken ct = default) =>
        genreRepository.ListAsync(ct);

    public Task<MovieDto?> GetByIdAsync(int id, CancellationToken ct = default) =>
        movieRepository.GetByIdAsync(id, ct);
}
