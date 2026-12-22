using BookingTicket.Application.Features.Admin.Promotions;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BookingTicket.Controllers.Admin;

[ApiController]
[Authorize(Roles = "Admin,Staff")]
[Route("api/admin/promotions")]
public sealed class AdminPromotionsController(AdminPromotionHandler handler)
    : ControllerBase
{
    [HttpGet]
    public Task<PromotionPage> List(
        [FromQuery] string? keyword,
        [FromQuery] bool? status,
        [FromQuery] string? discountType,
        [FromQuery] string? promotionScope,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
    {
        var filter = new PromotionFilter(
            keyword, status, discountType, promotionScope,
            Math.Max(1, page), Math.Clamp(pageSize, 1, 100));

        return handler.ListAsync(filter, ct);
    }

    [HttpGet("summary")]
    public Task<PromotionSummary> Summary(CancellationToken ct) =>
        handler.SummaryAsync(ct);

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Get(int id, CancellationToken ct)
    {
        var result = await handler.GetAsync(id, ct);
        if (result is null) return NotFound();
        var p = result.Promotion;
        return Ok(new {
            p.Id, p.Code, p.Description, p.DiscountType, p.DiscountValue,
            p.PromotionScope, p.MinOrderAmount, p.MaxDiscountAmount, p.UsageLimit,
            p.UsedCount, p.UsageLimitPerUser, p.StartDate, p.EndDate, p.Status,
            result.TotalUsed, result.Held, result.RemainingUses,
            result.TotalDiscountAmount, result.History
        });
    }

    [HttpPost]
    public async Task<IActionResult> Create(
        PromotionUpsertRequest request, CancellationToken ct)
    {
        var id = await handler.CreateAsync(request, ct);
        return CreatedAtAction(nameof(Get), new { id }, new { id });
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(
        int id, PromotionUpsertRequest request, CancellationToken ct)
    {
        return await handler.UpdateAsync(id, request, ct)
            ? NoContent()
            : NotFound();
    }

    [HttpPatch("{id:int}/toggle")]
    public async Task<IActionResult> Toggle(int id, CancellationToken ct)
    {
        if (!await handler.ToggleAsync(id, ct)) return NotFound();
        var result = await handler.GetAsync(id, ct);
        return result is null ? NotFound() : Ok(new { status = result.Promotion.Status });
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        return await handler.DeleteAsync(id, ct)
            ? NoContent()
            : NotFound();
    }
}
