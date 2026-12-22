using BookingTicket.Application.Abstractions.Persistence;
using System;
using System.Collections.Generic;
using System.Text;

namespace BookingTicket.Application.Features.Admin.Promotions
{
    public sealed class AdminPromotionHandler(IPromotionRepository repository)
    {
        public Task<PromotionPage> ListAsync(PromotionFilter filter, CancellationToken ct) =>
        repository.AdminListAsync(filter, ct);

        public Task<PromotionSummary> SummaryAsync(CancellationToken ct) =>
            repository.AdminSummaryAsync(ct);

        public Task<PromotionDetail?> GetAsync(int id, CancellationToken ct) =>
            repository.AdminGetAsync(id, ct);

        public Task<int> CreateAsync(PromotionUpsertRequest request, CancellationToken ct) =>
            repository.AdminCreateAsync(request, ct);

        public Task<bool> UpdateAsync(int id, PromotionUpsertRequest request, CancellationToken ct) =>
            repository.AdminUpdateAsync(id, request, ct);

        public Task<bool> ToggleAsync(int id, CancellationToken ct) =>
            repository.AdminToggleAsync(id, ct);

        public Task<bool> DeleteAsync(int id, CancellationToken ct) =>
            repository.AdminDeleteAsync(id, ct);
    }
}
