using BookingTicket.Application.Features.Admin.Showtimes;
using BookingTicket.Application.Features.Shared.Common;

namespace BookingTicket.Application.Abstractions.Persistence;

public interface IShowtimeRepository
{
    Task<PageResult<ShowtimeDto>> AdminListAsync(
        int? movieId, int? cinemaId, int? roomId, DateOnly? date, string? status,
        int page, int pageSize, CancellationToken ct = default);

    Task<ShowtimeDto?> GetByIdAsync(int id, CancellationToken ct = default);
    Task<ShowtimeDto> CreateAsync(ShowtimeRequest request, CancellationToken ct = default);
    Task<ShowtimeDto?> UpdateAsync(int id, ShowtimeRequest request, CancellationToken ct = default);
    Task<bool> DeleteAsync(int id, CancellationToken ct = default);
    Task<ShowtimeDto?> SetStatusAsync(int id, string status, CancellationToken ct = default);

    Task<IReadOnlyList<ShowtimeDto>> ClientListAsync(
        int? movieId, int? cinemaId, DateOnly? date, CancellationToken ct = default);

    Task<IReadOnlyList<ShowtimeSeatDto>?> GetSeatsAsync(
        int showtimeId, CancellationToken ct = default);
}
