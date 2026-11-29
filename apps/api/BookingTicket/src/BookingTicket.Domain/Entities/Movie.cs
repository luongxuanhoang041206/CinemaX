namespace BookingTicket.Domain.Entities;

// Domain: entity thuần, không biết EF Core / HTTP / SQL Server.
public class Movie
{
    public int Id { get; set; }
    public string Title { get; set; } = string.Empty;
    public int Year { get; set; }
    public string Director { get; set; } = string.Empty;
}
