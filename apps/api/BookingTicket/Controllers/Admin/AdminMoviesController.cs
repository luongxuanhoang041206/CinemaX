using BookingTicket.Application.Features.Admin.Movies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BookingTicket.Controllers.Admin;

[ApiController]
[Authorize(Roles = "Admin")]
[Route("api/admin/movies")]
public sealed class AdminMoviesController(AdminMovieHandler handler) : ControllerBase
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

    [HttpGet("search")]
    [HttpGet("~/api/admin/search")]
    public async Task<IActionResult> Search(
        [FromQuery] string? q,
        [FromQuery] string? status,
        [FromQuery] int? genreId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(q))
        {
            return BadRequest(new { message = "q là bắt buộc." });
        }

        return Ok(await handler.ListAsync(q, status, genreId, Math.Max(page, 1), Math.Clamp(pageSize, 1, 100), ct));
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Get(int id, CancellationToken ct)
    {
        var movie = await handler.GetByIdAsync(id, ct);
        return movie is null ? NotFound() : Ok(movie);
    }

    [HttpPost]
    public async Task<IActionResult> Create(MovieRequest request, CancellationToken ct)
    {
        var created = await handler.CreateAsync(request, ct);
        return CreatedAtAction(nameof(Get), new { id = created.MovieId }, created);
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, MovieRequest request, CancellationToken ct)
    {
        var updated = await handler.UpdateAsync(id, request, ct);
        return updated is null ? NotFound() : Ok(updated);
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken ct) =>
        await handler.DeleteAsync(id, ct) ? NoContent() : NotFound();
}
