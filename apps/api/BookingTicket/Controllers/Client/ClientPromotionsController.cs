using System.Security.Claims;
using BookingTicket.Application.Features.Client.Promotions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BookingTicket.Controllers.Client;

[ApiController]
[Route("api")]
public sealed class ClientPromotionsController(ClientPromotionHandler handler)
    : ControllerBase
{
    [HttpGet("promotions/available")]
    [AllowAnonymous]
    public async Task<IActionResult> Available(CancellationToken ct)
    {
        var promotions = await handler.AvailableAsync(ct);
        return Ok(new { promotions });
    }

    [HttpPost("promotions/preview")]
    [AllowAnonymous]
    public async Task<IActionResult> Preview(
        PromotionPreviewRequest request, CancellationToken ct)
    {
        var result = await handler.PreviewAsync(request, ct);
        return Ok(result);
    }

    [Authorize]
    [HttpPost("client/bookings/{bookingId:int}/promotion")]
    public async Task<IActionResult> Apply(
        int bookingId, ApplyPromotionRequest request, CancellationToken ct)
    {
        var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        await handler.ApplyAsync(userId, bookingId, request, ct);
        return NoContent();
    }
}
