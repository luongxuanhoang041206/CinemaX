using BookingTicket.Application.Abstractions.Persistence;
using BookingTicket.Application.Features.Shared.Contracts;

namespace BookingTicket.Application.Features.Admin.Fnb;

public sealed class AdminFnbHandler(IFnbRepository repository)
{
    public Task<IReadOnlyList<string>> ListCategoriesAsync(CancellationToken ct = default) =>
        repository.ListCategoriesAsync(activeOnly: false, ct);

    public Task<IReadOnlyList<FoodItemDto>> ListFoodsAsync(
        string? category,
        string? search,
        CancellationToken ct = default) =>
        repository.ListFoodsAsync(category, search, activeOnly: false, ct);

    public Task<FoodItemDto?> GetFoodByIdAsync(int id, CancellationToken ct = default) =>
        repository.GetFoodByIdAsync(id, activeOnly: false, ct);

    public Task<FoodItemDto> CreateFoodAsync(FoodItemRequest request, CancellationToken ct = default) =>
        repository.CreateFoodAsync(request, ct);

    public Task<FoodItemDto?> UpdateFoodAsync(int id, FoodItemRequest request, CancellationToken ct = default) =>
        repository.UpdateFoodAsync(id, request, ct);

    public Task<bool?> ToggleFoodAsync(int id, CancellationToken ct = default) =>
        repository.ToggleFoodAsync(id, ct);

    public Task<bool> DeleteFoodAsync(int id, CancellationToken ct = default) =>
        repository.DeleteFoodAsync(id, ct);

    public Task<IReadOnlyList<ComboDto>> ListCombosAsync(string? search, CancellationToken ct = default) =>
        repository.ListCombosAsync(search, activeOnly: false, ct);

    public Task<ComboDto?> GetComboByIdAsync(int id, CancellationToken ct = default) =>
        repository.GetComboByIdAsync(id, activeOnly: false, ct);

    public Task<ComboDto> CreateComboAsync(ComboRequest request, CancellationToken ct = default) =>
        repository.CreateComboAsync(request, ct);

    public Task<ComboDto?> UpdateComboAsync(int id, ComboRequest request, CancellationToken ct = default) =>
        repository.UpdateComboAsync(id, request, ct);

    public Task<bool?> ToggleComboAsync(int id, CancellationToken ct = default) =>
        repository.ToggleComboAsync(id, ct);

    public Task<bool> DeleteComboAsync(int id, CancellationToken ct = default) =>
        repository.DeleteComboAsync(id, ct);
}
