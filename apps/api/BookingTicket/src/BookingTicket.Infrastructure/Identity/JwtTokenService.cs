using System;
using System.Collections.Generic;
using System.Text;

using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using BookingTicket.Application.Abstractions.Identity;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;

namespace BookingTicket.Infrastructure.Identity;

public sealed class JwtTokenService(IConfiguration configuration) : ITokenService
{
    public IssuedToken CreateAccessToken(int userId, string email, string role)
    {
        var section = configuration.GetSection("Jwt");
        var issuer = section["Issuer"]!;
        var audience = section["Audience"]!;
        var configuredSigningKey = section["SigningKey"];

        if (string.IsNullOrWhiteSpace(configuredSigningKey))
        {
            throw new InvalidOperationException(
                "JWT signing key is not configured.");
        }

        var key = new SymmetricSecurityKey(
            Encoding.UTF8.GetBytes(configuredSigningKey));
        var expiresAt = DateTime.UtcNow.AddMinutes(
            int.Parse(section["AccessTokenMinutes"] ?? "30"));

        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString("N")),
            new Claim(ClaimTypes.NameIdentifier, userId.ToString()),
            new Claim(ClaimTypes.Email, email),
            new Claim(ClaimTypes.Role, role)
        };

        var jwt = new JwtSecurityToken(
            issuer,
            audience,
            claims,
            expires: expiresAt,
            signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256));

        return new IssuedToken(new JwtSecurityTokenHandler().WriteToken(jwt), expiresAt);
    }
}