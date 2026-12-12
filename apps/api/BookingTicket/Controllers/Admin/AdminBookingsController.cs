using BookingTicket.Application.Features.Admin.Bookings;
using BookingTicket.Application.Features.Client.Bookings;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BookingTicket.Controllers.Admin;

[ApiController]
[Authorize(Roles = "Admin,Staff")]
[Route("api/admin/bookings")]
public sealed class AdminBookingsController(AdminBookingHandler handler)
    : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List(
        [FromQuery] DateOnly? fromDate,
        [FromQuery] DateOnly? toDate,
        [FromQuery] string? status,
        [FromQuery] int? cinemaId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
    {
        var filter = new AdminBookingFilter(
            fromDate, toDate, status, cinemaId,
            Math.Max(1, page), Math.Clamp(pageSize, 1, 100));

        return Ok(await handler.ListAsync(filter, ct));
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Get(int id, CancellationToken ct)
    {
        var booking = await handler.GetAsync(id, ct);
        return booking is null ? NotFound() : Ok(booking);
    }
}