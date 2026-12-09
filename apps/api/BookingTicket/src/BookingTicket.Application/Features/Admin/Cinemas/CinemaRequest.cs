using System.ComponentModel.DataAnnotations;

namespace BookingTicket.Application.Features.Admin.Cinemas;

public sealed record CinemaRequest(
    [Required, StringLength(150, MinimumLength = 1)] string Name,
    [Required, StringLength(255, MinimumLength = 1)] string Address,
    [Required, StringLength(100, MinimumLength = 1)] string City,
    [StringLength(15)] string? Phone,
    bool IsActive = true);
