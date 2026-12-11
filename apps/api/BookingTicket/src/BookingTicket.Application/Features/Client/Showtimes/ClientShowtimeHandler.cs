using BookingTicket.Application.Abstractions.Persistence;
using BookingTicket.Application.Features.Admin.Showtimes;

namespace BookingTicket.Application.Features.Client.Showtimes;

public sealed class ClientShowtimeHandler(IShowtimeRepository repository)
{
    public Task<IReadOnlyList<ShowtimeDto>> ListAsync(
        int? movieId, int? cinemaId, DateOnly? date, CancellationToken ct = default) =>
        repository.ClientListAsync(movieId, cinemaId, date, ct);

    public Task<IReadOnlyList<ShowtimeSeatDto>?> GetSeatsAsync(
        int showtimeId, CancellationToken ct = default) =>
        repository.GetSeatsAsync(showtimeId, ct);
}
