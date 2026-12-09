using System;
using System.Collections.Generic;
using System.Text;

using System.Net;
using System.Net.Mail;
using BookingTicket.Application.Abstractions.Identity;
using Microsoft.Extensions.Configuration;

namespace BookingTicket.Infrastructure.Identity;

public sealed class EmailSender(IConfiguration configuration) : IEmailSender
{
    public async Task SendPasswordResetAsync(
        string email,
        string resetToken,
        CancellationToken cancellationToken = default)
    {
        var section = configuration.GetSection("Email");
        var link = $"{section["FrontendBaseUrl"]}/reset-password?token={Uri.EscapeDataString(resetToken)}";

        using var message = new MailMessage(
            section["From"]!,
            email,
            "Đặt lại mật khẩu CinemaX",
            $"Mở đường dẫn sau để đặt lại mật khẩu (hết hạn sau 20 phút): {link}");

        using var client = new SmtpClient(section["Host"]!, int.Parse(section["Port"]!))
        {
            EnableSsl = bool.Parse(section["EnableSsl"] ?? "true"),
            Credentials = new NetworkCredential(section["Username"], section["Password"])
        };

        cancellationToken.ThrowIfCancellationRequested();
        await client.SendMailAsync(message, cancellationToken);
    }
}