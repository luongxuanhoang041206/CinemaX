using BookingTicket.Application.Abstractions.Persistence;
using BookingTicket.Application.Features.Admin.Cinemas;
using BookingTicket.Application.Features.Shared.Common;
using BookingTicket.Application.Features.Shared.Contracts;
using BookingTicket.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;
using CinemaEntity = BookingTicket.Infrastructure.Entities.Scaffolded.Cinema;
using ScaffoldedDbContext = BookingTicket.Infrastructure.Persistence.Scaffolded.AppDbContext;

namespace BookingTicket.Infrastructure.Persistence.Repositories;

public sealed class CinemaRepository(ScaffoldedDbContext db) : ICinemaRepository
{
    public async Task<PageResult<CinemaDto>> ListAsync(
        string? city,
        string? search,
        bool? isActive,
        int page,
        int pageSize,
        CancellationToken ct = default)
    {
        var query = db.Cinemas.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(city))
        {
            var normalizedCity = city.Trim();
            query = query.Where(x => x.City == normalizedCity);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(x => x.Name.Contains(term) || x.Address.Contains(term));
        }

        if (isActive.HasValue)
        {
            query = query.Where(x => x.IsActive == isActive.Value);
        }

        var total = await query.CountAsync(ct);
        var rows = await query
            .OrderBy(x => x.Name)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        return new PageResult<CinemaDto>(page, pageSize, total, rows.Select(ToDto).ToArray());
    }

    public async Task<IReadOnlyList<CinemaDto>> ListActiveAsync(
        string? city,
        string? search,
        CancellationToken ct = default)
    {
        var query = db.Cinemas
            .AsNoTracking()
            .Where(x => x.IsActive);

        if (!string.IsNullOrWhiteSpace(city))
        {
            var normalizedCity = city.Trim();
            query = query.Where(x => x.City == normalizedCity);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(x => x.Name.Contains(term) || x.Address.Contains(term));
        }

        var rows = await query.OrderBy(x => x.Name).ToListAsync(ct);
        return rows.Select(ToDto).ToArray();
    }

    public async Task<CinemaDto?> GetByIdAsync(int id, bool activeOnly, CancellationToken ct = default)
    {
        var query = db.Cinemas.AsNoTracking().Where(x => x.CinemaId == id);
        if (activeOnly)
        {
            query = query.Where(x => x.IsActive);
        }

        var entity = await query.FirstOrDefaultAsync(ct);
        return entity is null ? null : ToDto(entity);
    }

    public async Task<CinemaDto> CreateAsync(CinemaRequest request, CancellationToken ct = default)
    {
        var entity = new CinemaEntity
        {
            Name = request.Name.Trim(),
            Address = request.Address.Trim(),
            City = request.City.Trim(),
            Phone = request.Phone?.Trim(),
            IsActive = request.IsActive
        };

        db.Cinemas.Add(entity);
        await db.SaveChangesAsync(ct);
        return ToDto(entity);
    }

    public async Task<CinemaDto?> UpdateAsync(int id, CinemaRequest request, CancellationToken ct = default)
    {
        var entity = await db.Cinemas.FindAsync([id], ct);
        if (entity is null) return null;

        entity.Name = request.Name.Trim();
        entity.Address = request.Address.Trim();
        entity.City = request.City.Trim();
        entity.Phone = request.Phone?.Trim();
        entity.IsActive = request.IsActive;
        entity.UpdatedAt = DateTime.UtcNow;

        await db.SaveChangesAsync(ct);
        return ToDto(entity);
    }

    public async Task<bool> DeleteAsync(int id, CancellationToken ct = default)
    {
        var entity = await db.Cinemas.FindAsync([id], ct);
        if (entity is null) return false;

        if (await db.Rooms.AnyAsync(r => r.CinemaId == id, ct))
        {
            throw new AppConflictException("Không thể xóa rạp đang có phòng chiếu.");
        }

        db.Cinemas.Remove(entity);
        await db.SaveChangesAsync(ct);
        return true;
    }

    private static CinemaDto ToDto(CinemaEntity entity) =>
        new(
            entity.CinemaId,
            entity.Name,
            entity.Address,
            entity.City,
            entity.Phone,
            entity.IsActive,
            entity.CreatedAt,
            entity.UpdatedAt);
}
