using System;
using System.Collections.Generic;
using System.Text;
using BookingTicket.Application.Abstractions.Persistence;
namespace BookingTicket.Application.Features.Client.Payments
{
    public sealed class ClientPaymentHandler(IPaymentRepository repository)
    {
        public Task<CreatePaymentResponse> CreateAsync(
            int userId, int bookingId, CancellationToken ct) =>
            repository.CreateAsync(userId, bookingId, ct);

        public Task<PaymentStatusResponse?> StatusAsync(
            int userId, int paymentId, CancellationToken ct) =>
            repository.GetStatusAsync(userId, paymentId, ct);
    }
}
