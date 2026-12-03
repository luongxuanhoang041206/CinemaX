using BookingTicket.Application.Cinemas;
using BookingTicket.Application.Common;

namespace BookingTicket.Application.Abstractions;

public interface ICinemaRepository
{
    Task<PageResult<CinemaDto>> ListAsync(
        string? city,
        string? search,
        bool? isActive,
        int page,
        int pageSize,
        CancellationToken ct = default);

    Task<IReadOnlyList<CinemaDto>> ListActiveAsync(
        string? city,
        string? search,
        CancellationToken ct = default);

    Task<CinemaDto?> GetByIdAsync(int id, bool activeOnly, CancellationToken ct = default);
    Task<CinemaDto> CreateAsync(CinemaRequest request, CancellationToken ct = default);
    Task<CinemaDto?> UpdateAsync(int id, CinemaRequest request, CancellationToken ct = default);
    Task<bool> DeleteAsync(int id, CancellationToken ct = default);
}
