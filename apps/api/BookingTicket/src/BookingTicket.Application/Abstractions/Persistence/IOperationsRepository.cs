using BookingTicket.Application.Features.Admin.Dashboard;
using BookingTicket.Application.Features.Shared.Common;

namespace BookingTicket.Application.Abstractions.Persistence;

public interface IOperationsRepository
{
    Task<PageResult<UserItem>> UsersAsync(string? keyword, int page, int size, CancellationToken ct);
    Task<PageResult<AuditItem>> AuditAsync(string? entityType, int page, int size, CancellationToken ct);
    Task<DashboardResult> DashboardAsync(DateOnly from, DateOnly to, CancellationToken ct);
    Task<IReadOnlyList<SettingItem>> SettingsAsync(CancellationToken ct);
    Task<SettingItem> SaveSettingAsync(string key, SettingRequest request, int userId, CancellationToken ct);
    Task<IReadOnlyList<ContentItem>> ContentsAsync(CancellationToken ct);
    Task<string?> PublishedContentAsync(string key, CancellationToken ct);
    Task<ContentItem> SaveContentAsync(string key, ContentRequest request, int userId, CancellationToken ct);
    Task<ContentItem> PublishAsync(string key, int userId, CancellationToken ct);
    Task<AdminPaymentPage> PaymentsAsync(string? keyword, string? status, string? method, DateOnly? from, DateOnly? to, int page, int size, CancellationToken ct);
    Task<AdminPaymentSummary> PaymentSummaryAsync(string? method, DateOnly? from, DateOnly? to, CancellationToken ct);
    Task<AdminPaymentItem?> PaymentAsync(int id, CancellationToken ct);
}
