using BookingTicket.Application.Features.Admin.Fnb;
using BookingTicket.Application.Features.Shared.Contracts;

namespace BookingTicket.Application.Abstractions.Persistence;

public interface IFnbRepository
{
    Task<IReadOnlyList<string>> ListCategoriesAsync(bool activeOnly, CancellationToken ct = default);
    Task<IReadOnlyList<FoodItemDto>> ListFoodsAsync(string? category, string? search, bool activeOnly, CancellationToken ct = default);
    Task<FoodItemDto?> GetFoodByIdAsync(int id, bool activeOnly, CancellationToken ct = default);
    Task<FoodItemDto> CreateFoodAsync(FoodItemRequest request, CancellationToken ct = default);
    Task<FoodItemDto?> UpdateFoodAsync(int id, FoodItemRequest request, CancellationToken ct = default);
    Task<bool?> ToggleFoodAsync(int id, CancellationToken ct = default);
    Task<bool> DeleteFoodAsync(int id, CancellationToken ct = default);

    Task<IReadOnlyList<ComboDto>> ListCombosAsync(string? search, bool activeOnly, CancellationToken ct = default);
    Task<ComboDto?> GetComboByIdAsync(int id, bool activeOnly, CancellationToken ct = default);
    Task<ComboDto> CreateComboAsync(ComboRequest request, CancellationToken ct = default);
    Task<ComboDto?> UpdateComboAsync(int id, ComboRequest request, CancellationToken ct = default);
    Task<bool?> ToggleComboAsync(int id, CancellationToken ct = default);
    Task<bool> DeleteComboAsync(int id, CancellationToken ct = default);
}
