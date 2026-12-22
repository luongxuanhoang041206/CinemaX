using BookingTicket.Application.Features.Client.Payments;
using System;
using System.Collections.Generic;
using System.Text;

namespace BookingTicket.Application.Abstractions.Persistence
{
    public interface IPaymentRepository
    {
        Task<CreatePaymentResponse> CreateAsync(
        int userId, int bookingId, CancellationToken ct);

        Task<PaymentStatusResponse?> GetStatusAsync(
            int userId, int paymentId, CancellationToken ct);

        Task ProcessSePayWebhookAsync(
            SePayWebhookRequest request, CancellationToken ct);
    }

    public sealed record SePayWebhookRequest(
        long Id,
        string? Code,
        string? Content,
        string? TransferType,
        decimal TransferAmount,
        string? ReferenceCode);
    }
