using BookingTicket.Application.Features.Client.Fnb;
using Microsoft.AspNetCore.Mvc;

namespace BookingTicket.Controllers.Client;

[ApiController]
[Route("api/client/fnb")]
[Route("api/fnb")]
public sealed class ClientFnbController(ClientFnbHandler handler) : ControllerBase
{
    [HttpGet("categories")]
    [HttpGet("~/api/foods/categories")]
    public async Task<IActionResult> Categories(CancellationToken ct) =>
        Ok(await handler.ListCategoriesAsync(ct));

    [HttpGet("foods")]
    [HttpGet("~/api/foods")]
    public async Task<IActionResult> Foods(
        [FromQuery] string? category,
        [FromQuery] string? search,
        CancellationToken ct) =>
        Ok(await handler.ListFoodsAsync(category, search, ct));

    [HttpGet("foods/{id:int}")]
    [HttpGet("~/api/foods/{id:int}")]
    public async Task<IActionResult> Food(int id, CancellationToken ct)
    {
        var food = await handler.GetFoodByIdAsync(id, ct);
        return food is null ? NotFound() : Ok(food);
    }

    [HttpGet("combos")]
    [HttpGet("~/api/combos")]
    public async Task<IActionResult> Combos([FromQuery] string? search, CancellationToken ct) =>
        Ok(await handler.ListCombosAsync(search, ct));

    [HttpGet("combos/{id:int}")]
    [HttpGet("~/api/combos/{id:int}")]
    public async Task<IActionResult> Combo(int id, CancellationToken ct)
    {
        var combo = await handler.GetComboByIdAsync(id, ct);
        return combo is null ? NotFound() : Ok(combo);
    }

    [HttpGet("menu")]
    public async Task<IActionResult> Menu(CancellationToken ct) =>
        Ok(await handler.GetMenuAsync(ct));
}
