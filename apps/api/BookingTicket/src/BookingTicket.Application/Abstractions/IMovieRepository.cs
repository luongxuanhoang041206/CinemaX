using BookingTicket.Application.Common;
using BookingTicket.Application.Movies;

namespace BookingTicket.Application.Abstractions;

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
