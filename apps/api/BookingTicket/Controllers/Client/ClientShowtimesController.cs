using BookingTicket.Application.Features.Client.Showtimes;
using Microsoft.AspNetCore.Mvc;

namespace BookingTicket.Controllers.Client;

[ApiController]
[Route("api/client/showtimes")]
public sealed class ClientShowtimesController(ClientShowtimeHandler handler) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List(
        [FromQuery] int? movieId,
        [FromQuery] int? cinemaId,
        [FromQuery] DateOnly? date,
        CancellationToken ct) =>
        Ok(await handler.ListAsync(movieId, cinemaId, date, ct));

    [HttpGet("{id:int}/seats")]
    public async Task<IActionResult> Seats(int id, CancellationToken ct)
    {
        var result = await handler.GetSeatsAsync(id, ct);
        return result is null ? NotFound() : Ok(result);
    }
}
