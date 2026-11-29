namespace BookingTicket.Application.Movies;

// DTO trả ra ngoài API, tách khỏi entity Domain.
public sealed record MovieDto(int Id, string Title, int Year, string Director);
