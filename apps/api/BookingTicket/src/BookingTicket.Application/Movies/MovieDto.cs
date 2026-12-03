namespace BookingTicket.Application.Movies;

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
