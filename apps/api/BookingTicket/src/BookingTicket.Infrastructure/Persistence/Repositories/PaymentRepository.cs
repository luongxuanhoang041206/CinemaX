using System.Data;
using System.Globalization;
using BookingTicket.Application.Abstractions.Persistence;
using BookingTicket.Application.Features.Client.Payments;
using BookingTicket.Domain.Exceptions;
using BookingTicket.Infrastructure.Entities.Scaffolded;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using ScaffoldedDbContext = BookingTicket.Infrastructure.Persistence.Scaffolded.AppDbContext;

namespace BookingTicket.Infrastructure.Persistence.Repositories;

public sealed class PaymentRepository(ScaffoldedDbContext db, IConfiguration configuration) : IPaymentRepository
{
    private string Setting(string key) =>
        !string.IsNullOrWhiteSpace(configuration[$"SePay:{key}"])
            ? configuration[$"SePay:{key}"]!
            : throw new InvalidOperationException($"Thiếu cấu hình SePay:{key}.");

    private CreatePaymentResponse Response(Payment p)
    {
        var bank = Setting("BankCode");
        var account = Setting("AccountNumber");
        var name = Setting("AccountName");
        var content = p.TransactionCode ?? throw new AppConflictException("Giao dịch chưa có nội dung chuyển khoản.");
        var amount = p.Amount.ToString("0.##", CultureInfo.InvariantCulture);
        var qr = $"https://img.vietqr.io/image/{Uri.EscapeDataString(bank)}-{Uri.EscapeDataString(account)}-compact2.png" +
            $"?amount={amount}&addInfo={Uri.EscapeDataString(content)}&accountName={Uri.EscapeDataString(name)}";
        return new(new(p.PaymentId, p.Status, p.Amount, qr, bank, account, name, content));
    }

    public async Task<CreatePaymentResponse> CreateAsync(int userId, int bookingId, CancellationToken ct)
    {
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        var booking = await db.Bookings.Include(b => b.Payment)
            .Include(b => b.BookingDetails)
            .SingleOrDefaultAsync(b => b.BookingId == bookingId && b.UserId == userId, ct);
        if (booking is null) throw new AppNotFoundException("Không tìm thấy booking.");
        if (booking.Status == "Confirmed" && booking.Payment is not null)
            return Response(booking.Payment);
        if (booking.Status != "Pending" || booking.ExpiresAt is null ||
            booking.ExpiresAt <= DateTime.UtcNow || !booking.BookingDetails.Any())
            throw new AppConflictException("Booking đã hết hạn hoặc chưa có nội dung.");
        if (booking.Payment is not null)
        {
            if (booking.Payment.Status != "Pending")
                throw new AppConflictException("Giao dịch không còn chờ thanh toán.");
            return Response(booking.Payment);
        }
        var amount = booking.SubtotalAmount - booking.DiscountAmount;
        if (amount <= 0) throw new AppConflictException("Booking không có số tiền cần chuyển khoản.");
        var payment = new Payment
        {
            BookingId = bookingId,
            Amount = amount,
            Method = "BankTransfer",
            TransactionCode = $"CX{Guid.NewGuid():N}"[..22].ToUpperInvariant(),
            Status = "Pending",
            CreatedAt = DateTime.UtcNow
        };
        _ = (Setting("BankCode"), Setting("AccountNumber"), Setting("AccountName"));
        db.Payments.Add(payment);
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return Response(payment);
    }

    public Task<PaymentStatusResponse?> GetStatusAsync(int userId, int paymentId, CancellationToken ct) =>
        db.Payments.AsNoTracking().Where(p => p.PaymentId == paymentId && p.Booking.UserId == userId)
            .Select(p => new PaymentStatusResponse(p.PaymentId, p.Status, p.Amount, p.PaidAt))
            .SingleOrDefaultAsync(ct);

    // Xử lý kết quả nghiệp vụ sau khi hệ thống nhận được giao dịch đã xác nhận.
    public async Task ProcessSePayWebhookAsync(SePayWebhookRequest request, CancellationToken ct)
    {
        if (request.Id <= 0 || request.TransferAmount <= 0)
            throw new AppValidationException("Thông tin giao dịch không hợp lệ.");
        await using var tx = await db.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
        if (await db.BankTransactions.AnyAsync(t => t.ProviderTransactionId == request.Id, ct))
            return;
        var payment = string.IsNullOrWhiteSpace(request.Code) ? null :
            await db.Payments.Include(p => p.Booking).ThenInclude(b => b.PromotionRedemption)
                .Include(p => p.Booking).ThenInclude(b => b.ShowtimeSeats)
                .Include(p => p.Booking).ThenInclude(b => b.BookingDetails).ThenInclude(d => d.Ticket)
                .SingleOrDefaultAsync(p => p.Method == "BankTransfer" && p.TransactionCode == request.Code, ct);
        var now = DateTime.UtcNow;
        var matched = request.TransferType == "in" && payment is not null &&
            payment.Status == "Pending" && payment.Amount == request.TransferAmount &&
            payment.Booking.Status == "Pending" && payment.Booking.ExpiresAt > now;
        db.BankTransactions.Add(new BankTransaction
        {
            ProviderTransactionId = request.Id,
            ReferenceCode = request.ReferenceCode is null ? null : request.ReferenceCode[..Math.Min(100, request.ReferenceCode.Length)],
            Amount = request.TransferAmount,
            Content = request.Content is null ? null : request.Content[..Math.Min(500, request.Content.Length)],
            PaymentId = payment?.PaymentId,
            Result = matched ? "Matched" : "Unmatched",
            CreatedAt = now
        });
        if (matched && payment is not null)
        {
            TicketIssuance.AddMissing(db, payment.Booking.BookingDetails, now);
            payment.Status = "Success";
            payment.PaidAt = now;
            payment.UpdatedAt = now;
            payment.Booking.Status = "Confirmed";
            payment.Booking.ExpiresAt = null;
            payment.Booking.UpdatedAt = now;
            foreach (var seat in payment.Booking.ShowtimeSeats)
            {
                seat.Status = "Booked";
                seat.HeldUntil = null;
                seat.HeldByUserId = null;
            }
            if (payment.Booking.PromotionRedemption is { Status: "Reserved" } redemption)
            {
                redemption.Status = "Redeemed";
                redemption.RedeemedAt = now;
            }
        }
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
    }
}
