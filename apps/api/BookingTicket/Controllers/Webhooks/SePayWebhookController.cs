using BookingTicket.Application.Abstractions.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BookingTicket.Controllers.Webhooks;

[ApiController]
[AllowAnonymous]
[Route("api/webhooks/sepay")]
public sealed class SePayWebhookController(
    IPaymentRepository payments,
    IConfiguration configuration) : ControllerBase
{
    [HttpPost]
    public async Task<IActionResult> Receive(
        [FromBody] SePayWebhookRequest request,
        CancellationToken ct)
    {
        var expected = configuration["SePay:ApiKey"];
        var authorization = Request.Headers.Authorization.ToString();

        if (string.IsNullOrWhiteSpace(expected) ||
            !string.Equals(authorization, $"Apikey {expected}", StringComparison.Ordinal))
        {
            return Unauthorized();
        }

        await payments.ProcessSePayWebhookAsync(request, ct);

        // SePay cần nhận response thành công để xác nhận webhook đã được nhận.
        return Ok(new { success = true });
    }
}