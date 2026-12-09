using BookingTicket.Application.Abstractions.Persistence;
using BookingTicket.Application.Features.Admin.Genres;
using BookingTicket.Application.Features.Shared.Contracts;
using BookingTicket.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;
using GenreEntity = BookingTicket.Infrastructure.Entities.Scaffolded.Genre;
using ScaffoldedDbContext = BookingTicket.Infrastructure.Persistence.Scaffolded.AppDbContext;

namespace BookingTicket.Infrastructure.Persistence.Repositories;

public sealed class GenreRepository(ScaffoldedDbContext db) : IGenreRepository
{
    public async Task<IReadOnlyList<GenreDto>> ListAsync(CancellationToken ct = default) =>
        await db.Genres
            .AsNoTracking()
            .OrderBy(x => x.GenreName)
            .Select(x => new GenreDto(x.GenreId, x.GenreName))
            .ToListAsync(ct);

    public async Task<GenreDto?> GetByIdAsync(int id, CancellationToken ct = default) =>
        await db.Genres
            .AsNoTracking()
            .Where(x => x.GenreId == id)
            .Select(x => new GenreDto(x.GenreId, x.GenreName))
            .FirstOrDefaultAsync(ct);

    public async Task<GenreDto> CreateAsync(GenreRequest request, CancellationToken ct = default)
    {
        var entity = new GenreEntity { GenreName = request.GenreName.Trim() };
        db.Genres.Add(entity);
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            throw new AppConflictException("Tên thể loại đã tồn tại.");
        }

        return new GenreDto(entity.GenreId, entity.GenreName);
    }

    public async Task<GenreDto?> UpdateAsync(int id, GenreRequest request, CancellationToken ct = default)
    {
        var entity = await db.Genres.FindAsync([id], ct);
        if (entity is null) return null;

        entity.GenreName = request.GenreName.Trim();
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            throw new AppConflictException("Tên thể loại đã tồn tại.");
        }

        return new GenreDto(entity.GenreId, entity.GenreName);
    }

    public async Task<bool> DeleteAsync(int id, CancellationToken ct = default)
    {
        var entity = await db.Genres.FindAsync([id], ct);
        if (entity is null) return false;

        if (await db.Movies.AnyAsync(m => m.Genres.Any(g => g.GenreId == id), ct))
        {
            throw new AppConflictException("Không thể xóa thể loại đang gắn với phim.");
        }

        db.Genres.Remove(entity);
        await db.SaveChangesAsync(ct);
        return true;
    }
}
