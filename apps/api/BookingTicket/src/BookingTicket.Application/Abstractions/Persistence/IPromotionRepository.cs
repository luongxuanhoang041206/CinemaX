using BookingTicket.Application.Features.Admin.Promotions;
using BookingTicket.Application.Features.Client.Promotions;
using System;
using System.Collections.Generic;
using System.Text;

namespace BookingTicket.Application.Abstractions.Persistence
{
    public interface IPromotionRepository
    {
        Task<PromotionPage> AdminListAsync(PromotionFilter filter, CancellationToken ct);
        Task<PromotionSummary> AdminSummaryAsync(CancellationToken ct);
        Task<PromotionDetail?> AdminGetAsync(int id, CancellationToken ct);
        Task<int> AdminCreateAsync(PromotionUpsertRequest request, CancellationToken ct);
        Task<bool> AdminUpdateAsync(int id, PromotionUpsertRequest request, CancellationToken ct);
        Task<bool> AdminToggleAsync(int id, CancellationToken ct);
        Task<bool> AdminDeleteAsync(int id, CancellationToken ct);

        Task<IReadOnlyList<AvailablePromotion>> GetAvailableAsync(CancellationToken ct);
        Task<PromotionPreviewResponse> PreviewAsync(
            PromotionPreviewRequest request, CancellationToken ct);

        Task ApplyToBookingAsync(
            int userId, int bookingId, ApplyPromotionRequest request, CancellationToken ct);
    }
}
