using System.ComponentModel.DataAnnotations;

namespace BookingTicket.Application.Genres;

public sealed record GenreDto(int GenreId, string GenreName);

public sealed record GenreRequest(
    [Required, StringLength(50, MinimumLength = 1)] string GenreName);
