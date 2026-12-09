using BookingTicket.Application.Features.Client.Cinemas;
using Microsoft.AspNetCore.Mvc;

namespace BookingTicket.Controllers.Client;

[ApiController]
[Route("api/client/cinemas")]
[Route("api/cinemas")]
public sealed class ClientCinemasController(ClientCinemaHandler handler) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List(
        [FromQuery] string? city,
        [FromQuery] string? search,
        CancellationToken ct = default) =>
        Ok(await handler.ListActiveAsync(city, search, ct));

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Get(int id, CancellationToken ct)
    {
        var cinema = await handler.GetActiveByIdAsync(id, ct);
        return cinema is null ? NotFound() : Ok(cinema);
    }
}
