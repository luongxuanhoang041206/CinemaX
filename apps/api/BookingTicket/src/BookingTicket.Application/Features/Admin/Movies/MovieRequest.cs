using System.ComponentModel.DataAnnotations;

namespace BookingTicket.Application.Features.Admin.Movies;

public sealed record MovieRequest(
    [Required, StringLength(200, MinimumLength = 1)] string Title,
    string? Description,
    [Range(1, 1000)] int DurationMinutes,
    DateOnly? ReleaseDate,
    DateOnly? EndDate,
    [StringLength(500)] string? PosterUrl,
    [StringLength(500)] string? TrailerUrl,
    [StringLength(150)] string? Director,
    string? Actors,
    [StringLength(50)] string? Language,
    [Required, StringLength(10, MinimumLength = 1)] string AgeRating,
    [Required, StringLength(20, MinimumLength = 1)] string Status,
    IReadOnlyCollection<int>? GenreIds = null);
