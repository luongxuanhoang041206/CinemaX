using System;
using System.Collections.Generic;
using System.Text;

namespace BookingTicket.Application.Features.Client.Payments;

public sealed record CreatePaymentResponse(PaymentInfo Info);

public sealed record PaymentInfo(
    int PaymentId,
    string Status,
    decimal Amount,
    string QrUrl,
    string BankCode,
    string AccountNumber,
    string AccountName,
    string Content);

public sealed record PaymentStatusResponse(
    int PaymentId,
    string Status,
    decimal Amount,
    DateTime? PaidAt);
