using BookingTicket.Application.Features.Admin.Cinemas;
using BookingTicket.Application.Features.Shared.Common;
using BookingTicket.Application.Features.Shared.Contracts;

namespace BookingTicket.Application.Abstractions.Persistence;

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
