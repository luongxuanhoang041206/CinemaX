using System.Data;
using System.Text.RegularExpressions;
using BookingTicket.Application.Abstractions.Persistence;
using BookingTicket.Application.Features.Admin.Promotions;
using BookingTicket.Application.Features.Client.Promotions;
using BookingTicket.Domain.Exceptions;
using BookingTicket.Infrastructure.Entities.Scaffolded;
using Microsoft.EntityFrameworkCore;
using ScaffoldedDbContext = BookingTicket.Infrastructure.Persistence.Scaffolded.AppDbContext;

namespace BookingTicket.Infrastructure.Persistence.Repositories;

public sealed class PromotionRepository(ScaffoldedDbContext db) : IPromotionRepository
{
    private static DateOnly Today() => DateOnly.FromDateTime(DateTime.UtcNow.AddHours(7));
    private static string Code(string? code) => (code ?? "").Trim().ToUpperInvariant();

    private static void Validate(PromotionUpsertRequest r)
    {
        if (!Regex.IsMatch(Code(r.Code), @"^[A-Z0-9_]{1,30}$") ||
            r.DiscountType is not ("percent" or "fixed") ||
            r.PromotionScope is not ("all" or "tickets" or "foods" or "combos") ||
            r.DiscountValue <= 0 || (r.DiscountType == "percent" && r.DiscountValue > 100) ||
            r.MinOrderAmount < 0 || r.MaxDiscountAmount is <= 0 ||
            r.UsageLimit is <= 0 || r.UsageLimitPerUser is <= 0 ||
            r.EndDate < r.StartDate || (r.Description?.Length ?? 0) > 255)
            throw new AppValidationException("Thông tin khuyến mãi không hợp lệ.");
    }

    private static void Assign(Promotion p, PromotionUpsertRequest r)
    {
        p.Code = Code(r.Code);
        p.Description = r.Description?.Trim();
        p.DiscountType = r.DiscountType;
        p.DiscountValue = r.DiscountValue;
        p.PromotionScope = r.PromotionScope;
        p.MinOrderAmount = r.MinOrderAmount;
        p.MaxDiscountAmount = r.MaxDiscountAmount;
        p.UsageLimit = r.UsageLimit;
        p.UsageLimitPerUser = r.UsageLimitPerUser;
        p.StartDate = r.StartDate;
        p.EndDate = r.EndDate;
        p.IsActive = r.Status;
    }

    public async Task<PromotionPage> AdminListAsync(PromotionFilter f, CancellationToken ct)
    {
        var q = db.Promotions.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(f.Keyword))
        {
            var keyword = f.Keyword.Trim();
            q = q.Where(p => p.Code.Contains(keyword) || (p.Description != null && p.Description.Contains(keyword)));
        }
        if (f.Status.HasValue) q = q.Where(p => p.IsActive == f.Status.Value);
        if (!string.IsNullOrEmpty(f.DiscountType)) q = q.Where(p => p.DiscountType == f.DiscountType);
        if (!string.IsNullOrEmpty(f.PromotionScope)) q = q.Where(p => p.PromotionScope == f.PromotionScope);
        var total = await q.CountAsync(ct);
        var page = Math.Max(1, f.Page);
        var size = Math.Clamp(f.PageSize, 1, 100);
        var rows = await q.OrderByDescending(p => p.PromotionId)
            .Skip((page - 1) * size).Take(size)
            .Select(p => new PromotionListItem(p.PromotionId, p.Code, p.Description,
                p.DiscountType, p.DiscountValue, p.PromotionScope, p.MinOrderAmount,
                p.MaxDiscountAmount, p.UsageLimit,
                p.PromotionRedemptions.Count(r => r.Status == "Redeemed"),
                p.UsageLimitPerUser, p.StartDate, p.EndDate, p.IsActive))
            .ToListAsync(ct);
        return new(rows, total, (int)Math.Ceiling(total / (double)size));
    }

    public async Task<PromotionSummary> AdminSummaryAsync(CancellationToken ct)
    {
        var today = Today();
        return new(
            await db.Promotions.CountAsync(ct),
            await db.Promotions.CountAsync(p => p.IsActive && p.StartDate <= today && p.EndDate >= today, ct),
            await db.Promotions.CountAsync(p => p.IsActive && p.StartDate > today, ct),
            await db.Promotions.CountAsync(p => p.EndDate < today, ct),
            await db.PromotionRedemptions.CountAsync(r => r.Status == "Redeemed", ct),
            await db.PromotionRedemptions.Where(r => r.Status == "Redeemed")
                .SumAsync(r => (decimal?)r.DiscountAmount, ct) ?? 0);
    }

    public async Task<PromotionDetail?> AdminGetAsync(int id, CancellationToken ct)
    {
        var p = await db.Promotions.AsNoTracking().Include(x => x.PromotionRedemptions).ThenInclude(r => r.User)
            .Include(x => x.PromotionRedemptions).ThenInclude(r => r.Booking)
            .SingleOrDefaultAsync(x => x.PromotionId == id, ct);
        if (p is null) return null;
        var used = p.PromotionRedemptions.Count(r => r.Status == "Redeemed");
        var held = p.PromotionRedemptions.Count(r => r.Status == "Reserved");
        var item = new PromotionListItem(p.PromotionId, p.Code, p.Description, p.DiscountType,
            p.DiscountValue, p.PromotionScope, p.MinOrderAmount, p.MaxDiscountAmount, p.UsageLimit,
            used, p.UsageLimitPerUser, p.StartDate, p.EndDate, p.IsActive);
        return new(item, used, held, p.UsageLimit.HasValue ? Math.Max(0, p.UsageLimit.Value - used - held) : null,
            p.PromotionRedemptions.Where(r => r.Status == "Redeemed").Sum(r => r.DiscountAmount),
            p.PromotionRedemptions.OrderByDescending(r => r.ReservedAt).Select(r =>
                new PromotionHistoryItem(r.RedemptionId, r.Booking.BookingCode, r.User.FullName,
                    r.User.Email, r.Status, r.DiscountAmount, r.ReservedAt, r.RedeemedAt, r.ReleasedAt)).ToArray());
    }

    public async Task<int> AdminCreateAsync(PromotionUpsertRequest request, CancellationToken ct)
    {
        Validate(request);
        var code = Code(request.Code);
        if (await db.Promotions.AnyAsync(p => p.Code == code, ct))
            throw new AppConflictException("Mã khuyến mãi đã tồn tại.");
        var p = new Promotion { CreatedAt = DateTime.UtcNow };
        Assign(p, request);
        db.Promotions.Add(p);
        await db.SaveChangesAsync(ct);
        return p.PromotionId;
    }

    public async Task<bool> AdminUpdateAsync(int id, PromotionUpsertRequest request, CancellationToken ct)
    {
        Validate(request);
        var p = await db.Promotions.FindAsync(new object[] { id }, ct);
        if (p is null) return false;
        var code = Code(request.Code);
        if (await db.Promotions.AnyAsync(x => x.Code == code && x.PromotionId != id, ct))
            throw new AppConflictException("Mã khuyến mãi đã tồn tại.");
        Assign(p, request);
        p.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);
        return true;
    }

    public async Task<bool> AdminToggleAsync(int id, CancellationToken ct)
    {
        var p = await db.Promotions.FindAsync(new object[] { id }, ct);
        if (p is null) return false;
        p.IsActive = !p.IsActive;
        p.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);
        return true;
    }

    public async Task<bool> AdminDeleteAsync(int id, CancellationToken ct)
    {
        var p = await db.Promotions.FindAsync(new object[] { id }, ct);
        if (p is null) return false;
        if (await db.PromotionRedemptions.AnyAsync(r => r.PromotionId == id, ct))
        {
            p.IsActive = false;
            p.UpdatedAt = DateTime.UtcNow;
        }
        else db.Promotions.Remove(p);
        await db.SaveChangesAsync(ct);
        return true;
    }

    public async Task<IReadOnlyList<AvailablePromotion>> GetAvailableAsync(CancellationToken ct)
    {
        var today = Today();
        return await db.Promotions.AsNoTracking()
            .Where(p => p.IsActive && p.StartDate <= today && p.EndDate >= today &&
                (!p.UsageLimit.HasValue ||
                 p.PromotionRedemptions.Count(r => r.Status == "Reserved" || r.Status == "Redeemed") < p.UsageLimit.Value))
            .OrderBy(p => p.Code)
            .Select(p => new AvailablePromotion(p.Code, p.Description, p.DiscountType,
                p.DiscountValue, p.PromotionScope, p.MinOrderAmount, p.MaxDiscountAmount, p.StartDate, p.EndDate))
            .ToListAsync(ct);
    }

    private async Task<Promotion> FindActiveAsync(string code, CancellationToken ct)
    {
        var p = await db.Promotions.SingleOrDefaultAsync(x => x.Code == Code(code), ct);
        var today = Today();
        if (p is null || !p.IsActive || p.StartDate > today || p.EndDate < today)
            throw new AppValidationException("Mã khuyến mãi không tồn tại hoặc hết hiệu lực.");
        return p;
    }

    private static PromotionPreviewResponse Calculate(Promotion p, decimal tickets, decimal foods, decimal combos)
    {
        if (tickets < 0 || foods < 0 || combos < 0)
            throw new AppValidationException("Số tiền không hợp lệ.");
        var total = tickets + foods + combos;
        if (total < p.MinOrderAmount)
            throw new AppValidationException("Đơn chưa đạt giá trị tối thiểu.");
        var eligible = p.PromotionScope switch
        {
            "tickets" => tickets,
            "foods" => foods,
            "combos" => combos,
            "all" => total,
            _ => throw new AppValidationException("Phạm vi khuyến mãi không hợp lệ.")
        };
        if (eligible <= 0) throw new AppValidationException("Đơn không có sản phẩm phù hợp.");
        var discount = p.DiscountType == "percent" ? eligible * p.DiscountValue / 100m : p.DiscountValue;
        if (p.MaxDiscountAmount.HasValue) discount = Math.Min(discount, p.MaxDiscountAmount.Value);
        discount = Math.Min(eligible, Math.Round(discount, 2, MidpointRounding.AwayFromZero));
        return new(p.Code, p.DiscountType, p.DiscountValue, p.PromotionScope, eligible, discount, total - discount);
    }

    public async Task<PromotionPreviewResponse> PreviewAsync(PromotionPreviewRequest request, CancellationToken ct)
    {
        var p = await FindActiveAsync(request.Code, ct);
        if (p.UsageLimit.HasValue && await db.PromotionRedemptions.CountAsync(r =>
            r.PromotionId == p.PromotionId && (r.Status == "Reserved" || r.Status == "Redeemed"), ct) >= p.UsageLimit.Value)
            throw new AppConflictException("Mã đã hết lượt.");
        return Calculate(p, request.TicketsAmount, request.FoodsAmount, request.CombosAmount);
    }

    public async Task ApplyToBookingAsync(int userId, int bookingId, ApplyPromotionRequest request, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var booking = await db.Bookings.Include(b => b.BookingDetails).Include(b => b.BookingFoods)
            .Include(b => b.BookingCombos).Include(b => b.Payment).Include(b => b.PromotionRedemption)
            .SingleOrDefaultAsync(b => b.BookingId == bookingId && b.UserId == userId, ct);
        if (booking is null) throw new AppNotFoundException("Không tìm thấy booking.");
        if (booking.Status != "Pending" || booking.ExpiresAt <= DateTime.UtcNow ||
            booking.Payment is not null || !booking.BookingDetails.Any())
            throw new AppConflictException("Booking không còn nhận mã khuyến mãi.");
        var p = await FindActiveAsync(request.Code, ct);
        var existing = booking.PromotionRedemption;
        if (existing is { Status: "Reserved" } && existing.PromotionId == p.PromotionId)
            return;
        if (existing is not null && existing.Status != "Released")
            throw new AppConflictException("Booking đã có mã khuyến mãi.");
        var usage = db.PromotionRedemptions.Where(r => r.PromotionId == p.PromotionId &&
            (r.Status == "Reserved" || r.Status == "Redeemed"));
        if ((p.UsageLimit.HasValue && await usage.CountAsync(ct) >= p.UsageLimit.Value) ||
            (p.UsageLimitPerUser.HasValue && await usage.CountAsync(r => r.UserId == userId, ct) >= p.UsageLimitPerUser.Value))
            throw new AppConflictException("Mã đã hết lượt sử dụng.");
        var result = Calculate(p, booking.BookingDetails.Sum(x => x.Price),
            booking.BookingFoods.Sum(x => x.UnitPrice * x.Quantity),
            booking.BookingCombos.Sum(x => x.UnitPrice * x.Quantity));
        var redemption = existing ?? new PromotionRedemption { BookingId = bookingId, UserId = userId };
        redemption.PromotionId = p.PromotionId;
        redemption.Status = "Reserved";
        redemption.DiscountType = p.DiscountType;
        redemption.DiscountValue = p.DiscountValue;
        redemption.PromotionScope = p.PromotionScope;
        redemption.EligibleAmount = result.EligibleAmount;
        redemption.DiscountAmount = result.DiscountAmount;
        redemption.ReservedAt = DateTime.UtcNow;
        redemption.ReleasedAt = null;
        redemption.RedeemedAt = null;
        if (existing is null) db.PromotionRedemptions.Add(redemption);
        booking.DiscountAmount = result.DiscountAmount;
        booking.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
    }
}
