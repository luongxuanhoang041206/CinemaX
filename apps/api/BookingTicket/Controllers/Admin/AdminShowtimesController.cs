using BookingTicket.Application.Features.Admin.Showtimes;
using Microsoft.AspNetCore.Mvc;

namespace BookingTicket.Controllers.Admin;

[ApiController]
[Route("api/admin/showtimes")]
public sealed class AdminShowtimesController(AdminShowtimeHandler handler) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List(
        [FromQuery] int? movieId,
        [FromQuery] int? cinemaId,
        [FromQuery] int? roomId,
        [FromQuery] DateOnly? date,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default) =>
        Ok(await handler.ListAsync(movieId, cinemaId, roomId, date,
            Math.Max(1, page), Math.Clamp(pageSize, 1, 100), ct));

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Get(int id, CancellationToken ct)
    {
        var result = await handler.GetByIdAsync(id, ct);
        return result is null ? NotFound() : Ok(result);
    }

    [HttpPost]
    public async Task<IActionResult> Create(ShowtimeRequest request, CancellationToken ct)
    {
        var result = await handler.CreateAsync(request, ct);
        return CreatedAtAction(nameof(Get), new { id = result.ShowtimeId }, result);
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, ShowtimeRequest request, CancellationToken ct)
    {
        var result = await handler.UpdateAsync(id, request, ct);
        return result is null ? NotFound() : Ok(result);
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken ct) =>
        await handler.DeleteAsync(id, ct) ? NoContent() : NotFound();
}
