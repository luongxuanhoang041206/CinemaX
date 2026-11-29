using BookingTicket.Application.Movies;
using Microsoft.AspNetCore.Mvc;

namespace BookingTicket.Controllers;

// API / Presentation: chỉ nhận HTTP request và gọi use case.
[ApiController]
[Route("api/movies")]
public class MoviesController : ControllerBase
{
    private readonly GetMovieQueryHandler _handler;

    public MoviesController(GetMovieQueryHandler handler)
    {
        _handler = handler;
    }

    // GET /api/movies/1
    [HttpGet("{id:int}")]
    public async Task<ActionResult<MovieDto>> Get(
        int id,
        CancellationToken cancellationToken)
    {
        var movie = await _handler.HandleAsync(new GetMovieQuery(id), cancellationToken);

        return movie is null ? NotFound() : Ok(movie);
    }
}
