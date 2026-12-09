using System.ComponentModel.DataAnnotations;

namespace BookingTicket.Application.Features.Admin.Genres;

public sealed record GenreRequest(
    [Required, StringLength(50, MinimumLength = 1)] string GenreName);
