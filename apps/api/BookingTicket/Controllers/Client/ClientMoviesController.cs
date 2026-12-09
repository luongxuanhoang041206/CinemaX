using BookingTicket.Application.Features.Client.Movies;
using Microsoft.AspNetCore.Mvc;

namespace BookingTicket.Controllers.Client;

[ApiController]
[Route("api/client/movies")]
[Route("api/movies")]
public sealed class ClientMoviesController(ClientMovieHandler handler) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List(
        [FromQuery] string? search,
        [FromQuery] string? status,
        [FromQuery] int? genreId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default) =>
        Ok(await handler.ListAsync(search, status, genreId, Math.Max(page, 1), Math.Clamp(pageSize, 1, 100), ct));

    [HttpGet("now-showing")]
    public async Task<IActionResult> NowShowing(CancellationToken ct) =>
        Ok(await handler.ListNowShowingAsync(ct));

    [HttpGet("coming-soon")]
    public async Task<IActionResult> ComingSoon(CancellationToken ct) =>
        Ok(await handler.ListComingSoonAsync(ct));

    [HttpGet("genres")]
    public async Task<IActionResult> Genres(CancellationToken ct) =>
        Ok(await handler.ListGenresAsync(ct));

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Get(int id, CancellationToken ct)
    {
        var movie = await handler.GetByIdAsync(id, ct);
        return movie is null ? NotFound() : Ok(movie);
    }
}
