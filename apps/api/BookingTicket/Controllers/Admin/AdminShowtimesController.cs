using BookingTicket.Application.Features.Admin.Showtimes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BookingTicket.Controllers.Admin;

[ApiController]
[Authorize(Roles = "Admin")]
[Route("api/admin/showtimes")]
public sealed class AdminShowtimesController(AdminShowtimeHandler handler) : ControllerBase
{
    [HttpPatch("{id:int}/cancel")]
    public Task<IActionResult> Cancel(int id, CancellationToken ct) => SetStatus(id, "Cancelled", ct);

    [HttpPatch("{id:int}/complete")]
    public Task<IActionResult> Complete(int id, CancellationToken ct) => SetStatus(id, "Finished", ct);

    private async Task<IActionResult> SetStatus(int id, string status, CancellationToken ct)
    {
        var result = await handler.SetStatusAsync(id, status, ct);
        return result is null ? NotFound() : Ok(result);
    }

    [HttpGet]
    public async Task<IActionResult> List(
        [FromQuery] int? movieId,
        [FromQuery] int? cinemaId,
        [FromQuery] int? roomId,
        [FromQuery] DateOnly? date,
        [FromQuery] string? status,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default) =>
        Ok(await handler.ListAsync(movieId, cinemaId, roomId, date, status,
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
