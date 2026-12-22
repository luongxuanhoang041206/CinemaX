namespace BookingTicket.Application.Features.Admin.Dashboard;

public sealed record UserItem(int Id, string FullName, string Email, string? Phone, string Role, bool IsActive, DateTime CreatedAt);
public sealed record AuditItem(long Id, int? UserId, string Action, string? EntityType, string? EntityId, string? Details, string Status, DateTime CreatedAt);
public sealed record SettingItem(int Id, string Key, string Value, string? Description, DateTime UpdatedAt);
public sealed record SettingRequest(string Value, string? Description);
public sealed record ContentItem(int Id, string Key, string DraftJson, string? PublishedJson, DateTime UpdatedAt, DateTime? PublishedAt);
public sealed record ContentRequest(string Json);
public sealed record RevenueGroup(int Id, string Name, decimal Revenue, int Tickets);
public sealed record RevenueDay(DateOnly Date, decimal Revenue, int Tickets);
public sealed record DashboardResult(decimal Revenue, int Tickets, int Bookings, IReadOnlyList<RevenueDay> Days,
    IReadOnlyList<RevenueGroup> Movies, IReadOnlyList<RevenueGroup> Cinemas);
public sealed record AdminPaymentItem(int Id, int BookingId, string? BookingCode, string CustomerName,
    string CustomerEmail, string MovieTitle, string CinemaName, string BookingStatus, string Method, string? TransactionCode,
    decimal Amount, string Status, DateTime CreatedAt, DateTime? PaidAt, IReadOnlyList<string> Seats);
public sealed record AdminPaymentPage(IReadOnlyList<AdminPaymentItem> Data, int TotalItems, int TotalPages);
public sealed record AdminPaymentSummary(int Total, decimal TotalRevenue, int Pending, int Failed);
