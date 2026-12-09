using BookingTicket.Application.Abstractions.Persistence;
using BookingTicket.Application.Features.Admin.Movies;
using BookingTicket.Application.Features.Shared.Common;
using BookingTicket.Application.Features.Shared.Contracts;
using BookingTicket.Domain.Enums;
using BookingTicket.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;
using GenreEntity = BookingTicket.Infrastructure.Entities.Scaffolded.Genre;
using MovieEntity = BookingTicket.Infrastructure.Entities.Scaffolded.Movie;
using ScaffoldedDbContext = BookingTicket.Infrastructure.Persistence.Scaffolded.AppDbContext;

namespace BookingTicket.Infrastructure.Persistence.Repositories;

public sealed class MovieRepository(ScaffoldedDbContext db) : IMovieRepository
{
    public async Task<PageResult<MovieDto>> ListAsync(
        string? search,
        string? status,
        int? genreId,
        int page,
        int pageSize,
        CancellationToken ct = default)
    {
        var query = db.Movies.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(x => x.Title.Contains(term));
        }

        if (!string.IsNullOrWhiteSpace(status))
        {
            var normalizedStatus = status.Trim();
            query = query.Where(x => x.Status == normalizedStatus);
        }

        if (genreId.HasValue)
        {
            query = query.Where(x => x.Genres.Any(g => g.GenreId == genreId.Value));
        }

        var total = await query.CountAsync(ct);
        var rows = await query
            .Include(x => x.Genres)
            .OrderBy(x => x.Title)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        return new PageResult<MovieDto>(page, pageSize, total, rows.Select(ToDto).ToArray());
    }

    public async Task<IReadOnlyList<MovieDto>> ListByStatusAsync(string status, CancellationToken ct = default)
    {
        var rows = await db.Movies
            .AsNoTracking()
            .Include(x => x.Genres)
            .Where(x => x.Status == status)
            .OrderBy(x => x.ReleaseDate)
            .ThenBy(x => x.Title)
            .ToListAsync(ct);

        return rows.Select(ToDto).ToArray();
    }

    public async Task<MovieDto?> GetByIdAsync(int id, CancellationToken ct = default)
    {
        var entity = await db.Movies
            .AsNoTracking()
            .Include(x => x.Genres)
            .FirstOrDefaultAsync(x => x.MovieId == id, ct);

        return entity is null ? null : ToDto(entity);
    }

    public async Task<MovieDto> CreateAsync(MovieRequest request, CancellationToken ct = default)
    {
        var normalizedStatus = ValidateAndNormalizeStatus(request);

        var entity = new MovieEntity();
        CopyFields(entity, request, normalizedStatus);
        await ApplyGenresAsync(entity, request.GenreIds, ct);

        db.Movies.Add(entity);
        await db.SaveChangesAsync(ct);

        return ToDto(entity);
    }

    public async Task<MovieDto?> UpdateAsync(int id, MovieRequest request, CancellationToken ct = default)
    {
        var normalizedStatus = ValidateAndNormalizeStatus(request);

        var entity = await db.Movies
            .Include(x => x.Genres)
            .FirstOrDefaultAsync(x => x.MovieId == id, ct);

        if (entity is null) return null;

        CopyFields(entity, request, normalizedStatus);
        await ApplyGenresAsync(entity, request.GenreIds, ct);
        entity.UpdatedAt = DateTime.UtcNow;

        await db.SaveChangesAsync(ct);
        return ToDto(entity);
    }

    public async Task<bool> DeleteAsync(int id, CancellationToken ct = default)
    {
        var entity = await db.Movies.FindAsync([id], ct);
        if (entity is null) return false;

        var hasShowtimes = await db.Showtimes.AnyAsync(x => x.MovieId == id, ct);
        var hasReviews = await db.Reviews.AnyAsync(x => x.MovieId == id, ct);
        if (hasShowtimes || hasReviews)
        {
            throw new AppConflictException("Không thể xóa phim đang được suất chiếu hoặc đánh giá tham chiếu.");
        }

        db.Movies.Remove(entity);
        await db.SaveChangesAsync(ct);
        return true;
    }

    private async Task ApplyGenresAsync(
        MovieEntity movie,
        IReadOnlyCollection<int>? genreIds,
        CancellationToken ct)
    {
        if (genreIds is null) return;

        var ids = genreIds.Distinct().ToArray();
        List<GenreEntity> genres = [];
        if (ids.Length > 0)
        {
            genres = await db.Genres
                .Where(x => ids.Contains(x.GenreId))
                .ToListAsync(ct);

            if (genres.Count != ids.Length)
            {
                throw new AppValidationException("Có GenreId không tồn tại.");
            }
        }

        movie.Genres.Clear();
        foreach (var genre in genres)
        {
            movie.Genres.Add(genre);
        }
    }

    private static string ValidateAndNormalizeStatus(MovieRequest request)
    {
        var normalizedStatus = MovieStatus.Normalize(request.Status);
        if (normalizedStatus is null)
        {
            throw new AppValidationException("Status phải là một trong các giá trị: NowShowing, ComingSoon, Ended.");
        }

        if (request.ReleaseDate.HasValue && request.EndDate.HasValue && request.EndDate.Value < request.ReleaseDate.Value)
        {
            throw new AppValidationException("EndDate không được nhỏ hơn ReleaseDate.");
        }

        return normalizedStatus;
    }

    private static void CopyFields(MovieEntity target, MovieRequest source, string normalizedStatus)
    {
        target.Title = source.Title.Trim();
        target.Description = source.Description;
        target.DurationMinutes = source.DurationMinutes;
        target.ReleaseDate = source.ReleaseDate;
        target.EndDate = source.EndDate;
        target.PosterUrl = source.PosterUrl;
        target.TrailerUrl = source.TrailerUrl;
        target.Director = source.Director;
        target.Actors = source.Actors;
        target.Language = source.Language;
        target.AgeRating = source.AgeRating.Trim();
        target.Status = normalizedStatus;
    }

    private static MovieDto ToDto(MovieEntity entity)
    {
        var orderedGenres = entity.Genres.OrderBy(g => g.GenreName).ToArray();
        return new MovieDto(
            entity.MovieId,
            entity.Title,
            entity.Description,
            entity.DurationMinutes,
            entity.ReleaseDate,
            entity.EndDate,
            entity.PosterUrl,
            entity.TrailerUrl,
            entity.Director,
            entity.Actors,
            entity.Language,
            entity.AgeRating,
            entity.Status,
            entity.CreatedAt,
            entity.UpdatedAt,
            orderedGenres.Select(g => g.GenreId).ToArray(),
            orderedGenres.Select(g => g.GenreName).ToArray());
    }
}
