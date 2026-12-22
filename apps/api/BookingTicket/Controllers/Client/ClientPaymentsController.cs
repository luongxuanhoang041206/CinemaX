using System.Security.Claims;
using BookingTicket.Application.Features.Client.Payments;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BookingTicket.Controllers.Client;

[ApiController]
[Authorize]
[Route("api/client")]
public sealed class ClientPaymentsController(ClientPaymentHandler handler)
    : ControllerBase
{
    [HttpPost("bookings/{bookingId:int}/payments")]
    public Task<CreatePaymentResponse> Create(int bookingId, CancellationToken ct)
    {
        var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        return handler.CreateAsync(userId, bookingId, ct);
    }

    [HttpGet("payments/{paymentId:int}")]
    public async Task<IActionResult> Status(int paymentId, CancellationToken ct)
    {
        var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        var result = await handler.StatusAsync(userId, paymentId, ct);
        return result is null ? NotFound() : Ok(result);
    }
}