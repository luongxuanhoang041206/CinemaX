using BookingTicket.Application.Features.Admin.Rooms;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BookingTicket.Controllers.Admin;

[ApiController]
[Authorize(Roles = "Admin")]
[Route("api/admin/rooms")]
public sealed class AdminRoomsController(AdminRoomHandler handler) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List([FromQuery] int? cinemaId, CancellationToken ct) =>
        Ok(await handler.ListAsync(cinemaId, ct));

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Get(int id, CancellationToken ct)
    {
        var room = await handler.GetByIdAsync(id, ct);
        return room is null ? NotFound() : Ok(room);
    }

    [HttpPost]
    public async Task<IActionResult> Create(RoomRequest request, CancellationToken ct)
    {
        var created = await handler.CreateAsync(request, ct);
        return CreatedAtAction(nameof(Get), new { id = created.RoomId }, created);
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, RoomRequest request, CancellationToken ct)
    {
        var updated = await handler.UpdateAsync(id, request, ct);
        return updated is null ? NotFound() : Ok(updated);
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken ct) =>
        await handler.DeleteAsync(id, ct) ? NoContent() : NotFound();
}
