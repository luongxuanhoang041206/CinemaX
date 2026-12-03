using BookingTicket.Application.Genres;

namespace BookingTicket.Application.Abstractions;

public interface IGenreRepository
{
    Task<IReadOnlyList<GenreDto>> ListAsync(CancellationToken ct = default);
    Task<GenreDto?> GetByIdAsync(int id, CancellationToken ct = default);
    Task<GenreDto> CreateAsync(GenreRequest request, CancellationToken ct = default);
    Task<GenreDto?> UpdateAsync(int id, GenreRequest request, CancellationToken ct = default);
    Task<bool> DeleteAsync(int id, CancellationToken ct = default);
}
