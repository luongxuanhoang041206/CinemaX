using System.ComponentModel.DataAnnotations;

namespace BookingTicket.Application.Fnb;

public sealed record FoodItemDto(
    int FoodItemId,
    string Name,
    string? Description,
    string? ImageUrl,
    decimal Price,
    string Category,
    bool IsActive,
    DateTime CreatedAt,
    DateTime? UpdatedAt);

public sealed record FoodItemRequest(
    [Required, StringLength(150, MinimumLength = 1)] string Name,
    string? Description,
    [StringLength(500)] string? ImageUrl,
    [Range(typeof(decimal), "0.01", "100000000")] decimal Price,
    [Required, StringLength(50, MinimumLength = 1)] string Category,
    bool IsActive = true);

public sealed record ComboItemRequest(
    [Range(1, int.MaxValue)] int FoodItemId,
    [Range(1, 1000)] int Quantity);

public sealed record ComboItemDto(
    int FoodItemId,
    string FoodName,
    int Quantity);

public sealed record ComboDto(
    int ComboId,
    string Name,
    string? Description,
    string? ImageUrl,
    decimal Price,
    bool IsActive,
    DateTime CreatedAt,
    DateTime? UpdatedAt,
    IReadOnlyList<ComboItemDto> Items);

public sealed record ComboRequest(
    [Required, StringLength(150, MinimumLength = 1)] string Name,
    string? Description,
    [StringLength(500)] string? ImageUrl,
    [Range(typeof(decimal), "0.01", "100000000")] decimal Price,
    bool IsActive = true,
    IReadOnlyCollection<ComboItemRequest>? Items = null);

public sealed record FnbMenuDto(
    IReadOnlyList<string> Categories,
    IReadOnlyList<FoodItemDto> Foods,
    IReadOnlyList<ComboDto> Combos);
