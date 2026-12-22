using System;
using System.Collections.Generic;
using System.Text;
using BookingTicket.Application.Abstractions.Persistence;
namespace BookingTicket.Application.Features.Client.Promotions
{
    public sealed class ClientPromotionHandler(IPromotionRepository repository)
    {
        public Task<IReadOnlyList<AvailablePromotion>> AvailableAsync(CancellationToken ct) =>
            repository.GetAvailableAsync(ct);

        public Task<PromotionPreviewResponse> PreviewAsync(
            PromotionPreviewRequest request, CancellationToken ct) =>
            repository.PreviewAsync(request, ct);

        public Task ApplyAsync(
            int userId, int bookingId, ApplyPromotionRequest request, CancellationToken ct) =>
            repository.ApplyToBookingAsync(userId, bookingId, request, ct);
    }
}
