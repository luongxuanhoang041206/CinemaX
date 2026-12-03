using System.ComponentModel.DataAnnotations;

namespace BookingTicket.Application.Cinemas;

public sealed record CinemaDto(
    int CinemaId,
    string Name,
    string Address,
    string City,
    string? Phone,
    bool IsActive,
    DateTime CreatedAt,
    DateTime? UpdatedAt);

public sealed record CinemaRequest(
    [Required, StringLength(150, MinimumLength = 1)] string Name,
    [Required, StringLength(255, MinimumLength = 1)] string Address,
    [Required, StringLength(100, MinimumLength = 1)] string City,
    [StringLength(15)] string? Phone,
    bool IsActive = true);
