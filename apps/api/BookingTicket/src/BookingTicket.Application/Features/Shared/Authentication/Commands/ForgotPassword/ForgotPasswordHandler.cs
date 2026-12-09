using System;
using System.Collections.Generic;
using System.Text;

using System.Security.Cryptography;
using System.Text;
using BookingTicket.Application.Abstractions.Identity;
using BookingTicket.Application.Abstractions.Persistence;

namespace BookingTicket.Application.Features.Shared.Authentication.Commands.ForgotPassword;

public sealed class ForgotPasswordHandler(
    IUserRepository users,
    IPasswordResetTokenRepository resetTokens,
    IEmailSender emailSender)
{
    public async Task HandleAsync(
        ForgotPasswordCommand command,
        CancellationToken cancellationToken)
    {
        var user = await users.FindByEmailAsync(
            command.Email.Trim().ToUpperInvariant(),
            cancellationToken);

        // Không tiết lộ email có tài khoản hay không.
        if (user is null || !user.IsActive)
        {
            return;
        }

        var rawToken = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));
        var tokenHash = Convert.ToHexString(
            SHA256.HashData(Encoding.UTF8.GetBytes(rawToken)));

        await resetTokens.SaveAsync(
            user.UserId,
            tokenHash,
            DateTime.UtcNow.AddMinutes(20),
            cancellationToken);

        await emailSender.SendPasswordResetAsync(
            user.Email,
            rawToken,
            cancellationToken);
    }
}
