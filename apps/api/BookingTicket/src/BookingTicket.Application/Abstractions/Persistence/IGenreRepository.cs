using BookingTicket.Application.Features.Admin.Genres;
using BookingTicket.Application.Features.Shared.Contracts;

namespace BookingTicket.Application.Abstractions.Persistence;

public interface IGenreRepository
{
    Task<IReadOnlyList<GenreDto>> ListAsync(CancellationToken ct = default);
    Task<GenreDto?> GetByIdAsync(int id, CancellationToken ct = default);
    Task<GenreDto> CreateAsync(GenreRequest request, CancellationToken ct = default);
    Task<GenreDto?> UpdateAsync(int id, GenreRequest request, CancellationToken ct = default);
    Task<bool> DeleteAsync(int id, CancellationToken ct = default);
}
