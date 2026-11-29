using BookingTicket.Application.Abstractions;

namespace BookingTicket.Application.Movies;

// Use case: điều phối. Chỉ gọi interface, không biết EF Core hay Controller.
public sealed class GetMovieQueryHandler
{
    private readonly IMovieRepository _repository;

    public GetMovieQueryHandler(IMovieRepository repository)
    {
        _repository = repository;
    }

    public async Task<MovieDto?> HandleAsync(
        GetMovieQuery query,
        CancellationToken cancellationToken = default)
    {
        var movie = await _repository.GetByIdAsync(query.Id, cancellationToken);

        if (movie is null)
            return null;

        // Map entity -> DTO ngay trong Application.
        return new MovieDto(movie.Id, movie.Title, movie.Year, movie.Director);
    }
}
