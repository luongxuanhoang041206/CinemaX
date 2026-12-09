using BookingTicket.Application.Abstractions.Identity;
using BookingTicket.Application.Abstractions.Persistence;
using BookingTicket.Application.DTOs;
using BookingTicket.Domain.Enums;
using BookingTicket.Domain.Exceptions;

namespace BookingTicket.Application.Features.Shared.Authentication.Commands.Register;

public sealed class RegisterHandler(
    IUserRepository users,
    IPasswordHasher passwordHasher,
    ITokenService tokens)
{
    public async Task<AuthResponse> HandleAsync(
        RegisterCommand command,
        CancellationToken cancellationToken)
    {
        var email = command.Email.Trim();
        var normalizedEmail = email.ToUpperInvariant();

        if (await users.FindByEmailAsync(normalizedEmail, cancellationToken) is not null)
        {
            throw new AppConflictException("Email đã được sử dụng.");
        }

        var user = await users.CreateCustomerAsync(
            command.FullName,
            email,
            passwordHasher.Hash(command.Password),
            command.Phone,
            cancellationToken);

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