namespace BookingTicket.Application.Features.Shared.Contracts;

public sealed record MovieDto(
    int MovieId,
    string Title,
    string? Description,
    int DurationMinutes,
    DateOnly? ReleaseDate,
    DateOnly? EndDate,
    string? PosterUrl,
    string? TrailerUrl,
    string? Director,
    string? Actors,
    string? Language,
    string AgeRating,
    string Status,
    DateTime CreatedAt,
    DateTime? UpdatedAt,
    IReadOnlyList<int> GenreIds,
    IReadOnlyList<string> Genres);

public sealed record GenreDto(int GenreId, string GenreName);

public sealed record CinemaDto(
    int CinemaId,
    string Name,
    string Address,
    string City,
    string? Phone,
    bool IsActive,
    DateTime CreatedAt,
    DateTime? UpdatedAt);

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

public sealed record FnbMenuDto(
    IReadOnlyList<string> Categories,
    IReadOnlyList<FoodItemDto> Foods,
    IReadOnlyList<ComboDto> Combos);
