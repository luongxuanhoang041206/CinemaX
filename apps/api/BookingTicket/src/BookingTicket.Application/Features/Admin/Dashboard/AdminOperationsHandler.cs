using BookingTicket.Application.Abstractions.Persistence;

namespace BookingTicket.Application.Features.Admin.Dashboard;

public sealed class AdminOperationsHandler(IOperationsRepository repository)
{
    public Task<BookingTicket.Application.Features.Shared.Common.PageResult<UserItem>> UsersAsync(string? keyword, int page, int size, CancellationToken ct) =>
        repository.UsersAsync(keyword, Math.Max(1, page), Math.Clamp(size, 1, 100), ct);
    public Task<BookingTicket.Application.Features.Shared.Common.PageResult<AuditItem>> AuditAsync(string? type, int page, int size, CancellationToken ct) =>
        repository.AuditAsync(type, Math.Max(1, page), Math.Clamp(size, 1, 100), ct);
    public Task<DashboardResult> DashboardAsync(DateOnly from, DateOnly to, CancellationToken ct) =>
        repository.DashboardAsync(from, to, ct);
    public Task<IReadOnlyList<SettingItem>> SettingsAsync(CancellationToken ct) => repository.SettingsAsync(ct);
    public Task<SettingItem> SaveSettingAsync(string key, SettingRequest request, int id, CancellationToken ct) =>
        repository.SaveSettingAsync(key, request, id, ct);
    public Task<IReadOnlyList<ContentItem>> ContentsAsync(CancellationToken ct) => repository.ContentsAsync(ct);
    public Task<string?> PublishedContentAsync(string key, CancellationToken ct) => repository.PublishedContentAsync(key, ct);
    public Task<ContentItem> SaveContentAsync(string key, ContentRequest request, int id, CancellationToken ct) =>
        repository.SaveContentAsync(key, request, id, ct);
    public Task<ContentItem> PublishAsync(string key, int id, CancellationToken ct) => repository.PublishAsync(key, id, ct);
    public Task<AdminPaymentPage> PaymentsAsync(string? keyword, string? status, string? method, DateOnly? from, DateOnly? to, int page, int size, CancellationToken ct) =>
        repository.PaymentsAsync(keyword, status, method, from, to, Math.Max(1, page), Math.Clamp(size, 1, 100), ct);
    public Task<AdminPaymentSummary> PaymentSummaryAsync(string? method, DateOnly? from, DateOnly? to, CancellationToken ct) =>
        repository.PaymentSummaryAsync(method, from, to, ct);
    public Task<AdminPaymentItem?> PaymentAsync(int id, CancellationToken ct) => repository.PaymentAsync(id, ct);
}
