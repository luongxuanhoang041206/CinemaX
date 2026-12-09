using BookingTicket.Application.Features.Admin.Movies;
using BookingTicket.Application.Features.Shared.Common;
using BookingTicket.Application.Features.Shared.Contracts;

namespace BookingTicket.Application.Abstractions.Persistence;

public interface IMovieRepository
{
    Task<PageResult<MovieDto>> ListAsync(
        string? search,
        string? status,
        int? genreId,
        int page,
        int pageSize,
        CancellationToken ct = default);

    Task<IReadOnlyList<MovieDto>> ListByStatusAsync(string status, CancellationToken ct = default);
    Task<MovieDto?> GetByIdAsync(int id, CancellationToken ct = default);
    Task<MovieDto> CreateAsync(MovieRequest request, CancellationToken ct = default);
    Task<MovieDto?> UpdateAsync(int id, MovieRequest request, CancellationToken ct = default);
    Task<bool> DeleteAsync(int id, CancellationToken ct = default);
}
