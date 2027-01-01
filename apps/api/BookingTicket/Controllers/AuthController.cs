using BookingTicket.Application.Abstractions.Persistence;
using BookingTicket.Application.Features.Shared.Authentication.Commands.ForgotPassword;
using BookingTicket.Application.Features.Shared.Authentication.Commands.Login;
using BookingTicket.Application.Features.Shared.Authentication.Commands.Register;
using BookingTicket.Application.Features.Shared.Authentication.Commands.ResetPassword;
using BookingTicket.Application.Features.Shared.Authentication.Queries.GetMe;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using System.Security.Claims;
using System.IdentityModel.Tokens.Jwt;

namespace BookingTicket.Controllers;

[ApiController]
[Route("api/auth")]
public sealed class AuthController(
    LoginHandler login,
    RegisterHandler register,
    ForgotPasswordHandler forgotPassword,
    ResetPasswordHandler resetPassword,
    GetMeHandler getMe) : ControllerBase
{
    [AllowAnonymous]
    [EnableRateLimiting("anonymous")]
    [HttpPost("register")]
    public async Task<IActionResult> Register(
        RegisterCommand command, CancellationToken ct)
    {
        var result = await register.HandleAsync(command, ct);
        return StatusCode(StatusCodes.Status201Created, result);
    }

    [AllowAnonymous]
    [EnableRateLimiting("login")]
    [HttpPost("login")]
    public async Task<IActionResult> Login(LoginCommand command, CancellationToken ct)
    {
        var result = await login.HandleAsync(command, ct);
        return result is null
            ? Unauthorized(new { message = "Email hoặc mật khẩu không đúng." })
            : Ok(result);
    }

    [Authorize]
    [HttpPost("logout")]
    public async Task<IActionResult> Logout(
    [FromServices] IRevokedTokenRepository revokedTokens,
    CancellationToken cancellationToken)
    {
        var jti = User.FindFirstValue(JwtRegisteredClaimNames.Jti);
        var expText = User.FindFirstValue(JwtRegisteredClaimNames.Exp);

        if (string.IsNullOrWhiteSpace(jti) ||
            !long.TryParse(expText, out var expSeconds))
        {
            return Unauthorized();
        }

        var expiresAt = DateTimeOffset
            .FromUnixTimeSeconds(expSeconds)
            .UtcDateTime;

        await revokedTokens.RevokeAsync(jti, expiresAt, cancellationToken);
        return NoContent();
    }

    [Authorize]
    [HttpGet("me")]
    public async Task<IActionResult> Me(CancellationToken ct)
    {
        var idText = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!int.TryParse(idText, out var id)) return Unauthorized();

        var result = await getMe.HandleAsync(new GetMeQuery(id), ct);
        return result is null ? NotFound() : Ok(result);
    }

    [AllowAnonymous]
    [EnableRateLimiting("anonymous")]
    [HttpPost("forgot-password")]
    public async Task<IActionResult> ForgotPassword(
        ForgotPasswordCommand command, CancellationToken ct)
    {
        await forgotPassword.HandleAsync(command, ct);
        return Ok(new { message = "Nếu email tồn tại, sẽ được gửi hướng dẫn đặt lại mật khẩu." });
    }

    [AllowAnonymous]
    [EnableRateLimiting("anonymous")]
    [HttpPost("reset-password")]
    public async Task<IActionResult> ResetPassword(
        ResetPasswordCommand command, CancellationToken ct)
    {
        await resetPassword.HandleAsync(command, ct);
        return NoContent();
    }
}