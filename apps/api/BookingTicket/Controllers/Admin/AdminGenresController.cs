using BookingTicket.Application.Features.Admin.Genres;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BookingTicket.Controllers.Admin;

[ApiController]
[Authorize(Roles = "Admin")]
[Route("api/admin/genres")]
public sealed class AdminGenresController(AdminGenreHandler handler) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List(CancellationToken ct) =>
        Ok(await handler.ListAsync(ct));

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Get(int id, CancellationToken ct)
    {
        var genre = await handler.GetByIdAsync(id, ct);
        return genre is null ? NotFound() : Ok(genre);
    }

    [HttpPost]
    public async Task<IActionResult> Create(GenreRequest request, CancellationToken ct)
    {
        var created = await handler.CreateAsync(request, ct);
        return CreatedAtAction(nameof(Get), new { id = created.GenreId }, created);
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, GenreRequest request, CancellationToken ct)
    {
        var updated = await handler.UpdateAsync(id, request, ct);
        return updated is null ? NotFound() : Ok(updated);
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken ct) =>
        await handler.DeleteAsync(id, ct) ? NoContent() : NotFound();
}
