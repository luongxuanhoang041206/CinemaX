using BookingTicket.Application.Abstractions.Persistence;
using BookingTicket.Application.Features.Admin.Rooms;
using BookingTicket.Domain.Exceptions;
using Microsoft.EntityFrameworkCore;
using RoomEntity = BookingTicket.Infrastructure.Entities.Scaffolded.Room;
using ScaffoldedDbContext = BookingTicket.Infrastructure.Persistence.Scaffolded.AppDbContext;

namespace BookingTicket.Infrastructure.Persistence.Repositories;

public sealed class RoomRepository(ScaffoldedDbContext db) : IRoomRepository
{
    public async Task<IReadOnlyList<RoomDto>> ListAsync(int? cinemaId, CancellationToken ct = default)
    {
        var query = db.Rooms.AsNoTracking().AsQueryable();
        if (cinemaId.HasValue)
        {
            query = query.Where(x => x.CinemaId == cinemaId.Value);
        }

        var rows = await query.OrderBy(x => x.RoomName).ToListAsync(ct);
        return rows.Select(ToDto).ToArray();
    }

    public async Task<RoomDto?> GetByIdAsync(int id, CancellationToken ct = default)
    {
        var entity = await db.Rooms.AsNoTracking().FirstOrDefaultAsync(x => x.RoomId == id, ct);
        return entity is null ? null : ToDto(entity);
    }

    public async Task<RoomDto> CreateAsync(RoomRequest request, CancellationToken ct = default)
    {
        await RequireCinemaAsync(request.CinemaId, ct);

        var entity = new RoomEntity
        {
            CinemaId = request.CinemaId,
            RoomName = request.RoomName.Trim(),
            RoomType = request.RoomType.Trim(),
            IsActive = request.IsActive
        };

        db.Rooms.Add(entity);
        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            throw new AppConflictException("Tên phòng đã tồn tại trong rạp này.");
        }

        return ToDto(entity);
    }

    public async Task<RoomDto?> UpdateAsync(int id, RoomRequest request, CancellationToken ct = default)
    {
        var entity = await db.Rooms.FindAsync([id], ct);
        if (entity is null) return null;

        await RequireCinemaAsync(request.CinemaId, ct);

        entity.CinemaId = request.CinemaId;
        entity.RoomName = request.RoomName.Trim();
        entity.RoomType = request.RoomType.Trim();
        entity.IsActive = request.IsActive;
        entity.UpdatedAt = DateTime.UtcNow;

        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            throw new AppConflictException("Tên phòng đã tồn tại trong rạp này.");
        }

        return ToDto(entity);
    }

    public async Task<bool> DeleteAsync(int id, CancellationToken ct = default)
    {
        var entity = await db.Rooms.FindAsync([id], ct);
        if (entity is null) return false;

        var hasSeats = await db.Seats.AnyAsync(x => x.RoomId == id, ct);
        var hasShowtimes = await db.Showtimes.AnyAsync(x => x.RoomId == id, ct);
        if (hasSeats || hasShowtimes)
        {
            throw new AppConflictException("Không thể xóa phòng đang có ghế hoặc suất chiếu.");
        }

        db.Rooms.Remove(entity);
        await db.SaveChangesAsync(ct);
        return true;
    }

    private async Task RequireCinemaAsync(int cinemaId, CancellationToken ct)
    {
        if (!await db.Cinemas.AnyAsync(x => x.CinemaId == cinemaId, ct))
        {
            throw new AppValidationException("CinemaId không tồn tại.");
        }
    }

    private static RoomDto ToDto(RoomEntity entity) =>
        new(
            entity.RoomId,
            entity.CinemaId,
            entity.RoomName,
            entity.RoomType,
            entity.IsActive,
            entity.CreatedAt,
            entity.UpdatedAt);
}
