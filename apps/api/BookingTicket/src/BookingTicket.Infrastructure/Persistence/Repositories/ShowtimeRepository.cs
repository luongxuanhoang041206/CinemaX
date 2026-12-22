using BookingTicket.Application.Abstractions.Persistence;
using BookingTicket.Application.Features.Admin.Showtimes;
using BookingTicket.Application.Features.Shared.Common;
using BookingTicket.Domain.Exceptions;
using BookingTicket.Infrastructure.Entities.Scaffolded;
using Microsoft.EntityFrameworkCore;
using ScaffoldedDbContext = BookingTicket.Infrastructure.Persistence.Scaffolded.AppDbContext;

namespace BookingTicket.Infrastructure.Persistence.Repositories;

public sealed class ShowtimeRepository(ScaffoldedDbContext db) : IShowtimeRepository
{
    public async Task<PageResult<ShowtimeDto>> AdminListAsync(
        int? movieId, int? cinemaId, int? roomId, DateOnly? date, string? status,
        int page, int pageSize, CancellationToken ct = default)
    {
        var query = db.Showtimes.AsNoTracking()
            .Include(x => x.Movie).Include(x => x.Room).AsQueryable();
        if (movieId.HasValue) query = query.Where(x => x.MovieId == movieId.Value);
        if (cinemaId.HasValue) query = query.Where(x => x.Room.CinemaId == cinemaId.Value);
        if (roomId.HasValue) query = query.Where(x => x.RoomId == roomId.Value);
        if (date.HasValue) query = query.Where(x => x.ShowDate == date.Value);
        if (!string.IsNullOrWhiteSpace(status)) query = query.Where(x => x.Status == status);

        var total = await query.CountAsync(ct);
        var rows = await query.OrderBy(x => x.ShowDate).ThenBy(x => x.StartTime)
            .Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);
        return new PageResult<ShowtimeDto>(page, pageSize, total, rows.Select(ToDto).ToArray());
    }

    public async Task<ShowtimeDto?> GetByIdAsync(int id, CancellationToken ct = default)
    {
        var row = await db.Showtimes.AsNoTracking().Include(x => x.Movie).Include(x => x.Room)
            .FirstOrDefaultAsync(x => x.ShowtimeId == id, ct);
        return row is null ? null : ToDto(row);
    }

    public async Task<ShowtimeDto> CreateAsync(ShowtimeRequest request, CancellationToken ct = default)
    {
        var (movie, room, endTime) = await ValidateRequest(request, ct);
        await EnsureNoOverlap(request.RoomId, request.ShowDate, request.StartTime, endTime, null, ct);

        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        var showtime = new Showtime
        {
            MovieId = movie.MovieId,
            RoomId = room.RoomId,
            ShowDate = request.ShowDate,
            StartTime = request.StartTime,
            EndTime = endTime,
            BasePrice = request.BasePrice,
            VipMultiplier = request.VipMultiplier,
            Status = "Active"
        };
        db.Showtimes.Add(showtime);

        try
        {
            await db.SaveChangesAsync(ct);
            var seats = await db.Seats.Where(x => x.RoomId == room.RoomId && x.IsActive).ToListAsync(ct);
            if (seats.Count == 0)
                throw new AppConflictException("Phòng chưa có ghế nào đang hoạt động.");

            foreach (var seat in seats)
                db.ShowtimeSeats.Add(new ShowtimeSeat
                {
                    ShowtimeId = showtime.ShowtimeId,
                    SeatId = seat.SeatId,
                    Status = "Available"
                });

            await db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
        }
        catch (DbUpdateException)
        {
            await transaction.RollbackAsync(ct);
            throw new AppConflictException("Suất chiếu hoặc sơ đồ ghế bị trùng. Tải lại dữ liệu rồi thử lại.");
        }

        showtime.Movie = movie;
        showtime.Room = room;
        return ToDto(showtime);
    }

    public async Task<ShowtimeDto?> UpdateAsync(int id, ShowtimeRequest request, CancellationToken ct = default)
    {
        var showtime = await db.Showtimes.Include(x => x.Movie).Include(x => x.Room)
            .FirstOrDefaultAsync(x => x.ShowtimeId == id, ct);
        if (showtime is null) return null;

        if (showtime.Status != "Active")
            throw new AppConflictException("Chỉ được sửa suất chiếu đang Active.");

        var (movie, room, endTime) = await ValidateRequest(request, ct);
        await EnsureNoOverlap(request.RoomId, request.ShowDate, request.StartTime, endTime, id, ct);

        var scheduleChanged = showtime.RoomId != request.RoomId ||
                              showtime.ShowDate != request.ShowDate ||
                              showtime.StartTime != request.StartTime;
        var oldRoomId = showtime.RoomId;
        var hasBookings = await db.Bookings.AnyAsync(x => x.ShowtimeId == id, ct);
        if (scheduleChanged && hasBookings)
            throw new AppConflictException("Không thể đổi phòng/ngày/giờ vì suất chiếu đã có booking.");

        await using var transaction = await db.Database.BeginTransactionAsync(ct);
        showtime.MovieId = movie.MovieId;
        showtime.RoomId = room.RoomId;
        showtime.ShowDate = request.ShowDate;
        showtime.StartTime = request.StartTime;
        showtime.EndTime = endTime;
        showtime.BasePrice = request.BasePrice;
        showtime.VipMultiplier = request.VipMultiplier;
        showtime.UpdatedAt = DateTime.UtcNow;

        try
        {
            await db.SaveChangesAsync(ct);

            var currentShowtimeSeats = await db.ShowtimeSeats
                .Where(x => x.ShowtimeId == id).ToListAsync(ct);
            if (oldRoomId != room.RoomId)
            {
                db.ShowtimeSeats.RemoveRange(currentShowtimeSeats);
                currentShowtimeSeats.Clear();
            }
            var existingSeatIds = currentShowtimeSeats.Select(x => x.SeatId).ToList();
            var newSeats = await db.Seats.Where(x => x.RoomId == room.RoomId && x.IsActive &&
                                                     !existingSeatIds.Contains(x.SeatId)).ToListAsync(ct);
            foreach (var seat in newSeats)
                db.ShowtimeSeats.Add(new ShowtimeSeat
                {
                    ShowtimeId = id,
                    SeatId = seat.SeatId,
                    Status = "Available"
                });

            await db.SaveChangesAsync(ct);
            await transaction.CommitAsync(ct);
        }
        catch (DbUpdateException)
        {
            await transaction.RollbackAsync(ct);
            throw new AppConflictException("Suất chiếu bị trùng lịch hoặc vi phạm ràng buộc dữ liệu.");
        }

        showtime.Movie = movie;
        showtime.Room = room;
        return ToDto(showtime);
    }

    public async Task<bool> DeleteAsync(int id, CancellationToken ct = default)
    {
        var showtime = await db.Showtimes.FirstOrDefaultAsync(x => x.ShowtimeId == id, ct);
        if (showtime is null) return false;

        if (await db.Bookings.AnyAsync(x => x.ShowtimeId == id, ct))
            throw new AppConflictException("Không thể xóa suất chiếu đã có booking.");

        if (await db.ShowtimeSeats.AnyAsync(x => x.ShowtimeId == id &&
                (x.Status == "Held" || x.Status == "Booked"), ct))
            throw new AppConflictException("Không thể xóa suất chiếu đang có ghế Held hoặc Booked.");

        // FK ShowtimeSeats -> Showtimes cascade theo scaffolded schema.
        db.Showtimes.Remove(showtime);
        await db.SaveChangesAsync(ct);
        return true;
    }

    public async Task<ShowtimeDto?> SetStatusAsync(int id, string status, CancellationToken ct = default)
    {
        await using var tx = await db.Database.BeginTransactionAsync(System.Data.IsolationLevel.Serializable, ct);
        var show = await db.Showtimes.Include(x => x.Movie).Include(x => x.Room)
            .SingleOrDefaultAsync(x => x.ShowtimeId == id, ct);
        if (show is null) return null;
        if (show.Status == status) return ToDto(show);
        if (show.Status != "Active" || status is not ("Cancelled" or "Finished"))
            throw new AppConflictException("Không thể đổi trạng thái suất chiếu.");
        if (status == "Cancelled" && await db.Bookings.AnyAsync(b => b.ShowtimeId == id, ct))
            throw new AppConflictException("Suất chiếu đã có booking, cần xử lý booking trước khi hủy.");
        if (status == "Finished")
        {
            var localNow = DateTime.UtcNow.AddHours(7);
            var end = show.ShowDate.ToDateTime(show.EndTime);
            if (end > localNow) throw new AppConflictException("Suất chiếu chưa kết thúc.");
        }
        show.Status = status;
        show.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return ToDto(show);
    }

    public async Task<IReadOnlyList<ShowtimeDto>> ClientListAsync(
        int? movieId, int? cinemaId, DateOnly? date, CancellationToken ct = default)
    {
        var query = db.Showtimes.AsNoTracking().Include(x => x.Movie).Include(x => x.Room)
            .Where(x => x.Status == "Active").AsQueryable();
        if (movieId.HasValue) query = query.Where(x => x.MovieId == movieId.Value);
        if (cinemaId.HasValue) query = query.Where(x => x.Room.CinemaId == cinemaId.Value);
        if (date.HasValue) query = query.Where(x => x.ShowDate == date.Value);
        var rows = await query.OrderBy(x => x.ShowDate).ThenBy(x => x.StartTime).ToListAsync(ct);
        return rows.Select(ToDto).ToArray();
    }

    public async Task<IReadOnlyList<ShowtimeSeatDto>?> GetSeatsAsync(
        int showtimeId, CancellationToken ct = default)
    {
        if (!await db.Showtimes.AnyAsync(x => x.ShowtimeId == showtimeId, ct)) return null;

        var now = DateTime.UtcNow;
        var rows = await db.ShowtimeSeats.AsNoTracking().Include(x => x.Seat)
            .Where(x => x.ShowtimeId == showtimeId && x.Seat.IsActive)
            .OrderBy(x => x.Seat.SeatRow).ThenBy(x => x.Seat.SeatNumber)
            .ToListAsync(ct);

        return rows.Select(x => new ShowtimeSeatDto(
            x.SeatId,
            x.Seat.SeatRow,
            x.Seat.SeatNumber,
            x.Seat.SeatType,
            x.Status == "Booked" ? "Booked" :
            x.Status == "Held" && x.HeldUntil > now ? "Held" : "Available"))
            .ToArray();
    }

    private async Task<(Movie Movie, Room Room, TimeOnly EndTime)> ValidateRequest(
        ShowtimeRequest request, CancellationToken ct)
    {
        var movie = await db.Movies.FirstOrDefaultAsync(x => x.MovieId == request.MovieId, ct);
        if (movie is null) throw new AppValidationException("MovieId không tồn tại.");

        var room = await db.Rooms.FirstOrDefaultAsync(x => x.RoomId == request.RoomId, ct);
        if (room is null) throw new AppValidationException("RoomId không tồn tại.");
        if (!room.IsActive) throw new AppConflictException("Phòng chiếu không hoạt động.");

        if (request.VipMultiplier < 1)
            throw new AppValidationException("VipMultiplier phải lớn hơn hoặc bằng 1.");
        if (request.BasePrice <= 0)
            throw new AppValidationException("BasePrice phải lớn hơn 0.");
        if (movie.DurationMinutes <= 0)
            throw new AppValidationException("Thời lượng phim không hợp lệ.");

        var totalMinutes = request.StartTime.ToTimeSpan().TotalMinutes + movie.DurationMinutes;
        if (totalMinutes >= 24 * 60)
            throw new AppValidationException("Suất chiếu phải kết thúc trong cùng ngày.");

        var endTime = request.StartTime.AddMinutes(movie.DurationMinutes);
        if (endTime <= request.StartTime)
            throw new AppValidationException("EndTime phải sau StartTime.");

        return (movie, room, endTime);
    }

    private async Task EnsureNoOverlap(
        int roomId, DateOnly showDate, TimeOnly startTime, TimeOnly endTime,
        int? exceptShowtimeId, CancellationToken ct)
    {
        var query = db.Showtimes.Where(x => x.RoomId == roomId &&
            x.ShowDate == showDate && x.Status != "Cancelled" &&
            x.StartTime < endTime && x.EndTime > startTime);
        if (exceptShowtimeId.HasValue)
            query = query.Where(x => x.ShowtimeId != exceptShowtimeId.Value);
        if (await query.AnyAsync(ct))
            throw new AppConflictException("Khung giờ bị chồng lấn với suất chiếu khác trong cùng phòng.");
    }

    private static ShowtimeDto ToDto(Showtime x) => new(
        x.ShowtimeId, x.MovieId, x.Movie.Title, x.RoomId, x.Room.RoomName,
        x.Room.CinemaId, x.ShowDate, x.StartTime, x.EndTime, x.BasePrice,
        x.VipMultiplier, x.Status, x.CreatedAt, x.UpdatedAt);
}
