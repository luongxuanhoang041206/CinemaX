using System.Data;
using BookingTicket.Application.Abstractions.Persistence;
using BookingTicket.Application.Features.Admin.Bookings;
using BookingTicket.Application.Features.Client.Bookings;
using BookingTicket.Application.Features.Shared.Common;
using BookingTicket.Domain.Exceptions;
using BookingTicket.Infrastructure.Entities.Scaffolded;
using Microsoft.EntityFrameworkCore;
using ScaffoldedDbContext = BookingTicket.Infrastructure.Persistence.Scaffolded.AppDbContext;

namespace BookingTicket.Infrastructure.Persistence.Repositories;

public sealed class BookingRepository(ScaffoldedDbContext db) : IBookingRepository
    {
        private static readonly TimeSpan HoldDuration = TimeSpan.FromMinutes(10);

        public async Task<HoldSeatsResponse> HoldSeatsAsync(
            int userId,
            int showtimeId,
            HoldSeatsRequest request,
            CancellationToken ct = default)
        {
            var seatIds = request.SeatIds.Distinct().ToArray();
            if (seatIds.Length == 0 || seatIds.Length != request.SeatIds.Count)
                throw new AppValidationException("Danh sách ghế rỗng hoặc bị lặp.");

            var now = DateTime.UtcNow;
            var heldUntil = now.Add(HoldDuration);

            await using var tx = await db.Database.BeginTransactionAsync(
                IsolationLevel.Serializable, ct);

            await ExpirePendingCoreAsync(now, ct);

            var showtime = await db.Showtimes
                .FirstOrDefaultAsync(x =>
                    x.ShowtimeId == showtimeId &&
                    x.Status == "Active" &&
                    x.ShowDate >= DateOnly.FromDateTime(now), ct);

            if (showtime is null)
                throw new AppNotFoundException("Không tìm thấy suất chiếu đang hoạt động.");

            var draft = await db.Bookings
                .Where(x =>
                    x.UserId == userId &&
                    x.ShowtimeId == showtimeId &&
                    x.Status == "Pending" &&
                    x.ExpiresAt > now &&
                    !x.BookingDetails.Any() &&
                    !x.BookingFoods.Any() &&
                    !x.BookingCombos.Any())
                .OrderByDescending(x => x.CreatedAt)
                .FirstOrDefaultAsync(ct);

            if (draft is null)
            {
                draft = new Booking
                {
                    UserId = userId,
                    ShowtimeId = showtimeId,
                    BookingCode = NewBookingCode(),
                    Status = "Pending",
                    SubtotalAmount = 0,
                    DiscountAmount = 0,
                    ExpiresAt = heldUntil
                };
                db.Bookings.Add(draft);
                await db.SaveChangesAsync(ct);
            }
            else
            {
                draft.ExpiresAt = heldUntil;
                draft.UpdatedAt = now;
            }

            var seats = await db.ShowtimeSeats
                .Include(x => x.Seat)
                .Where(x => x.ShowtimeId == showtimeId &&
                            seatIds.Contains(x.SeatId))
                .ToListAsync(ct);

            if (seats.Count != seatIds.Length || seats.Any(x => !x.Seat.IsActive))
                throw new AppValidationException("Một hoặc nhiều ghế không tồn tại hoặc đã tắt.");

            foreach (var seat in seats)
            {
                var isAvailable = seat.Status == "Available";
                var isThisUsersDraft = seat.Status == "Held" &&
                                       seat.BookingId == draft.BookingId &&
                                       seat.HeldByUserId == userId &&
                                       seat.HeldUntil > now;

                if (!isAvailable && !isThisUsersDraft)
                    throw new AppConflictException(
                        $"Ghế {seat.Seat.SeatRow}{seat.Seat.SeatNumber} không còn trống.");

                seat.Status = "Held";
                seat.BookingId = draft.BookingId;
                seat.HeldByUserId = userId;
                seat.HeldUntil = heldUntil;
            }

            try
            {
                await db.SaveChangesAsync(ct);
                await tx.CommitAsync(ct);
            }
            catch (DbUpdateConcurrencyException)
            {
                await tx.RollbackAsync(ct);
                throw new AppConflictException("Ghế vừa được người khác giữ. Tải lại sơ đồ ghế.");
            }
            catch (DbUpdateException)
            {
                await tx.RollbackAsync(ct);
                throw new AppConflictException("Không giữ được ghế. Tải lại sơ đồ ghế.");
            }

            return new HoldSeatsResponse(
                draft.BookingId,
                showtimeId,
                heldUntil,
                seatIds);
        }

        public async Task<BookingDto> CreateAsync(
            int userId,
            CreateBookingRequest request,
            CancellationToken ct = default)
        {
            var now = DateTime.UtcNow;

            await using var tx = await db.Database.BeginTransactionAsync(
                IsolationLevel.Serializable, ct);

            var booking = await db.Bookings
                .Include(x => x.Showtime).ThenInclude(x => x.Movie)
                .Include(x => x.Showtime).ThenInclude(x => x.Room).ThenInclude(x => x.Cinema)
                .FirstOrDefaultAsync(x =>
                    x.BookingId == request.BookingId &&
                    x.UserId == userId, ct);

            if (booking is null)
                throw new AppNotFoundException("Không tìm thấy booking.");

            if (booking.Status != "Pending" || booking.ExpiresAt <= now)
                throw new AppConflictException("Hold đã hết hạn hoặc booking không còn Pending.");

            if (booking.BookingDetails.Count != 0 ||
                booking.BookingFoods.Count != 0 ||
                booking.BookingCombos.Count != 0)
                throw new AppConflictException("Booking này đã được tạo nội dung.");

            var heldSeats = await db.ShowtimeSeats
                .Include(x => x.Seat)
                .Where(x =>
                    x.ShowtimeId == booking.ShowtimeId &&
                    x.BookingId == booking.BookingId &&
                    x.HeldByUserId == userId &&
                    x.Status == "Held" &&
                    x.HeldUntil > now)
                .ToListAsync(ct);

            if (heldSeats.Count == 0)
                throw new AppConflictException("Booking không còn ghế được giữ.");

            var requestedFoods = NormalizeItems(request.Foods);
            var requestedCombos = NormalizeItems(request.Combos);

            var foodIds = requestedFoods.Select(x => x.ItemId).ToArray();
            var foods = await db.FoodItems
                .Where(x => foodIds.Contains(x.FoodItemId) && x.IsActive)
                .ToDictionaryAsync(x => x.FoodItemId, ct);

            if (foods.Count != foodIds.Distinct().Count())
                throw new AppValidationException("Có món ăn không tồn tại hoặc đã ngừng bán.");

            var comboIds = requestedCombos.Select(x => x.ItemId).ToArray();
            var combos = await db.Combos
                .Where(x => comboIds.Contains(x.ComboId) && x.IsActive)
                .ToDictionaryAsync(x => x.ComboId, ct);

            if (combos.Count != comboIds.Distinct().Count())
                throw new AppValidationException("Có combo không tồn tại hoặc đã ngừng bán.");

            decimal subtotal = 0;

            foreach (var held in heldSeats)
            {
                var unitPrice = held.Seat.SeatType == "VIP"
                    ? booking.Showtime.BasePrice * booking.Showtime.VipMultiplier
                    : booking.Showtime.BasePrice;

                subtotal += unitPrice;

                db.BookingDetails.Add(new BookingDetail
                {
                    BookingId = booking.BookingId,
                    ShowtimeId = booking.ShowtimeId,
                    ShowtimeSeatId = held.ShowtimeSeatId,
                    Price = unitPrice
                });

                // DB consistency CHECK: Booked cần BookingId, không được còn HeldUntil.
                held.Status = "Booked";
                held.HeldUntil = null;
                held.HeldByUserId = null;
            }

            foreach (var item in requestedFoods)
            {
                var food = foods[item.ItemId];
                subtotal += food.Price * item.Quantity;

                db.BookingFoods.Add(new BookingFood
                {
                    BookingId = booking.BookingId,
                    FoodItemId = food.FoodItemId,
                    FoodName = food.Name,
                    Quantity = item.Quantity,
                    UnitPrice = food.Price
                });
            }

            foreach (var item in requestedCombos)
            {
                var combo = combos[item.ItemId];
                subtotal += combo.Price * item.Quantity;

                db.BookingCombos.Add(new BookingCombo
                {
                    BookingId = booking.BookingId,
                    ComboId = combo.ComboId,
                    ComboName = combo.Name,
                    Quantity = item.Quantity,
                    UnitPrice = combo.Price
                });
            }

            booking.SubtotalAmount = subtotal;
            booking.DiscountAmount = 0;
            booking.ExpiresAt = now.Add(HoldDuration);
            booking.UpdatedAt = now;

            try
            {
                await db.SaveChangesAsync(ct);
                await tx.CommitAsync(ct);
            }
            catch (DbUpdateConcurrencyException)
            {
                await tx.RollbackAsync(ct);
                throw new AppConflictException("Ghế vừa thay đổi trạng thái. Thử lại.");
            }

            return await GetMineAsync(userId, booking.BookingId, ct)
                   ?? throw new AppNotFoundException("Không tìm thấy booking vừa tạo.");
        }

        public async Task<PageResult<BookingDto>> ListMineAsync(
            int userId, int page, int pageSize, CancellationToken ct = default)
        {
            var query = BookingDetailsQuery().Where(x => x.UserId == userId);
            var total = await query.CountAsync(ct);
            var rows = await query.OrderByDescending(x => x.CreatedAt)
                .Skip((page - 1) * pageSize).Take(pageSize).ToListAsync(ct);

            return new PageResult<BookingDto>(page, pageSize, total, rows.Select(ToDto).ToArray());
        }

        public async Task<BookingDto?> GetMineAsync(
            int userId, int bookingId, CancellationToken ct = default)
        {
            var booking = await BookingDetailsQuery()
                .FirstOrDefaultAsync(x => x.UserId == userId &&
                                          x.BookingId == bookingId, ct);
            return booking is null ? null : ToDto(booking);
        }

        public async Task<bool> CancelMineAsync(
            int userId, int bookingId, CancellationToken ct = default)
        {
            await using var tx = await db.Database.BeginTransactionAsync(
                IsolationLevel.Serializable, ct);

            var booking = await db.Bookings.FirstOrDefaultAsync(
                x => x.BookingId == bookingId && x.UserId == userId, ct);

            if (booking is null) return false;
            if (booking.Status == "Cancelled" || booking.Status == "Expired") return true;
            if (booking.Status != "Pending")
                throw new AppConflictException("Chỉ hủy được booking Pending.");

            booking.Status = "Cancelled";
            booking.UpdatedAt = DateTime.UtcNow;
            booking.ExpiresAt = null;

            var seats = await db.ShowtimeSeats
                .Where(x => x.BookingId == bookingId &&
                            (x.Status == "Held" || x.Status == "Booked"))
                .ToListAsync(ct);

            ReleaseSeats(seats);

            var redemption = await db.PromotionRedemptions.FirstOrDefaultAsync(
                r => r.BookingId == bookingId && r.Status == "Reserved", ct);
            if (redemption is not null)
            {
                redemption.Status = "Released";
                redemption.ReleasedAt = DateTime.UtcNow;
            }

            try
            {
                await db.SaveChangesAsync(ct);
                await tx.CommitAsync(ct);
                return true;
            }
            catch (DbUpdateConcurrencyException)
            {
                await tx.RollbackAsync(ct);
                throw new AppConflictException("Booking vừa được cập nhật. Tải lại rồi thử lại.");
            }
        }

        public async Task<PageResult<BookingDto>> AdminListAsync(
            AdminBookingFilter filter, CancellationToken ct = default)
        {
            var query = BookingDetailsQuery();

            if (!string.IsNullOrWhiteSpace(filter.Status))
                query = query.Where(x => x.Status == filter.Status);

            if (filter.FromDate.HasValue)
                query = query.Where(x => x.Showtime.ShowDate >= filter.FromDate.Value);

            if (filter.ToDate.HasValue)
                query = query.Where(x => x.Showtime.ShowDate <= filter.ToDate.Value);

            if (filter.CinemaId.HasValue)
                query = query.Where(x => x.Showtime.Room.CinemaId == filter.CinemaId.Value);

            var total = await query.CountAsync(ct);
            var rows = await query.OrderByDescending(x => x.CreatedAt)
                .Skip((filter.Page - 1) * filter.PageSize)
                .Take(filter.PageSize)
                .ToListAsync(ct);

            return new PageResult<BookingDto>(
                filter.Page, filter.PageSize, total, rows.Select(ToDto).ToArray());
        }

        public async Task<BookingDto?> AdminGetAsync(
            int bookingId, CancellationToken ct = default)
        {
            var booking = await BookingDetailsQuery()
                .FirstOrDefaultAsync(x => x.BookingId == bookingId, ct);

            return booking is null ? null : ToDto(booking);
        }

        public async Task<int> ExpirePendingAsync(
            DateTime nowUtc, CancellationToken ct = default)
        {
            await using var tx = await db.Database.BeginTransactionAsync(ct);
            var count = await ExpirePendingCoreAsync(nowUtc, ct);
            await tx.CommitAsync(ct);
            return count;
        }

        private async Task<int> ExpirePendingCoreAsync(DateTime nowUtc, CancellationToken ct)
        {
            var expired = await db.Bookings
                .Where(x => x.Status == "Pending" && x.ExpiresAt <= nowUtc)
                .ToListAsync(ct);

            if (expired.Count == 0)
            {
                // Cũng dọn hold đã hết hạn; mỗi Held phải có BookingId theo CHECK.
                var orphanExpiredHolds = await db.ShowtimeSeats
                    .Where(x => x.Status == "Held" && x.HeldUntil <= nowUtc)
                    .ToListAsync(ct);
                ReleaseSeats(orphanExpiredHolds);
                await db.SaveChangesAsync(ct);
                return 0;
            }

            var ids = expired.Select(x => x.BookingId).ToArray();

            var redemptions = await db.PromotionRedemptions
                .Where(r => ids.Contains(r.BookingId) && r.Status == "Reserved").ToListAsync(ct);
            foreach (var redemption in redemptions)
            {
                redemption.Status = "Released";
                redemption.ReleasedAt = nowUtc;
            }

            foreach (var booking in expired)
            {
                booking.Status = "Expired";
                booking.UpdatedAt = nowUtc;
                booking.ExpiresAt = null;
            }

            var seats = await db.ShowtimeSeats
                .Where(x => ids.Contains(x.BookingId ?? 0) &&
                            (x.Status == "Held" || x.Status == "Booked"))
                .ToListAsync(ct);

            ReleaseSeats(seats);

            // Giải phóng hold hết hạn chưa thuộc các booking vừa hết hạn.
            var expiredHolds = await db.ShowtimeSeats
                .Where(x => x.Status == "Held" && x.HeldUntil <= nowUtc)
                .ToListAsync(ct);
            ReleaseSeats(expiredHolds);

            await db.SaveChangesAsync(ct);
            return expired.Count;
        }

        private IQueryable<Booking> BookingDetailsQuery() =>
            db.Bookings.AsNoTracking()
                .Include(x => x.Showtime).ThenInclude(x => x.Movie)
                .Include(x => x.Showtime).ThenInclude(x => x.Room).ThenInclude(x => x.Cinema)
                .Include(x => x.BookingDetails).ThenInclude(x => x.ShowtimeSeat).ThenInclude(x => x.Seat)
                .Include(x => x.BookingFoods)
                .Include(x => x.BookingCombos);

        private static IReadOnlyList<BookingItemRequest> NormalizeItems(
            IReadOnlyCollection<BookingItemRequest>? items)
        {
            var values = items ?? Array.Empty<BookingItemRequest>();

            if (values.Any(x => x.ItemId <= 0 || x.Quantity <= 0) ||
                values.Select(x => x.ItemId).Distinct().Count() != values.Count)
            {
                throw new AppValidationException(
                    "Danh sách món/combo không hợp lệ hoặc bị lặp ItemId.");
            }

            return values.ToArray();
        }

        private static void ReleaseSeats(IEnumerable<ShowtimeSeat> seats)
        {
            foreach (var seat in seats)
            {
                seat.Status = "Available";
                seat.BookingId = null;
                seat.HeldByUserId = null;
                seat.HeldUntil = null;
            }
        }

        private static string NewBookingCode() =>
            $"CX{DateTime.UtcNow:yyMMddHHmm}{Guid.NewGuid():N}"[..28];

        private static BookingDto ToDto(Booking x) =>
            new(
                x.BookingId,
                x.BookingCode,
                x.UserId,
                x.ShowtimeId,
                x.Showtime.Movie.Title,
                x.Showtime.Room.Cinema.Name,
                x.Showtime.Room.RoomName,
                x.Showtime.ShowDate,
                x.Showtime.StartTime,
                x.Status,
                x.SubtotalAmount,
                x.DiscountAmount,
                x.TotalAmount,
                x.ExpiresAt,
                x.CreatedAt,
                x.BookingDetails.Select(d => new BookingSeatDto(
                    d.ShowtimeSeat.SeatId,
                    d.ShowtimeSeat.Seat.SeatRow,
                    d.ShowtimeSeat.Seat.SeatNumber,
                    d.ShowtimeSeat.Seat.SeatType,
                    d.Price)).ToArray(),
                x.BookingFoods.Select(f => new BookingProductDto(
                    f.FoodItemId, f.FoodName, f.Quantity, f.UnitPrice,
                    f.UnitPrice * f.Quantity)).ToArray(),
                x.BookingCombos.Select(c => new BookingProductDto(
                    c.ComboId, c.ComboName, c.Quantity, c.UnitPrice,
                    c.UnitPrice * c.Quantity)).ToArray());
}
