using BookingTicket.Application.Abstractions;

namespace BookingTicket.Application.Fnb;

public sealed class FnbHandler(IFnbRepository repository)
{
    public Task<IReadOnlyList<string>> ListCategoriesAsync(bool activeOnly, CancellationToken ct = default) =>
        repository.ListCategoriesAsync(activeOnly, ct);

    public Task<IReadOnlyList<FoodItemDto>> ListFoodsAsync(
        string? category,
        string? search,
        bool activeOnly,
        CancellationToken ct = default) =>
        repository.ListFoodsAsync(category, search, activeOnly, ct);

    public Task<FoodItemDto?> GetFoodByIdAsync(int id, bool activeOnly, CancellationToken ct = default) =>
        repository.GetFoodByIdAsync(id, activeOnly, ct);

    public Task<FoodItemDto> CreateFoodAsync(FoodItemRequest request, CancellationToken ct = default) =>
        repository.CreateFoodAsync(request, ct);

    public Task<FoodItemDto?> UpdateFoodAsync(int id, FoodItemRequest request, CancellationToken ct = default) =>
        repository.UpdateFoodAsync(id, request, ct);

    public Task<bool?> ToggleFoodAsync(int id, CancellationToken ct = default) =>
        repository.ToggleFoodAsync(id, ct);

    public Task<bool> DeleteFoodAsync(int id, CancellationToken ct = default) =>
        repository.DeleteFoodAsync(id, ct);

    public Task<IReadOnlyList<ComboDto>> ListCombosAsync(
        string? search,
        bool activeOnly,
        CancellationToken ct = default) =>
        repository.ListCombosAsync(search, activeOnly, ct);

    public Task<ComboDto?> GetComboByIdAsync(int id, bool activeOnly, CancellationToken ct = default) =>
        repository.GetComboByIdAsync(id, activeOnly, ct);

    public Task<ComboDto> CreateComboAsync(ComboRequest request, CancellationToken ct = default) =>
        repository.CreateComboAsync(request, ct);

    public Task<ComboDto?> UpdateComboAsync(int id, ComboRequest request, CancellationToken ct = default) =>
        repository.UpdateComboAsync(id, request, ct);

    public Task<bool?> ToggleComboAsync(int id, CancellationToken ct = default) =>
        repository.ToggleComboAsync(id, ct);

    public Task<bool> DeleteComboAsync(int id, CancellationToken ct = default) =>
        repository.DeleteComboAsync(id, ct);

    public async Task<FnbMenuDto> GetClientMenuAsync(CancellationToken ct = default)
    {
        var categories = await repository.ListCategoriesAsync(activeOnly: true, ct);
        var foods = await repository.ListFoodsAsync(category: null, search: null, activeOnly: true, ct);
        var combos = await repository.ListCombosAsync(search: null, activeOnly: true, ct);
        return new FnbMenuDto(categories, foods, combos);
    }
}
