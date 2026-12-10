using System;
using System.Collections.Generic;
using System.Text;

using BookingTicket.Application.Abstractions.Persistence;
using BookingTicket.Application.Features.Admin.Seats;
using BookingTicket.Domain.Exceptions;
using BookingTicket.Infrastructure.Entities.Scaffolded;
using Microsoft.EntityFrameworkCore;
using ScaffoldedDbContext =
    BookingTicket.Infrastructure.Persistence.Scaffolded.AppDbContext;

namespace BookingTicket.Infrastructure.Persistence.Repositories;

public sealed class SeatRepository(ScaffoldedDbContext db) : ISeatRepository
{
    public async Task<IReadOnlyList<SeatDto>> ListByRoomAsync(
        int roomId,
        CancellationToken ct = default)
    {
        if (!await db.Rooms.AnyAsync(x => x.RoomId == roomId, ct))
        {
            throw new AppNotFoundException("Không tìm thấy phòng chiếu.");
        }

        var seats = await db.Seats
            .AsNoTracking()
            .Where(x => x.RoomId == roomId)
            .OrderBy(x => x.SeatRow)
            .ThenBy(x => x.SeatNumber)
            .ToListAsync(ct);

        return seats.Select(ToDto).ToArray();
    }

    public async Task<IReadOnlyList<SeatDto>> GenerateAsync(
        int roomId,
        GenerateSeatsRequest request,
        CancellationToken ct = default)
    {
        if (!await db.Rooms.AnyAsync(x => x.RoomId == roomId, ct))
        {
            throw new AppNotFoundException("Không tìm thấy phòng chiếu.");
        }

        var existing = await db.Seats.AnyAsync(x => x.RoomId == roomId, ct);
        if (existing)
        {
            throw new AppConflictException(
                "Phòng đã có sơ đồ ghế. Không tạo lại để tránh trùng ghế.");
        }

        var coupleRows = (request.CoupleRows ?? Array.Empty<string>())
            .Select(x => x.Trim().ToUpperInvariant())
            .ToHashSet();

        var seats = new List<Seat>();

        for (var rowIndex = 0; rowIndex < request.Rows; rowIndex++)
        {
            var row = ((char)('A' + rowIndex)).ToString();

            for (var number = 1; number <= request.SeatsPerRow; number++)
            {
                var seatType = coupleRows.Contains(row)
                    ? "Couple"
                    : request.DefaultSeatType;

                seats.Add(new Seat
                {
                    RoomId = roomId,
                    SeatRow = row,
                    SeatNumber = number,
                    SeatType = seatType,
                    IsActive = true
                });
            }
        }

        db.Seats.AddRange(seats);

        try
        {
            await db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            throw new AppConflictException(
                "Không tạo được sơ đồ ghế. Kiểm tra unique seat trong phòng.");
        }

        return seats.Select(ToDto).ToArray();
    }

    public async Task<SeatDto?> UpdateTypeAsync(
        int seatId,
        UpdateSeatTypeRequest request,
        CancellationToken ct = default)
    {
        var seat = await db.Seats
            .FirstOrDefaultAsync(x => x.SeatId == seatId, ct);

        if (seat is null)
        {
            return null;
        }

        seat.SeatType = request.SeatType;
        await db.SaveChangesAsync(ct);

        return ToDto(seat);
    }

    public async Task<SeatDto?> UpdateActiveAsync(
        int seatId,
        UpdateSeatActiveRequest request,
        CancellationToken ct = default)
    {
        var seat = await db.Seats
            .FirstOrDefaultAsync(x => x.SeatId == seatId, ct);

        if (seat is null)
        {
            return null;
        }

        // Ghế đã nằm trong lịch chiếu thì không đổi trạng thái,
        // vì sẽ làm lệch sơ đồ ShowtimeSeats đã tạo.
        var hasShowtimeSeats = await db.ShowtimeSeats
            .AnyAsync(x => x.SeatId == seatId, ct);

        if (hasShowtimeSeats && !request.IsActive)
        {
            throw new AppConflictException(
                "Ghế đã được dùng trong lịch chiếu. Không thể tắt ghế này.");
        }

        seat.IsActive = request.IsActive;
        await db.SaveChangesAsync(ct);

        return ToDto(seat);
    }

    private static SeatDto ToDto(Seat x) =>
        new(x.SeatId, x.RoomId, x.SeatRow, x.SeatNumber, x.SeatType, x.IsActive);
}