using System.Text.Json;
using BookingTicket.Application.Features.Admin.Dashboard;
using Microsoft.AspNetCore.Mvc;

namespace BookingTicket.Controllers.Client;

[ApiController]
[Route("api/website-content")]
public sealed class WebsiteContentController(AdminOperationsHandler operations) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get(CancellationToken ct)
    {
        var json = await operations.PublishedContentAsync("main", ct);
        return json is null ? NoContent() : Content(json, "application/json");
    }
}
