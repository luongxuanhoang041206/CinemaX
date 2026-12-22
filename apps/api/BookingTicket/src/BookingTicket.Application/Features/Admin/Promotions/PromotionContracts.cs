using System;
using System.Collections.Generic;
using System.Text;

namespace BookingTicket.Application.Features.Admin.Promotions
{

    public sealed record PromotionUpsertRequest(
        string Code,
        string? Description,
        string DiscountType,       // percent | fixed
        decimal DiscountValue,
        string PromotionScope,     // all | tickets | foods | combos
        decimal MinOrderAmount,
        decimal? MaxDiscountAmount,
        int? UsageLimit,
        int? UsageLimitPerUser,
        DateOnly StartDate,
        DateOnly EndDate,
        bool Status);

    public sealed record PromotionFilter(
        string? Keyword,
        bool? Status,
        string? DiscountType,
        string? PromotionScope,
        int Page,
        int PageSize);

    public sealed record PromotionListItem(
        int Id,
        string Code,
        string? Description,
        string DiscountType,
        decimal DiscountValue,
        string PromotionScope,
        decimal MinOrderAmount,
        decimal? MaxDiscountAmount,
        int? UsageLimit,
        int UsedCount,
        int? UsageLimitPerUser,
        DateOnly StartDate,
        DateOnly EndDate,
        bool Status);

    public sealed record PromotionPage(
        IReadOnlyList<PromotionListItem> Data,
        int TotalItems,
        int TotalPages);

    public sealed record PromotionSummary(
        int Total,
        int Active,
        int Upcoming,
        int Expired,
        int TotalRedeemed,
        decimal TotalDiscountAmount);

    public sealed record PromotionDetail(
        PromotionListItem Promotion,
        int TotalUsed,
        int Held,
        int? RemainingUses,
        decimal TotalDiscountAmount,
        IReadOnlyList<PromotionHistoryItem> History);

    public sealed record PromotionHistoryItem(
        int RedemptionId, string? BookingCode, string UserName, string UserEmail,
        string Status, decimal DiscountAmount, DateTime ReservedAt,
        DateTime? RedeemedAt, DateTime? ReleasedAt);
}
