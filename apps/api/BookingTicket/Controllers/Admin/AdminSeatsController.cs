using BookingTicket.Application.Features.Admin.Seats;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BookingTicket.Controllers.Admin;

[ApiController]
[Authorize(Roles = "Admin")]
[Route("api/admin")]
public sealed class AdminSeatsController(AdminSeatHandler handler)
    : ControllerBase
{
    [HttpGet("rooms/{roomId:int}/seats")]
    public async Task<IActionResult> List(
        int roomId,
        CancellationToken ct) =>
        Ok(await handler.ListByRoomAsync(roomId, ct));

    [HttpPost("rooms/{roomId:int}/seats/batch-generate")]
    public async Task<IActionResult> Generate(
        int roomId,
        GenerateSeatsRequest request,
        CancellationToken ct)
    {
        var seats = await handler.GenerateAsync(roomId, request, ct);
        return Ok(seats);
    }

    [HttpPatch("seats/{seatId:int}/type")]
    public async Task<IActionResult> UpdateType(
        int seatId,
        UpdateSeatTypeRequest request,
        CancellationToken ct)
    {
        var seat = await handler.UpdateTypeAsync(seatId, request, ct);
        return seat is null ? NotFound() : Ok(seat);
    }

    [HttpPatch("seats/{seatId:int}/toggle")]
    public async Task<IActionResult> Toggle(
        int seatId,
        UpdateSeatActiveRequest request,
        CancellationToken ct)
    {
        var seat = await handler.UpdateActiveAsync(seatId, request, ct);
        return seat is null ? NotFound() : Ok(seat);
    }
}