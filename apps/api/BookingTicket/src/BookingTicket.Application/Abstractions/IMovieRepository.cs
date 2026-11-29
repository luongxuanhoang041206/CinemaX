using BookingTicket.Domain.Entities;

namespace BookingTicket.Application.Abstractions;

// Application định nghĩa "cổng" (interface). Không biết implementation ở đâu.
public interface IMovieRepository
{
    Task<Movie?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
}
