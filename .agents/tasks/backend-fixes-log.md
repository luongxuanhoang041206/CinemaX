# Backend Security Fixes — Applied Log

## FIX 1 — Rotate JWT signing key ✅ APPLIED
- Generated a new random 32-byte base64 key via PowerShell.
- `appsettings.json`: `Jwt:SigningKey` updated to new generated value.
- `appsettings.example.json`: placeholder `REPLACE_WITH_SECRET_MIN_32_CHARS` preserved; added generation comment above the field.

## FIX 2 — Brute-force protection on /api/auth/login ✅ APPLIED
- `Program.cs`: added `using Microsoft.AspNetCore.RateLimiting;` and `using System.Threading.RateLimiting;`.
- Registered `AddRateLimiter` with a `FixedWindowLimiter` named `"login"` (5 requests / 1 minute, queue 0, 429 on rejection) before `builder.Build()`.
- Added `app.UseRateLimiter();` after `app.UseHttpsRedirection()`.
- `AuthController.cs`: added `using Microsoft.AspNetCore.RateLimiting;` and `[EnableRateLimiting("login")]` on the `Login` action only.

## FIX 3 — Catch-all exception handler ✅ APPLIED
- `ExceptionHandlingMiddleware.cs`: added `ILogger<ExceptionHandlingMiddleware>` primary-constructor parameter.
- Added `catch (Exception ex)` block at the bottom of the chain: logs via `_logger.LogError`, sets status 500, writes `{"message":"Đã xảy ra lỗi hệ thống. Vui lòng thử lại sau."}` — no stack trace, no `ex.Message` in response.

## FIX 4 — Health endpoint stop leaking ex.Message ✅ APPLIED
- `Program.cs` `/api/health/database`: replaced `return Results.Problem(ex.Message)` with `app.Logger.LogError(ex, "Health check database connection failed")` + `return Results.Problem("Không thể kết nối cơ sở dữ liệu.")`.

## FIX 5 — Persist revoked tokens to DB ✅ APPLIED
Entity `RevokedAccessToken` confirmed with properties: `Jti` (PK), `ExpiresAtUtc`, `RevokedAtUtc`.
`DbSet<RevokedAccessToken> RevokedAccessTokens` confirmed in `AppDbContext`.

- Created `DbRevokedTokenRepository.cs` using real property names (`Jti`, `ExpiresAtUtc`, `RevokedAtUtc`).
- Created `ExpiredRevokedTokenCleanupService.cs` (hourly, uses `IServiceScopeFactory`, logs deleted count).
- `DependencyInjection.cs`: replaced `AddSingleton<IRevokedTokenRepository, InMemoryRevokedTokenRepository>()` with `AddScoped<IRevokedTokenRepository, DbRevokedTokenRepository>()`.
- Added `services.AddHostedService<ExpiredRevokedTokenCleanupService>()`.

## FIX 6 — Security headers middleware ✅ APPLIED
- `Program.cs`: added inline middleware immediately after `app.UseMiddleware<ExceptionHandlingMiddleware>()` that appends `X-Content-Type-Options: nosniff`, `X-Frame-Options: DENY`, `Referrer-Policy: strict-origin-when-cross-origin`, `X-XSS-Protection: 1; mode=block`.

## FIX 7 — CORS policy ✅ APPLIED
- `Program.cs`: registered `AddCors` with `"FrontendPolicy"` (allows `localhost:3000` and `localhost:3001`, any header/method, credentials) before `builder.Build()`.
- Added `app.UseCors("FrontendPolicy")` before `app.UseAuthentication()`.

## FIX 8 — MapOpenApi inside IsDevelopment ✅ ALREADY DONE (skipped)
- `app.MapOpenApi()` was already inside the `if (app.Environment.IsDevelopment())` block. No change needed.

## FIX 11 — AllowedHosts restrict ✅ APPLIED
- `appsettings.json`: `"AllowedHosts"` changed from `"*"` to `"localhost;127.0.0.1"`.
- `appsettings.example.json`: same change plus a comment `// Production: set to your real domain, e.g. cinemaX.com`.

---

## Build Result
`dotnet build BookingTicket.slnx` — **Build succeeded in 7.0s, 0 errors, 0 warnings.**
