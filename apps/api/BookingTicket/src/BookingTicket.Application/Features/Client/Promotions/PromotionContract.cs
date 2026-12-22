using System;
using System.Collections.Generic;
using System.Text;

namespace BookingTicket.Application.Features.Client.Promotions
{
    public sealed record PromotionPreviewRequest(
        string Code,
        decimal TicketsAmount,
        decimal FoodsAmount,
        decimal CombosAmount);

    public sealed record PromotionPreviewResponse(
        string Code,
        string DiscountType,
        decimal DiscountValue,
        string PromotionScope,
        decimal EligibleAmount,
        decimal DiscountAmount,
        decimal TotalAmount);

    public sealed record ApplyPromotionRequest(string Code);

    public sealed record AvailablePromotion(
        string Code,
        string? Description,
        string DiscountType,
        decimal DiscountValue,
        string PromotionScope,
        decimal MinOrderAmount,
        decimal? MaxDiscountAmount,
        DateOnly StartDate,
        DateOnly EndDate);
}
