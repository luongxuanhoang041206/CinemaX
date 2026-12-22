using BookingTicket.Application.Features.Admin.Fnb;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BookingTicket.Controllers.Admin;

[ApiController]
[Authorize(Roles = "Admin")]
[Route("api/admin/fnb")]
public sealed class AdminFnbController(AdminFnbHandler handler) : ControllerBase
{
    [HttpGet("categories")]
    public async Task<IActionResult> Categories(CancellationToken ct) =>
        Ok(await handler.ListCategoriesAsync(ct));

    [HttpGet("foods")]
    public async Task<IActionResult> ListFoods(
        [FromQuery] string? category,
        [FromQuery] string? search,
        CancellationToken ct) =>
        Ok(await handler.ListFoodsAsync(category, search, ct));

    [HttpGet("foods/{id:int}")]
    public async Task<IActionResult> GetFood(int id, CancellationToken ct)
    {
        var food = await handler.GetFoodByIdAsync(id, ct);
        return food is null ? NotFound() : Ok(food);
    }

    [HttpPost("foods")]
    public async Task<IActionResult> CreateFood(FoodItemRequest request, CancellationToken ct)
    {
        var created = await handler.CreateFoodAsync(request, ct);
        return CreatedAtAction(nameof(GetFood), new { id = created.FoodItemId }, created);
    }

    [HttpPut("foods/{id:int}")]
    public async Task<IActionResult> UpdateFood(int id, FoodItemRequest request, CancellationToken ct)
    {
        var updated = await handler.UpdateFoodAsync(id, request, ct);
        return updated is null ? NotFound() : Ok(updated);
    }

    [HttpPatch("foods/{id:int}/toggle")]
    public async Task<IActionResult> ToggleFood(int id, CancellationToken ct)
    {
        var isActive = await handler.ToggleFoodAsync(id, ct);
        return isActive is null ? NotFound() : Ok(new { isActive });
    }

    [HttpDelete("foods/{id:int}")]
    public async Task<IActionResult> DeleteFood(int id, CancellationToken ct) =>
        await handler.DeleteFoodAsync(id, ct) ? NoContent() : NotFound();

    [HttpGet("combos")]
    public async Task<IActionResult> ListCombos([FromQuery] string? search, CancellationToken ct) =>
        Ok(await handler.ListCombosAsync(search, ct));

    [HttpGet("combos/{id:int}")]
    public async Task<IActionResult> GetCombo(int id, CancellationToken ct)
    {
        var combo = await handler.GetComboByIdAsync(id, ct);
        return combo is null ? NotFound() : Ok(combo);
    }

    [HttpPost("combos")]
    public async Task<IActionResult> CreateCombo(ComboRequest request, CancellationToken ct)
    {
        var created = await handler.CreateComboAsync(request, ct);
        return CreatedAtAction(nameof(GetCombo), new { id = created.ComboId }, created);
    }

    [HttpPut("combos/{id:int}")]
    public async Task<IActionResult> UpdateCombo(int id, ComboRequest request, CancellationToken ct)
    {
        var updated = await handler.UpdateComboAsync(id, request, ct);
        return updated is null ? NotFound() : Ok(updated);
    }

    [HttpPatch("combos/{id:int}/toggle")]
    public async Task<IActionResult> ToggleCombo(int id, CancellationToken ct)
    {
        var isActive = await handler.ToggleComboAsync(id, ct);
        return isActive is null ? NotFound() : Ok(new { isActive });
    }

    [HttpDelete("combos/{id:int}")]
    public async Task<IActionResult> DeleteCombo(int id, CancellationToken ct) =>
        await handler.DeleteComboAsync(id, ct) ? NoContent() : NotFound();
}
