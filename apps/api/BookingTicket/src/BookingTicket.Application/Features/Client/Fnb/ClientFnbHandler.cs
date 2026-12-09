using BookingTicket.Application.Abstractions.Persistence;
using BookingTicket.Application.Features.Shared.Contracts;

namespace BookingTicket.Application.Features.Client.Fnb;

public sealed class ClientFnbHandler(IFnbRepository repository)
{
    public Task<IReadOnlyList<string>> ListCategoriesAsync(CancellationToken ct = default) =>
        repository.ListCategoriesAsync(activeOnly: true, ct);

    public Task<IReadOnlyList<FoodItemDto>> ListFoodsAsync(
        string? category,
        string? search,
        CancellationToken ct = default) =>
        repository.ListFoodsAsync(category, search, activeOnly: true, ct);

    public Task<FoodItemDto?> GetFoodByIdAsync(int id, CancellationToken ct = default) =>
        repository.GetFoodByIdAsync(id, activeOnly: true, ct);

    public Task<IReadOnlyList<ComboDto>> ListCombosAsync(string? search, CancellationToken ct = default) =>
        repository.ListCombosAsync(search, activeOnly: true, ct);

    public Task<ComboDto?> GetComboByIdAsync(int id, CancellationToken ct = default) =>
        repository.GetComboByIdAsync(id, activeOnly: true, ct);

    public async Task<FnbMenuDto> GetMenuAsync(CancellationToken ct = default)
    {
        var categories = await repository.ListCategoriesAsync(activeOnly: true, ct);
        var foods = await repository.ListFoodsAsync(category: null, search: null, activeOnly: true, ct);
        var combos = await repository.ListCombosAsync(search: null, activeOnly: true, ct);
        return new FnbMenuDto(categories, foods, combos);
    }
}
