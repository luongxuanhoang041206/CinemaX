using BookingTicket.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace BookingTicket.Infrastructure.Persistence
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options): base(options)
        {

        }

        // Bảng Movies -> EF Core map sang entity Movie ở Domain.
        public DbSet<Movie> Movies => Set<Movie>();
    }
}
