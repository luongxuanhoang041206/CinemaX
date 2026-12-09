using System.ComponentModel.DataAnnotations;

namespace BookingTicket.Application.Features.Admin.Fnb;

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

public sealed record ComboRequest(
    [Required, StringLength(150, MinimumLength = 1)] string Name,
    string? Description,
    [StringLength(500)] string? ImageUrl,
    [Range(typeof(decimal), "0.01", "100000000")] decimal Price,
    bool IsActive = true,
    IReadOnlyCollection<ComboItemRequest>? Items = null);
