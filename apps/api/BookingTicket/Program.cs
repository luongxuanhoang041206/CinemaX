using BookingTicket.Application;
using BookingTicket.Application.Abstractions.Persistence;
using BookingTicket.Infrastructure;
using BookingTicket.Middleware;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using System.Security.Claims;
using System.IdentityModel.Tokens.Jwt;
using System.Text;

using BookingTicket.Application.Features.Shared.Authentication.Commands.ForgotPassword;
using BookingTicket.Application.Features.Shared.Authentication.Commands.Login;
using BookingTicket.Application.Features.Shared.Authentication.Commands.Register;
using BookingTicket.Application.Features.Shared.Authentication.Commands.ResetPassword;
using BookingTicket.Application.Features.Shared.Authentication.Queries.GetMe;

using ScaffoldedDbContext = BookingTicket.Infrastructure.Persistence.Scaffolded.AppDbContext;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddOpenApi();
builder.Services.AddSwaggerGen();

builder.Services
    .AddApplication()
    .AddInfrastructure(builder.Configuration);

builder.Services.AddAuthorization();

var jwt = builder.Configuration.GetSection("Jwt");
var signingKey = Encoding.UTF8.GetBytes(jwt["SigningKey"]!);

builder.Services.AddHttpContextAccessor();

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwt["Issuer"],
            ValidateAudience = true,
            ValidAudience = jwt["Audience"],
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(signingKey),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromSeconds(30),
            NameClaimType = ClaimTypes.NameIdentifier,
            RoleClaimType = ClaimTypes.Role
        };

        options.Events = new JwtBearerEvents
        {
            OnTokenValidated = async context =>
            {
                var jti = context.Principal?
                    .FindFirst(JwtRegisteredClaimNames.Jti)?.Value;

                if (string.IsNullOrWhiteSpace(jti))
                {
                    context.Fail("Token không có mã định danh.");
                    return;
                }

                var revokedTokens = context.HttpContext.RequestServices
                    .GetRequiredService<IRevokedTokenRepository>();

                if (await revokedTokens.IsRevokedAsync(
                        jti,
                        context.HttpContext.RequestAborted))
                {
                    context.Fail("Token đã bị thu hồi.");
                    return;
                }

                var userIdText = context.Principal?
                    .FindFirst(ClaimTypes.NameIdentifier)?.Value;

                if (!int.TryParse(userIdText, out var userId))
                {
                    context.Fail("Token không hợp lệ.");
                    return;
                }

                var users = context.HttpContext.RequestServices
                    .GetRequiredService<IUserRepository>();

                var user = await users.FindByIdAsync(
                    userId,
                    context.HttpContext.RequestAborted);

                if (user is null || !user.IsActive)
                {
                    context.Fail("Tài khoản đã bị khóa hoặc không tồn tại.");
                }
            }
        };
    });



var app = builder.Build();

app.UseMiddleware<ExceptionHandlingMiddleware>();

app.MapGet("/api/health/database", async (ScaffoldedDbContext db) =>
{
    try
    {
        var canConnect = await db.Database.CanConnectAsync();

        return canConnect
            ? Results.Ok(new { status = "Connected" })
            : Results.Problem("Cannot connect to database");
    }
    catch (Exception ex)
    {
        return Results.Problem(ex.Message);
    }
});

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseHttpsRedirection();

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();
