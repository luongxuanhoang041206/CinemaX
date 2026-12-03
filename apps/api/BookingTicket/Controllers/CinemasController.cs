using BookingTicket.Application.Cinemas;
using Microsoft.AspNetCore.Mvc;

namespace BookingTicket.Controllers;

[ApiController]
[Route("api/cinemas")]
public sealed class CinemasController(CinemaHandler handler) : ControllerBase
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
        var cinema = await handler.GetByIdAsync(id, activeOnly: true, ct);
        return cinema is null ? NotFound() : Ok(cinema);
    }
}

[ApiController]
[Route("api/admin/cinemas")]
public sealed class AdminCinemasController(CinemaHandler handler) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List(
        [FromQuery] string? city,
        [FromQuery] string? search,
        [FromQuery] bool? isActive,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default) =>
        Ok(await handler.ListAsync(city, search, isActive, Math.Max(1, page), Math.Clamp(pageSize, 1, 100), ct));

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Get(int id, CancellationToken ct)
    {
        var cinema = await handler.GetByIdAsync(id, activeOnly: false, ct);
        return cinema is null ? NotFound() : Ok(cinema);
    }

    [HttpPost]
    public async Task<IActionResult> Create(CinemaRequest request, CancellationToken ct)
    {
        var created = await handler.CreateAsync(request, ct);
        return CreatedAtAction(nameof(Get), new { id = created.CinemaId }, created);
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, CinemaRequest request, CancellationToken ct)
    {
        var updated = await handler.UpdateAsync(id, request, ct);
        return updated is null ? NotFound() : Ok(updated);
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken ct) =>
        await handler.DeleteAsync(id, ct) ? NoContent() : NotFound();
}
