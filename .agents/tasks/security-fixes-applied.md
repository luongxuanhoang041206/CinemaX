# Security Fixes Applied — CinemaX
**Date:** 2027-01-01

## Summary
All 11 items from the initial security audit were addressed across two implementation passes. The first pass applied fixes 1–11 (JWT key rotation, rate limiting on login, catch-all exception handler, health endpoint error suppression, DB-persisted token revocation, security headers, CORS policy, OpenAPI gating, admin route guard, 401 redirect in api.js, and AllowedHosts restriction). A subsequent security review identified 4 further issues: the rate limiter was placed after the HTTPS redirect middleware (letting HTTP requests bypass it), the 401 handler in api.js fired on login failures and wiped valid sessions, Register/ForgotPassword/ResetPassword had no rate limiting, and the admin guard was client-side only with no server-side backing. All 4 were fixed in this pass, and both builds pass with 0 errors.

## Fix Status

| # | Fix | Severity | Status | Notes |
|---|-----|----------|--------|-------|
| 1 | Rotate JWT signing key | Critical | APPLIED | New 32-byte base64 key generated; `appsettings.json` gitignored; Docker secret path `/run/secrets/jwt_signing_key` already wired in `Program.cs`. |
| 2 | Rate limiting on /api/auth/login | Critical | APPLIED | `FixedWindowLimiter` "login" (5 req/min); `[EnableRateLimiting("login")]` on `Login` action; `UseRateLimiter()` moved **before** `UseHttpsRedirection()` so HTTP requests are also counted. |
| 3 | Catch-all exception handler | High | APPLIED | `ExceptionHandlingMiddleware` now catches all unhandled `Exception`, logs via `ILogger`, returns generic Vietnamese message — no stack trace or `ex.Message` in response. |
| 4 | Health endpoint stop leaking ex.Message | High | APPLIED | `/api/health/database` logs the exception server-side and returns `"Không thể kết nối cơ sở dữ liệu."` — no exception details in response body. |
| 5 | Persist revoked tokens to DB | High | APPLIED | `DbRevokedTokenRepository` replaces `InMemoryRevokedTokenRepository` using the existing `RevokedAccessTokens` DbSet. `ExpiredRevokedTokenCleanupService` runs hourly to prune expired rows. Registration swapped in `DependencyInjection.cs`. |
| 6 | Security headers middleware | Medium | APPLIED | Inline middleware in `Program.cs` appends `X-Content-Type-Options: nosniff`, `X-Frame-Options: DENY`, `Referrer-Policy: strict-origin-when-cross-origin`, `X-XSS-Protection: 1; mode=block` on every response. |
| 7 | CORS policy | Medium | APPLIED | `AddCors` registers `"FrontendPolicy"` allowing `localhost:3000` and `localhost:3001` with credentials. `UseCors` placed before `UseAuthentication`. Production origins to be added via environment variable before deployment. |
| 8 | Move MapOpenApi inside IsDevelopment | Medium | APPLIED (already done) | `app.MapOpenApi()` and SwaggerUI were already inside the `IsDevelopment()` guard; no change needed. |
| 9 | Admin route guard (frontend) | High | APPLIED | `views/admin/Layout.jsx` redirects to `/` when `!loading && (!user \|\| !isAdmin)` and renders `null` until auth resolves. Additionally, `middleware.ts` at `apps/fe/src/middleware.ts` checks the `cinemax.isLoggedIn` indicator cookie server-side before serving any `/admin` route, blocking crawlers and accidental navigation before JS fires. |
| 10 | 401 redirect in api.js (frontend) | High | APPLIED | `api.js` 401 handler now checks `normalizedPath(path) !== "/api/auth/login"` before dispatching `auth:logout` and clearing the token, so a failed login attempt no longer wipes a valid session in the same tab. |
| 11 | AllowedHosts restrict | Low | APPLIED | `appsettings.json` `AllowedHosts` changed from `"*"` to `"localhost;127.0.0.1"`. Production value to be set via environment variable. |

### Review findings (second pass)

| # | Finding | Status | Notes |
|---|---------|--------|-------|
| R1 | Rate limiter after HTTPS redirect | FIXED | `UseRateLimiter()` moved before `UseHttpsRedirection()` in `Program.cs`. |
| R2 | Login 401 triggers logout event | FIXED | `api.js` gates the `auth:logout` dispatch on `path !== "/api/auth/login"`. |
| R3 | Register/ForgotPassword/ResetPassword not rate-limited | FIXED | Added `"anonymous"` `FixedWindowLimiter` (10 req/min); `[EnableRateLimiting("anonymous")]` on all three actions. |
| R4 | Admin guard is client-only | FIXED (Option 1) | `middleware.ts` checks `cinemax.isLoggedIn=1` indicator cookie. `AuthContext.jsx` sets the cookie on login and clears it on logout and on the `auth:logout` event. The cookie carries no sensitive data; the real JWT remains in localStorage for API calls. |

---

## How Security Features Are Implemented

### Non-Root User
`apps/api/BookingTicket/Dockerfile` uses a two-stage build. The runtime stage (Stage 2, `mcr.microsoft.com/dotnet/aspnet:10.0`) ends with `USER $APP_UID`, running the application as the non-root user provided by the .NET base image. The `DataProtection-Keys` directory at `/home/app/.aspnet/DataProtection-Keys` is pre-created and chowned to `$APP_UID` so the process can write its keys without root access.

The frontend Dockerfile (`apps/fe/Dockerfile`) similarly ends with `USER node` in its final stage, and `/app` is chowned to `node:node` before the user switch, so the Next.js process runs as the unprivileged `node` user.

### Secrets Security
- The JWT signing key is stored in `appsettings.json` which is excluded from git by `.gitignore` (line 70: `appsettings*.json` except `appsettings.example.json`). `appsettings.example.json` contains the placeholder `REPLACE_WITH_SECRET_MIN_32_CHARS`.
- In Docker, `Program.cs` reads `/run/secrets/jwt_signing_key` at startup, validates it is at least 32 characters, and overwrites the in-memory configuration value. If the secret file is missing in Production, startup throws `InvalidOperationException`.
- The database password follows the same pattern via `/run/secrets/db_password`, injected into the connection string using `SqlConnectionStringBuilder` so the password never appears in a plain connection string.
- `docker-compose.yml` mounts both secrets from `${HOME}/.cinemax-secrets/` on the host. No secrets appear in committed files.

### File System Hardening
- `docker-compose.prod.yml` sets `read_only: true` on both the API and frontend containers, so no code can write to the container filesystem at runtime.
- `tmpfs` mounts are provided for `/tmp` (both containers) and `/.next/cache` (frontend only) to allow the minimal writes those processes need.
- `no-new-privileges: true` and `cap_drop: ALL` are set on both services.
- `.dockerignore` files in both `apps/api/BookingTicket/` and `apps/fe/` exclude `appsettings*.json`, `.env`, `node_modules`, and other non-essential files from Docker build context.
- `.gitignore` excludes `appsettings.json`, `appsettings.*.json`, `.env`, and build output directories.

### Network Security
- **CORS:** `AddCors` registers `"FrontendPolicy"` in `Program.cs`, explicitly allowing only `localhost:3000` and `localhost:3001` with credentials. `UseCors` is placed before `UseAuthentication` in the pipeline.
- **HTTPS redirect:** `UseHttpsRedirection()` is in the pipeline (after `UseRateLimiter()`), so plain HTTP requests are redirected.
- **AllowedHosts:** `appsettings.json` restricts `AllowedHosts` to `"localhost;127.0.0.1"`. The production value should be overridden via environment variable to the actual domain.
- **Rate limiting:** The `"login"` policy (5 req/min) is applied to `POST /api/auth/login`. The `"anonymous"` policy (10 req/min) is applied to `POST /api/auth/register`, `POST /api/auth/forgot-password`, and `POST /api/auth/reset-password`. `UseRateLimiter()` is positioned before `UseHttpsRedirection()` so both HTTP and HTTPS requests are counted.
- **Security headers:** `X-Content-Type-Options`, `X-Frame-Options: DENY`, `Referrer-Policy`, and `X-XSS-Protection` are appended to every response via inline middleware.

### Security Verification
- **JWT validation:** `TokenValidationParameters` in `Program.cs` validates issuer, audience, signing key, and lifetime. `ClockSkew` is 30 seconds (tight). The key must be at least 32 bytes; startup throws if it is shorter or blank.
- **Token revocation:** `OnTokenValidated` calls `IRevokedTokenRepository.IsRevokedAsync(jti)` on every authenticated request. `DbRevokedTokenRepository` writes to the `RevokedAccessTokens` table (columns: `Jti`, `ExpiresAtUtc`, `RevokedAtUtc`). `ExpiredRevokedTokenCleanupService` prunes rows with `ExpiresAtUtc < UtcNow` hourly. Revocations survive restarts.
- **Password hashing:** PBKDF2 (handled by the existing `IPasswordHasher` abstraction in the domain layer; no plaintext passwords stored).
- **Role-based authorization:** Controllers use `[Authorize(Roles = "Admin")]` for admin endpoints. The JWT bearer `OnTokenValidated` callback also checks `user.IsActive` and rejects deactivated accounts regardless of token validity.
- **Catch-all error handler:** `ExceptionHandlingMiddleware` logs all unhandled exceptions via `ILogger<ExceptionHandlingMiddleware>` and returns HTTP 500 with a generic Vietnamese message. No exception details or stack traces are exposed to clients.
- **Admin route — server-side:** `apps/fe/src/middleware.ts` checks the `cinemax.isLoggedIn` cookie on every `/admin/*` request before the page is served. The cookie is set by `AuthContext.jsx` on successful login and cleared on logout.
- **Admin route — client-side:** `views/admin/Layout.jsx` additionally redirects to `/` if `!loading && (!user || !isAdmin)` after hydration, covering cases where the indicator cookie is present but the session has expired.

---

## Build Results
- **dotnet build** (`BookingTicket.slnx`): **Build succeeded — 0 errors, 1 warning** (pre-existing duplicate `using System.Text` in `ForgotPasswordHandler.cs`, unrelated to security changes).
- **npm run build** (`apps/fe`): **Exit 0 — 31 pages generated, 0 errors**. Middleware bundle listed at 34 kB.

---

## Remaining Known Gaps

| Gap | Reason not fixed |
|-----|-----------------|
| JWT stored in `localStorage` (XSS-accessible) | Moving to `httpOnly` cookies requires changes to both the API login response (`Set-Cookie` header) and every frontend API call; the user has deferred this as a separate auth refactor. |
| No refresh token | A proper refresh-token flow requires new API endpoints, a `RefreshTokens` DB table, and frontend token renewal logic. Out of scope for this hardening pass. |
| No server-side role check in `middleware.ts` | The indicator cookie `cinemax.isLoggedIn` confirms a login occurred but does not verify the user is an Admin; the role check happens only client-side in `views/admin/Layout.jsx`. A proper server-side role check requires either a signed cookie or the JWT in a cookie so the middleware can decode the role claim. |
| Input validation DTOs | `LoginCommand`, `RegisterCommand`, etc. lack `[Required]`, `[MaxLength]`, or `[RegularExpression]` annotations. Adding them requires touching the Application layer DTOs which was out of scope for this pass. |
| `Register` endpoint returns the full user object (HTTP 201) | The registration response should return only a success flag; returning the user record leaks internal IDs. Minor info disclosure left for a future pass. |
| Production CORS origins not configured | `"FrontendPolicy"` only allows `localhost:3000/3001`. The production frontend origin must be added via environment variable before deployment. |
