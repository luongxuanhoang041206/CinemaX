using System;
using System.Collections.Generic;
using System.Text;

using System.Security.Cryptography;
using BookingTicket.Application.Abstractions.Identity;
using BookingTicket.Application.Abstractions.Persistence;
using BookingTicket.Domain.Exceptions;

namespace BookingTicket.Application.Features.Shared.Authentication.Commands.ResetPassword;

public sealed class ResetPasswordHandler(
    IPasswordResetTokenRepository resetTokens,
    IPasswordHasher passwordHasher)
{
    public async Task HandleAsync(
        ResetPasswordCommand command,
        CancellationToken cancellationToken)
    {
        var tokenHash = Convert.ToHexString(
            SHA256.HashData(Encoding.UTF8.GetBytes(command.Token)));

        var changed = await resetTokens.ResetPasswordAsync(
            tokenHash,
            passwordHasher.Hash(command.NewPassword),
            DateTime.UtcNow,
            cancellationToken);

        if (!changed)
        {
            throw new AppValidationException(
                "Token đặt lại mật khẩu không hợp lệ hoặc đã hết hạn.");
        }
    }
}