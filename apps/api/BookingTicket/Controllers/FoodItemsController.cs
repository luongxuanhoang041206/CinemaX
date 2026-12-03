using BookingTicket.Application.Fnb;
using Microsoft.AspNetCore.Mvc;

namespace BookingTicket.Controllers;

[ApiController]
[Route("api/admin/fnb")]
public sealed class AdminFoodItemsController(FnbHandler handler) : ControllerBase
{
    [HttpGet("categories")]
    public async Task<IActionResult> Categories(CancellationToken ct) =>
        Ok(await handler.ListCategoriesAsync(activeOnly: false, ct));

    [HttpGet("foods")]
    public async Task<IActionResult> List(
        [FromQuery] string? category,
        [FromQuery] string? search,
        CancellationToken ct) =>
        Ok(await handler.ListFoodsAsync(category, search, activeOnly: false, ct));

    [HttpGet("foods/{id:int}")]
    public async Task<IActionResult> Get(int id, CancellationToken ct)
    {
        var food = await handler.GetFoodByIdAsync(id, activeOnly: false, ct);
        return food is null ? NotFound() : Ok(food);
    }

    [HttpPost("foods")]
    public async Task<IActionResult> Create(FoodItemRequest request, CancellationToken ct)
    {
        var created = await handler.CreateFoodAsync(request, ct);
        return CreatedAtAction(nameof(Get), new { id = created.FoodItemId }, created);
    }

    [HttpPut("foods/{id:int}")]
    public async Task<IActionResult> Update(int id, FoodItemRequest request, CancellationToken ct)
    {
        var updated = await handler.UpdateFoodAsync(id, request, ct);
        return updated is null ? NotFound() : Ok(updated);
    }

    [HttpPatch("foods/{id:int}/toggle")]
    public async Task<IActionResult> Toggle(int id, CancellationToken ct)
    {
        var isActive = await handler.ToggleFoodAsync(id, ct);
        return isActive is null ? NotFound() : Ok(new { isActive });
    }

    [HttpDelete("foods/{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken ct) =>
        await handler.DeleteFoodAsync(id, ct) ? NoContent() : NotFound();
}

[ApiController]
[Route("api/admin/fnb/combos")]
public sealed class AdminCombosController(FnbHandler handler) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> List([FromQuery] string? search, CancellationToken ct) =>
        Ok(await handler.ListCombosAsync(search, activeOnly: false, ct));

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Get(int id, CancellationToken ct)
    {
        var combo = await handler.GetComboByIdAsync(id, activeOnly: false, ct);
        return combo is null ? NotFound() : Ok(combo);
    }

    [HttpPost]
    public async Task<IActionResult> Create(ComboRequest request, CancellationToken ct)
    {
        var created = await handler.CreateComboAsync(request, ct);
        return CreatedAtAction(nameof(Get), new { id = created.ComboId }, created);
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, ComboRequest request, CancellationToken ct)
    {
        var updated = await handler.UpdateComboAsync(id, request, ct);
        return updated is null ? NotFound() : Ok(updated);
    }

    [HttpPatch("{id:int}/toggle")]
    public async Task<IActionResult> Toggle(int id, CancellationToken ct)
    {
        var isActive = await handler.ToggleComboAsync(id, ct);
        return isActive is null ? NotFound() : Ok(new { isActive });
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken ct) =>
        await handler.DeleteComboAsync(id, ct) ? NoContent() : NotFound();
}

[ApiController]
[Route("api/fnb")]
public sealed class FoodReadController(FnbHandler handler) : ControllerBase
{
    [HttpGet("categories")]
    [HttpGet("~/api/foods/categories")]
    public async Task<IActionResult> Categories(CancellationToken ct) =>
        Ok(await handler.ListCategoriesAsync(activeOnly: true, ct));

    [HttpGet("foods")]
    [HttpGet("~/api/foods")]
    public async Task<IActionResult> Foods(
        [FromQuery] string? category,
        [FromQuery] string? search,
        CancellationToken ct) =>
        Ok(await handler.ListFoodsAsync(category, search, activeOnly: true, ct));

    [HttpGet("foods/{id:int}")]
    [HttpGet("~/api/foods/{id:int}")]
    public async Task<IActionResult> Food(int id, CancellationToken ct)
    {
        var food = await handler.GetFoodByIdAsync(id, activeOnly: true, ct);
        return food is null ? NotFound() : Ok(food);
    }

    [HttpGet("combos")]
    [HttpGet("~/api/combos")]
    public async Task<IActionResult> Combos([FromQuery] string? search, CancellationToken ct) =>
        Ok(await handler.ListCombosAsync(search, activeOnly: true, ct));

    [HttpGet("combos/{id:int}")]
    [HttpGet("~/api/combos/{id:int}")]
    public async Task<IActionResult> Combo(int id, CancellationToken ct)
    {
        var combo = await handler.GetComboByIdAsync(id, activeOnly: true, ct);
        return combo is null ? NotFound() : Ok(combo);
    }

    [HttpGet("menu")]
    public async Task<IActionResult> Menu(CancellationToken ct) =>
        Ok(await handler.GetClientMenuAsync(ct));
}
