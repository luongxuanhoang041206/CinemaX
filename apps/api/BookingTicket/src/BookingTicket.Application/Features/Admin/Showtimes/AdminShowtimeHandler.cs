using BookingTicket.Application.Abstractions.Persistence;
using BookingTicket.Application.Features.Shared.Common;

namespace BookingTicket.Application.Features.Admin.Showtimes;

public sealed class AdminShowtimeHandler(IShowtimeRepository repository)
{
    public Task<PageResult<ShowtimeDto>> ListAsync(
        int? movieId, int? cinemaId, int? roomId, DateOnly? date, string? status,
        int page, int pageSize, CancellationToken ct = default) =>
        repository.AdminListAsync(movieId, cinemaId, roomId, date, status, page, pageSize, ct);

    public Task<ShowtimeDto?> GetByIdAsync(int id, CancellationToken ct = default) =>
        repository.GetByIdAsync(id, ct);

    public Task<ShowtimeDto> CreateAsync(ShowtimeRequest request, CancellationToken ct = default) =>
        repository.CreateAsync(request, ct);

    public Task<ShowtimeDto?> UpdateAsync(int id, ShowtimeRequest request, CancellationToken ct = default) =>
        repository.UpdateAsync(id, request, ct);

    public Task<bool> DeleteAsync(int id, CancellationToken ct = default) =>
        repository.DeleteAsync(id, ct);
    public Task<ShowtimeDto?> SetStatusAsync(int id, string status, CancellationToken ct = default) =>
        repository.SetStatusAsync(id, status, ct);
}
