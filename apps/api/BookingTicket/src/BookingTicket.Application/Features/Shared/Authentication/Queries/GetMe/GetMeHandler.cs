using BookingTicket.Application.Abstractions.Persistence;
using BookingTicket.Application.DTOs;

namespace BookingTicket.Application.Features.Shared.Authentication.Queries.GetMe;

public sealed class GetMeHandler(IUserRepository users)
{
    public async Task<UserDto?> HandleAsync(
        GetMeQuery query,
        CancellationToken cancellationToken)
    {
        var user = await users.FindByIdAsync(query.UserId, cancellationToken);

        if (user is null || !user.IsActive)
        {
            return null;
        }

        return new UserDto(
            user.UserId,
            user.FullName,
            user.Email,
            user.Phone,
            user.Role,
            user.IsActive,
            user.CreatedAt);
    }
}