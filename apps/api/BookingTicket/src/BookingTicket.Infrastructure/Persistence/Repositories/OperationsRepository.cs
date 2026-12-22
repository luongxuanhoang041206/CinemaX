using System.Text.Json;
using BookingTicket.Application.Abstractions.Persistence;
using BookingTicket.Application.Features.Admin.Dashboard;
using BookingTicket.Application.Features.Shared.Common;
using BookingTicket.Domain.Exceptions;
using BookingTicket.Infrastructure.Entities.Scaffolded;
using Microsoft.EntityFrameworkCore;
using ScaffoldedDbContext = BookingTicket.Infrastructure.Persistence.Scaffolded.AppDbContext;

namespace BookingTicket.Infrastructure.Persistence.Repositories;

public sealed class OperationsRepository(ScaffoldedDbContext db) : IOperationsRepository
{
    private IQueryable<Payment> PaymentQuery(string? method, DateOnly? from, DateOnly? to)
    {
        var q = db.Payments.AsNoTracking().AsQueryable();
        if (!string.IsNullOrWhiteSpace(method)) q = q.Where(p => p.Method == method);
        if (from.HasValue)
        {
            var start = from.Value.ToDateTime(TimeOnly.MinValue).AddHours(-7);
            q = q.Where(p => p.CreatedAt >= start);
        }
        if (to.HasValue)
        {
            var end = to.Value.AddDays(1).ToDateTime(TimeOnly.MinValue).AddHours(-7);
            q = q.Where(p => p.CreatedAt < end);
        }
        return q;
    }

    private static IQueryable<AdminPaymentItem> PaymentItems(IQueryable<Payment> q) =>
        q.Select(p => new AdminPaymentItem(p.PaymentId, p.BookingId, p.Booking.BookingCode,
            p.Booking.User.FullName, p.Booking.User.Email, p.Booking.Showtime.Movie.Title,
            p.Booking.Showtime.Room.Cinema.Name, p.Booking.Status, p.Method, p.TransactionCode, p.Amount, p.Status,
            p.CreatedAt, p.PaidAt, p.Booking.BookingDetails.Select(d =>
                d.ShowtimeSeat.Seat.SeatRow + d.ShowtimeSeat.Seat.SeatNumber.ToString()).ToList()));

    public async Task<AdminPaymentPage> PaymentsAsync(string? keyword, string? status, string? method,
        DateOnly? from, DateOnly? to, int page, int size, CancellationToken ct)
    {
        var q = PaymentQuery(method, from, to);
        if (!string.IsNullOrWhiteSpace(status)) q = q.Where(p => p.Status == status);
        if (!string.IsNullOrWhiteSpace(keyword))
            q = q.Where(p => (p.TransactionCode != null && p.TransactionCode.Contains(keyword)) ||
                (p.Booking.BookingCode != null && p.Booking.BookingCode.Contains(keyword)) ||
                p.Booking.User.FullName.Contains(keyword) || p.Booking.User.Email.Contains(keyword));
        var total = await q.CountAsync(ct);
        var items = await PaymentItems(q.OrderByDescending(p => p.PaymentId).Skip((page - 1) * size).Take(size)).ToListAsync(ct);
        return new(items, total, (int)Math.Ceiling(total / (double)size));
    }

    public async Task<AdminPaymentSummary> PaymentSummaryAsync(string? method, DateOnly? from, DateOnly? to, CancellationToken ct)
    {
        var q = PaymentQuery(method, from, to);
        return new(await q.CountAsync(ct), await q.Where(p => p.Status == "Success").SumAsync(p => (decimal?)p.Amount, ct) ?? 0,
            await q.CountAsync(p => p.Status == "Pending", ct), await q.CountAsync(p => p.Status == "Failed", ct));
    }

    public Task<AdminPaymentItem?> PaymentAsync(int id, CancellationToken ct) =>
        PaymentItems(db.Payments.AsNoTracking().Where(p => p.PaymentId == id)).SingleOrDefaultAsync(ct);

    public async Task<PageResult<UserItem>> UsersAsync(string? keyword, int page, int size, CancellationToken ct)
    {
        var q = db.Users.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(keyword))
            q = q.Where(u => u.FullName.Contains(keyword) || u.Email.Contains(keyword));
        var total = await q.CountAsync(ct);
        var items = await q.OrderByDescending(u => u.UserId).Skip((page - 1) * size).Take(size)
            .Select(u => new UserItem(u.UserId, u.FullName, u.Email, u.Phone, u.Role, u.IsActive, u.CreatedAt))
            .ToListAsync(ct);
        return new(page, size, total, items);
    }

    public async Task<PageResult<AuditItem>> AuditAsync(string? type, int page, int size, CancellationToken ct)
    {
        var q = db.AuditLogs.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(type)) q = q.Where(a => a.EntityType == type);
        var total = await q.CountAsync(ct);
        var items = await q.OrderByDescending(a => a.AuditLogId).Skip((page - 1) * size).Take(size)
            .Select(a => new AuditItem(a.AuditLogId, a.UserId, a.Action, a.EntityType,
                a.EntityId, a.Details, a.Status, a.CreatedAt)).ToListAsync(ct);
        return new(page, size, total, items);
    }

    public async Task<DashboardResult> DashboardAsync(DateOnly from, DateOnly to, CancellationToken ct)
    {
        if (to < from || to.DayNumber - from.DayNumber > 366)
            throw new AppValidationException("Khoảng thời gian không hợp lệ.");
        var start = from.ToDateTime(TimeOnly.MinValue).AddHours(-7);
        var end = to.AddDays(1).ToDateTime(TimeOnly.MinValue).AddHours(-7);
        var q = db.Payments.AsNoTracking().Where(p => p.Status == "Success" &&
            p.PaidAt >= start && p.PaidAt < end && p.Booking.Status == "Confirmed");
        var rows = await q.Select(p => new {
            PaidAt = p.PaidAt!.Value, p.Amount, Tickets = p.Booking.BookingDetails.Count(),
            p.Booking.Showtime.MovieId, Movie = p.Booking.Showtime.Movie.Title,
            p.Booking.Showtime.Room.CinemaId, Cinema = p.Booking.Showtime.Room.Cinema.Name
        }).ToListAsync(ct);
        var days = rows.GroupBy(p => DateOnly.FromDateTime(p.PaidAt.AddHours(7))).OrderBy(g => g.Key)
            .Select(g => new RevenueDay(g.Key, g.Sum(p => p.Amount), g.Sum(p => p.Tickets))).ToArray();
        var movies = rows.GroupBy(p => new { p.MovieId, p.Movie })
            .Select(g => new RevenueGroup(g.Key.MovieId, g.Key.Movie, g.Sum(p => p.Amount), g.Sum(p => p.Tickets))).ToArray();
        var cinemas = rows.GroupBy(p => new { p.CinemaId, p.Cinema })
            .Select(g => new RevenueGroup(g.Key.CinemaId, g.Key.Cinema, g.Sum(p => p.Amount), g.Sum(p => p.Tickets))).ToArray();
        return new(rows.Sum(p => p.Amount), rows.Sum(p => p.Tickets), rows.Count, days, movies, cinemas);
    }

    public async Task<IReadOnlyList<SettingItem>> SettingsAsync(CancellationToken ct) =>
        await db.SystemSettings.AsNoTracking().Where(s => s.SettingKey == "cinema.displayName" ||
            s.SettingKey == "cinema.supportEmail" || s.SettingKey == "cinema.supportPhone").OrderBy(s => s.SettingKey)
            .Select(s => new SettingItem(s.SettingId, s.SettingKey, s.SettingValue, s.Description, s.UpdatedAt)).ToListAsync(ct);

    public async Task<SettingItem> SaveSettingAsync(string key, SettingRequest r, int userId, CancellationToken ct)
    {
        if (key is not ("cinema.displayName" or "cinema.supportEmail" or "cinema.supportPhone") ||
            string.IsNullOrWhiteSpace(r.Value) || r.Value.Length > 1000 || (r.Description?.Length ?? 0) > 255)
            throw new AppValidationException("Thiết lập không hợp lệ.");
        var s = await db.SystemSettings.SingleOrDefaultAsync(x => x.SettingKey == key, ct);
        if (s is null) { s = new SystemSetting { SettingKey = key }; db.SystemSettings.Add(s); }
        s.SettingValue = r.Value;
        s.Description = r.Description;
        s.UpdatedByUserId = userId;
        s.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);
        return new(s.SettingId, s.SettingKey, s.SettingValue, s.Description, s.UpdatedAt);
    }

    public async Task<IReadOnlyList<ContentItem>> ContentsAsync(CancellationToken ct) =>
        await db.WebsiteContents.AsNoTracking().OrderBy(c => c.ContentKey)
            .Select(c => new ContentItem(c.ContentId, c.ContentKey, c.DraftJson, c.PublishedJson, c.UpdatedAt, c.PublishedAt))
            .ToListAsync(ct);

    public Task<string?> PublishedContentAsync(string key, CancellationToken ct) =>
        db.WebsiteContents.AsNoTracking().Where(c => c.ContentKey == key).Select(c => c.PublishedJson).SingleOrDefaultAsync(ct);

    public async Task<ContentItem> SaveContentAsync(string key, ContentRequest r, int userId, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(key) || key.Length > 50 || string.IsNullOrWhiteSpace(r.Json))
            throw new AppValidationException("Nội dung không hợp lệ.");
        try { using var document = JsonDocument.Parse(r.Json); }
        catch (JsonException) { throw new AppValidationException("JSON không hợp lệ."); }
        var c = await db.WebsiteContents.SingleOrDefaultAsync(x => x.ContentKey == key, ct);
        if (c is null) { c = new WebsiteContent { ContentKey = key }; db.WebsiteContents.Add(c); }
        c.DraftJson = r.Json;
        c.UpdatedAt = DateTime.UtcNow;
        c.UpdatedByUserId = userId;
        await db.SaveChangesAsync(ct);
        return ToItem(c);
    }

    public async Task<ContentItem> PublishAsync(string key, int userId, CancellationToken ct)
    {
        var c = await db.WebsiteContents.SingleOrDefaultAsync(x => x.ContentKey == key, ct)
            ?? throw new AppNotFoundException("Không tìm thấy nội dung.");
        c.PublishedJson = c.DraftJson;
        c.PublishedAt = c.UpdatedAt = DateTime.UtcNow;
        c.UpdatedByUserId = userId;
        await db.SaveChangesAsync(ct);
        return ToItem(c);
    }

    private static ContentItem ToItem(WebsiteContent c) =>
        new(c.ContentId, c.ContentKey, c.DraftJson, c.PublishedJson, c.UpdatedAt, c.PublishedAt);
}
