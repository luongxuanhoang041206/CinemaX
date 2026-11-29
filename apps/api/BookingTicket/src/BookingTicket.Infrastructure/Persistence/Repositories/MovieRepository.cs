using BookingTicket.Application.Abstractions;
using BookingTicket.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace BookingTicket.Infrastructure.Persistence.Repositories;

// Infrastructure: implement interface bằng EF Core / DbContext.
public sealed class MovieRepository : IMovieRepository
{
    private readonly AppDbContext _db;

    public MovieRepository(AppDbContext db)
    {
        _db = db;
    }

    public async Task<Movie?> GetByIdAsync(
        int id,
        CancellationToken cancellationToken = default)
    {
        return await _db.Movies
            .AsNoTracking() // chỉ đọc, không tracking -> nhẹ hơn
            .FirstOrDefaultAsync(m => m.Id == id, cancellationToken);
    }
}
