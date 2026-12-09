using System.ComponentModel.DataAnnotations;

namespace BookingTicket.Application.Features.Admin.Rooms;

public sealed record RoomDto(
    int RoomId,
    int CinemaId,
    string RoomName,
    string RoomType,
    bool IsActive,
    DateTime CreatedAt,
    DateTime? UpdatedAt);

public sealed record RoomRequest(
    [Range(1, int.MaxValue)] int CinemaId,
    [Required, StringLength(100, MinimumLength = 1)] string RoomName,
    [Required, StringLength(30, MinimumLength = 1)] string RoomType,
    bool IsActive = true);
