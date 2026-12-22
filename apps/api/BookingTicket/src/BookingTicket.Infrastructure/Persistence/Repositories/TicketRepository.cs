using System.Data;
using BookingTicket.Application.Abstractions.Persistence;
using BookingTicket.Application.Features.Admin.Tickets;
using BookingTicket.Application.Features.Client.Tickets;
using BookingTicket.Domain.Exceptions;
using BookingTicket.Infrastructure.Entities.Scaffolded;
using Microsoft.EntityFrameworkCore;
using ScaffoldedDbContext = BookingTicket.Infrastructure.Persistence.Scaffolded.AppDbContext;

namespace BookingTicket.Infrastructure.Persistence.Repositories;

internal static class TicketIssuance
{
    public static void AddMissing(ScaffoldedDbContext db, IEnumerable<BookingDetail> details, DateTime now)
    {
        foreach (var detail in details)
        {
            if (detail.Ticket is not null) continue;
            db.Tickets.Add(new Ticket
            {
                BookingDetailId = detail.BookingDetailId,
                TicketCode = $"CX{Guid.NewGuid():N}".ToUpperInvariant(),
                Qrtoken = Guid.NewGuid().ToString("N"),
                Status = "Issued",
                IssuedAt = now
            });
        }
    }
}

public sealed class TicketRepository(ScaffoldedDbContext db) : ITicketRepository
{
    private IQueryable<TicketDto> Query() => db.Tickets.AsNoTracking().Select(t => new TicketDto(
        t.TicketId, t.BookingDetail.BookingId, t.TicketCode, t.Qrtoken, t.Status,
        t.BookingDetail.Booking.Showtime.Movie.Title,
        t.BookingDetail.Booking.Showtime.Room.Cinema.Name,
        t.BookingDetail.Booking.Showtime.Room.RoomName,
        t.BookingDetail.Booking.Showtime.ShowDate,
        t.BookingDetail.Booking.Showtime.StartTime,
        t.BookingDetail.ShowtimeSeat.Seat.SeatRow,
        t.BookingDetail.ShowtimeSeat.Seat.SeatNumber, t.IssuedAt, t.CheckedInAt));

    public async Task<IReadOnlyList<TicketDto>> MineAsync(int userId, CancellationToken ct) =>
        await QueryForUser(userId).OrderByDescending(t => t.IssuedAt).ToListAsync(ct);

    public async Task<IReadOnlyList<TicketDto>> BookingAsync(int userId, int bookingId, CancellationToken ct)
    {
        if (!await db.Bookings.AnyAsync(b => b.BookingId == bookingId && b.UserId == userId, ct))
            throw new AppNotFoundException("Không tìm thấy booking.");
        return await QueryForUser(userId).Where(t => t.BookingId == bookingId).ToListAsync(ct);
    }

    private IQueryable<TicketDto> QueryForUser(int userId)
    {
        var ids = db.Tickets.Where(t => t.BookingDetail.Booking.UserId == userId).Select(t => t.TicketId);
        return Query().Where(t => ids.Contains(t.TicketId));
    }

    public async Task<CheckInResponse> CheckInAsync(int staffId, CheckInRequest request, CancellationToken ct)
    {
        var value = request.Value?.Trim();
        if (string.IsNullOrEmpty(value)) throw new AppValidationException("Thiếu mã vé.");
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var ticket = await db.Tickets.Include(t => t.BookingDetail).ThenInclude(d => d.Booking)
            .ThenInclude(b => b.Showtime).ThenInclude(s => s.Movie)
            .Include(t => t.BookingDetail).ThenInclude(d => d.Booking).ThenInclude(b => b.Showtime)
            .ThenInclude(s => s.Room).ThenInclude(r => r.Cinema)
            .Include(t => t.BookingDetail).ThenInclude(d => d.ShowtimeSeat).ThenInclude(s => s.Seat)
            .SingleOrDefaultAsync(t => t.TicketCode == value || t.Qrtoken == value, ct);
        if (ticket is null) throw new AppNotFoundException("Không tìm thấy vé.");
        if (ticket.Status != "Issued" || ticket.BookingDetail.Booking.Status != "Confirmed")
            throw new AppConflictException("Vé đã được sử dụng hoặc không còn hợp lệ.");
        var today = DateOnly.FromDateTime(DateTime.UtcNow.AddHours(7));
        if (ticket.BookingDetail.Booking.Showtime.ShowDate != today)
            throw new AppConflictException("Vé không thuộc ngày chiếu hôm nay.");
        var now = DateTime.UtcNow;
        ticket.Status = "Used";
        ticket.CheckedInAt = now;
        ticket.CheckedInByUserId = staffId;
        db.TicketCheckInLogs.Add(new TicketCheckInLog
        {
            TicketId = ticket.TicketId, StaffId = staffId, Action = "CheckIn",
            Message = "Soát vé thành công.", CreatedAt = now
        });
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        var show = ticket.BookingDetail.Booking.Showtime;
        var seat = ticket.BookingDetail.ShowtimeSeat.Seat;
        return new(ticket.TicketId, ticket.TicketCode, ticket.Status, now, show.Movie.Title,
            show.ShowDate, show.StartTime, show.Room.Cinema.Name, show.Room.RoomName, $"{seat.SeatRow}{seat.SeatNumber}");
    }
}
