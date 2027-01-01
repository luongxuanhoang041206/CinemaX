using BookingTicket.Application;
using BookingTicket.Application.Abstractions.Persistence;
using BookingTicket.Infrastructure;
using BookingTicket.Middleware;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.IdentityModel.Tokens;
using System.Security.Claims;
using System.IdentityModel.Tokens.Jwt;
using System.Text;
using System.Threading.RateLimiting;
using Microsoft.Data.SqlClient;

using BookingTicket.Application.Features.Shared.Authentication.Commands.ForgotPassword;
using BookingTicket.Application.Features.Shared.Authentication.Commands.Login;
using BookingTicket.Application.Features.Shared.Authentication.Commands.Register;
using BookingTicket.Application.Features.Shared.Authentication.Commands.ResetPassword;
using BookingTicket.Application.Features.Shared.Authentication.Queries.GetMe;

using ScaffoldedDbContext = BookingTicket.Infrastructure.Persistence.Scaffolded.AppDbContext;

var builder = WebApplication.CreateBuilder(args); // Thiet lap cac nguon cau hinh mac dinh


const string jwtSigningKeySecretPath = "/run/secrets/jwt_signing_key";

if (File.Exists(jwtSigningKeySecretPath))
{
    var secretSigningKey = File.ReadAllText(jwtSigningKeySecretPath).Trim();

    if (secretSigningKey.Length < 32)
    {
        throw new InvalidOperationException(
            "JWT signing key secret must contain at least 32 characters.");
    }

    builder.Configuration["Jwt:SigningKey"] = secretSigningKey; // lay gia tri tong hop tu cac nguon do
}
else if (builder.Environment.IsProduction())
{
    throw new InvalidOperationException(
        "Required JWT signing key secret is missing.");
}

const string dbPasswordSecretPath = "/run/secrets/db_password";

if (File.Exists(dbPasswordSecretPath))
{
    var dbPassword = File.ReadAllText(dbPasswordSecretPath).Trim();

    if (string.IsNullOrWhiteSpace(dbPassword))
    {
        throw new InvalidOperationException(
            "Database password secret is empty.");
    }

    var connectionString =
        builder.Configuration.GetConnectionString("DefaultConnection");

    if (string.IsNullOrWhiteSpace(connectionString))
    {
        throw new InvalidOperationException(
            "Database connection string is not configured.");
    }

    var connectionStringBuilder =
        new SqlConnectionStringBuilder(connectionString)
        {
            Password = dbPassword
        };

    builder.Configuration["ConnectionStrings:DefaultConnection"] =
        connectionStringBuilder.ConnectionString;
}
else if (builder.Environment.IsProduction())
{
    throw new InvalidOperationException(
        "Required database password secret is missing.");
}

builder.Services.AddControllers();
builder.Services.AddOpenApi();
builder.Services.AddSwaggerGen();

builder.Services
    .AddApplication()
    .AddInfrastructure(builder.Configuration);

builder.Services.AddAuthorization();

builder.Services.AddRateLimiter(options =>
{
    options.AddFixedWindowLimiter("login", limiterOptions =>
    {
        limiterOptions.PermitLimit = 5;
        limiterOptions.Window = TimeSpan.FromMinutes(1);
        limiterOptions.QueueProcessingOrder = QueueProcessingOrder.OldestFirst;
        limiterOptions.QueueLimit = 0;
    });
    options.AddFixedWindowLimiter("anonymous", limiterOptions =>
    {
        limiterOptions.PermitLimit = 10;
        limiterOptions.Window = TimeSpan.FromMinutes(1);
        limiterOptions.QueueProcessingOrder = QueueProcessingOrder.OldestFirst;
        limiterOptions.QueueLimit = 0;
    });
    options.RejectionStatusCode = 429;
});

builder.Services.AddCors(options =>
{
    options.AddPolicy("FrontendPolicy", policy =>
    {
        policy
            .WithOrigins(
                "http://localhost:3000",
                "https://localhost:3000",
                "http://localhost:3001",
                "https://localhost:3001")
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials();
    });
});

var jwt = builder.Configuration.GetSection("Jwt");
var configuredSigningKey = jwt["SigningKey"];

if (string.IsNullOrWhiteSpace(configuredSigningKey))
{
    throw new InvalidOperationException(
        "JWT signing key is not configured.");
}

if (configuredSigningKey.Length < 32)
{
    throw new InvalidOperationException(
        "JWT signing key must contain at least 32 characters.");
}

var signingKey = Encoding.UTF8.GetBytes(configuredSigningKey);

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

app.Use(async (context, next) =>
{
    context.Response.Headers.Append("X-Content-Type-Options", "nosniff");
    context.Response.Headers.Append("X-Frame-Options", "DENY");
    context.Response.Headers.Append("Referrer-Policy", "strict-origin-when-cross-origin");
    context.Response.Headers.Append("X-XSS-Protection", "1; mode=block");
    await next();
});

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
        app.Logger.LogError(ex, "Health check database connection failed");
        return Results.Problem("Không thể kết nối cơ sở dữ liệu.");
    }
});

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseRateLimiter();
app.UseHttpsRedirection();

app.UseCors("FrontendPolicy");

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();
