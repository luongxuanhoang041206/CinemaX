using BookingTicket.Application.Features.Client.Bookings;
using BookingTicket.Application.Features.Client.Tickets;
using BookingTicket.Application.Abstractions.Identity;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BookingTicket.Controllers.Client;

[ApiController]
[Authorize]
[Route("api/client")]
public sealed class ClientBookingsController(ClientBookingHandler handler, ClientTicketHandler tickets, ICurrentUserService currentUser)
    : ControllerBase
{
    [HttpGet("/api/client/tickets/my")]
    public async Task<IActionResult> MyTickets(CancellationToken ct) =>
        currentUser.UserId is int id ? Ok(await tickets.MineAsync(id, ct)) : Unauthorized();

    [HttpGet("bookings/{id:int}/tickets")]
    public async Task<IActionResult> BookingTickets(int id, CancellationToken ct) =>
        currentUser.UserId is int userId ? Ok(await tickets.BookingAsync(userId, id, ct)) : Unauthorized();

    [HttpPost("showtimes/{showtimeId:int}/hold-seats")]
    public async Task<IActionResult> HoldSeats(
        int showtimeId,
        HoldSeatsRequest request,
        CancellationToken ct) =>
        Ok(await handler.HoldSeatsAsync(showtimeId, request, ct));

    [HttpPost("bookings")]
    public async Task<IActionResult> Create(
        CreateBookingRequest request,
        CancellationToken ct)
    {
        var booking = await handler.CreateAsync(request, ct);
        return CreatedAtAction(
            nameof(Get),
            new { id = booking.BookingId },
            booking);
    }

    [HttpGet("bookings/my")]
    public async Task<IActionResult> Mine(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default) =>
        Ok(await handler.ListMineAsync(page, pageSize, ct));

    [HttpGet("bookings/{id:int}")]
    public async Task<IActionResult> Get(int id, CancellationToken ct)
    {
        var booking = await handler.GetMineAsync(id, ct);
        return booking is null ? NotFound() : Ok(booking);
    }

    [HttpPost("bookings/{id:int}/cancel")]
    public async Task<IActionResult> Cancel(int id, CancellationToken ct) =>
        await handler.CancelMineAsync(id, ct) ? NoContent() : NotFound();
}