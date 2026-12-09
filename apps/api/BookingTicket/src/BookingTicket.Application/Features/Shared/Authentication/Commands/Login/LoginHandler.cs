using BookingTicket.Application.Abstractions.Identity;
using BookingTicket.Application.Abstractions.Persistence;
using BookingTicket.Application.DTOs;
using System;
using System.Collections.Generic;
using System.Text;

namespace BookingTicket.Application.Features.Shared.Authentication.Commands.Login
{
    public sealed class LoginHandler(
    IUserRepository users,
    IPasswordHasher passwordHasher,
    ITokenService tokens)
    {
        public async Task<AuthResponse?> HandleAsync(
            LoginCommand command,
            CancellationToken cancellationToken)
        {
            var email = command.Email.Trim().ToUpperInvariant();
            var user = await users.FindByEmailAsync(email, cancellationToken);

            if (user is null || !user.IsActive ||
                !passwordHasher.Verify(command.Password, user.PasswordHash))
            {
                return null;
            }

            var token = tokens.CreateAccessToken(user.UserId, user.Email, user.Role);

            return new AuthResponse(
                token.Value,
                token.ExpiresAtUtc,
                new UserDto(
                    user.UserId,
                    user.FullName,
                    user.Email,
                    user.Phone,
                    user.Role,
                    user.IsActive,
                    user.CreatedAt));
        }
    }
}
