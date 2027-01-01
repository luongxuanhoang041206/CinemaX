# Security Audit Report — CinemaX
**Date:** 2025-07  
**Scope:** ASP.NET Core backend (`D:\CinemaX\apps\api\BookingTicket`) + Next.js frontend (`D:\CinemaX\apps\fe`)  
**Mode:** Read-only investigation

---

## Summary

The project has a solid security baseline in several areas (JWT validation, password hashing, token revocation, role-based authorization on all Admin controllers). However there are several significant gaps: a real JWT signing key is committed to `appsettings.json` which Git is configured to ignore but which is **currently present on disk and was presumably committed at some point**; the frontend stores the access token in `localStorage` (XSS-exposed); there is no CORS policy, no rate limiting, no security headers, no refresh token, and no frontend route guard for `/admin` pages.

---

## Backend

### Authentication & Authorization

| Check | Result | Evidence |
|---|---|---|
| JWT algorithm | ✅ Pass | `HmacSha256` — `JwtTokenService.cs:44` |
| JWT key minimum length | ✅ Pass | Key ≥ 32 chars enforced in `Program.cs` at startup (throws if shorter) |
| JWT expiry | ✅ Pass | Default 30 min, configurable via `Jwt:AccessTokenMinutes` — `JwtTokenService.cs:26` |
| Issuer/Audience validation | ✅ Pass | `ValidateIssuer = true`, `ValidateAudience = true` — `Program.cs` |
| Clock skew | ✅ Pass | `ClockSkew = TimeSpan.FromSeconds(30)` — `Program.cs` |
| Token revocation (logout) | ✅ Pass | `InMemoryRevokedTokenRepository` + `OnTokenValidated` hook checks JTI on every request — `Program.cs`, `AuthController.cs` |
| Token revocation persistence | ⚠️ Partial | Store is **in-memory only** (`IRevokedTokenRepository` registered as Singleton). Revoked tokens are lost on process restart; tokens remain valid after a server restart. `DependencyInjection.cs:43` |
| Password hashing | ✅ Pass | PBKDF2-SHA256, 210,000 iterations, 16-byte random salt, constant-time compare — `BCryptPasswordHasher.cs` |
| Refresh token | ❌ Fail | No refresh token exists anywhere in the codebase. Users must re-login after 30 minutes. |
| `[Authorize]` — Admin controllers | ✅ Pass | All 10 Admin controllers carry `[Authorize(Roles = "Admin")]` or `[Authorize(Roles = "Admin,Staff")]` at class level |
| `[Authorize]` — Client controllers | ⚠️ Partial | `ClientBookingsController`, `ClientPaymentsController`, `ClientPromotionsController` — ✅ protected. `ClientMoviesController`, `ClientShowtimesController`, `ClientCinemasController`, `WebsiteContentController` — intentionally public (catalog data). This is acceptable by design, but verify no user-specific data leaks through these endpoints. |
| User active check | ✅ Pass | `OnTokenValidated` in `Program.cs` fetches the user and rejects deactivated accounts on **every authenticated request** |
| Role claims | ✅ Pass | `RoleClaimType = ClaimTypes.Role` maps correctly; role injected by `JwtTokenService` |

### Input Validation

| Check | Result | Evidence |
|---|---|---|
| DataAnnotations on auth DTOs | ✅ Pass | `LoginCommand` and `RegisterCommand` have `[Required]`, `[EmailAddress]`, `[StringLength]`, `[Compare]` — both Command files |
| Model binding validation (400 auto-response) | ✅ Pass | `AddControllers()` with default ASP.NET Core behavior returns 400 for invalid models; no `SuppressModelStateInvalidFilter` found |
| SQL injection | ✅ Pass | All repositories use EF Core LINQ queries. No `FromSqlRaw` or `ExecuteSqlRaw` calls found |
| Validation on Admin/Client request DTOs | ⚠️ Partial | Only auth DTOs have explicit DataAnnotations. Admin/Client request records (e.g. `MovieRequest`, `CinemaRequest`, `CreateBookingRequest`) were **not found to carry validation attributes** — not confirmed, but no validator files were found in the Features directory. Any unchecked integer or string fields could accept garbage values. |

### API Security

| Check | Result | Evidence |
|---|---|---|
| CORS policy | ❌ Fail | No `AddCors` / `UseCors` call anywhere in the codebase. ASP.NET Core's default behavior allows same-origin only, which means cross-origin requests from a separately-hosted frontend will be silently blocked or allowed depending on how the app is deployed. In production behind a reverse proxy this may be fine, but there is no explicit policy. |
| HTTPS redirect | ✅ Pass | `app.UseHttpsRedirection()` — `Program.cs` |
| Rate limiting | ❌ Fail | No `AddRateLimiter` / `UseRateLimiting` anywhere. The `/api/auth/login` endpoint has no brute-force protection. |
| Anti-forgery / CSRF | ⚠️ Partial | The API is stateless JWT bearer; CSRF does not apply to pure `Authorization: Bearer` flows. However, `credentials: "include"` is set in `api.js`, meaning session cookies are also sent. If any cookie-based auth is ever added, CSRF would become a risk. Currently N/A. |
| Security headers | ❌ Fail | No `X-Content-Type-Options`, `X-Frame-Options`, `Strict-Transport-Security`, or `Content-Security-Policy` headers configured anywhere. |
| Swagger in production | ⚠️ Partial | Swagger is gated to `IsDevelopment()` only — `Program.cs`. Good. But OpenAPI endpoint (`app.MapOpenApi()`) is registered unconditionally before the environment check, though not exposed via URL in production. |

### Data & Secrets

| Check | Result | Evidence |
|---|---|---|
| JWT key hardcoded in code | ✅ Pass | Key comes from `Configuration["Jwt:SigningKey"]`, injected via Docker secret or appsettings at runtime |
| JWT key in appsettings.json on disk | ❌ **Critical** | `appsettings.json` contains `"SigningKey": "CinemaX@2026!SecureJwtKey#Hoang0"` — a real, specific key value. The file is in `.gitignore` and is **not tracked** (`git ls-files` confirms only `appsettings.example.json` is committed). However the key is exposed to anyone with filesystem access and was likely committed at some point during development. The example file correctly uses `REPLACE_WITH_SECRET_MIN_32_CHARS`. |
| Connection string in appsettings.json | ✅ Pass | Uses Windows Trusted Connection (`Trusted_Connection=True`) — no password in the string |
| Email credentials in appsettings.json | ✅ Pass | `Email.Username` and `Email.Password` are empty strings in the file |
| SePay API key | ✅ Pass | `SePay.ApiKey` is empty string |
| Sensitive data logging | ✅ Pass | No logger calls referencing password or token fields found in codebase |
| appsettings.json in .gitignore | ✅ Pass | `.gitignore` line: `appsettings.json` and `appsettings.*.json` |
| .env.local in .gitignore | ✅ Pass | `.gitignore` line: `.env.*` covers `.env.local`; confirmed not tracked by git |

### Error Handling

| Check | Result | Evidence |
|---|---|---|
| ExceptionHandlingMiddleware — app exceptions | ✅ Pass | Catches `AppNotFoundException`, `AppConflictException`, `AppValidationException` and returns clean `{message}` JSON — `ExceptionHandlingMiddleware.cs` |
| Unhandled exceptions (500) | ❌ Fail | `ExceptionHandlingMiddleware` has **no catch-all** for generic `Exception`. Any unhandled exception will bubble up to ASP.NET Core's default developer exception page (in development) or produce a raw 500. In development, full stack traces are exposed. In production the default behavior is less verbose, but there is no guarantee. |
| Health endpoint leaks exception message | ❌ Fail | `/api/health/database` does `return Results.Problem(ex.Message)` — the raw database exception message (which can include connection strings or internal DB details) is returned to the caller, unauthenticated. — `Program.cs` |

### Specific Endpoints

| Endpoint | Result | Detail |
|---|---|---|
| `/api/auth/login` brute-force | ❌ Fail | No rate limiting, no lockout, no CAPTCHA. An attacker can make unlimited login attempts. |
| `/api/auth/logout` revocation | ✅ Pass | Reads JTI + exp from the bearer token, writes to `InMemoryRevokedTokenRepository`, validated on every subsequent request. |
| `/api/admin/*` — Admin only | ✅ Pass | All Admin controllers enforce `[Authorize(Roles = "Admin")]` or `"Admin,Staff"` at class level. |
| `/api/client/*` — User active check | ✅ Pass | `OnTokenValidated` checks `user.IsActive` on every request before the controller is reached. |
| `/api/health/database` — unauthenticated | ❌ Fail | Public endpoint leaks `ex.Message` (see above). Should require authentication or at minimum not return raw exception text. |

---

## Frontend

### Token Storage

| Check | Result | Evidence |
|---|---|---|
| Access token location | ❌ Fail | Token stored in `window.localStorage` under key `cinemax.accessToken` — `api.js:3`, `AuthContext.jsx:54`. `localStorage` is readable by any JavaScript on the page (XSS-exposed). Preferred alternative: `httpOnly` cookie managed by the server. |
| XSS risk | ❌ Fail | Because the token lives in `localStorage`, a successful XSS attack can steal it. No Content-Security-Policy header is set on the backend to reduce XSS surface. |

### API Calls

| Check | Result | Evidence |
|---|---|---|
| Token sent correctly | ✅ Pass | `Authorization: Bearer <token>` header added from localStorage on every request — `api.js:38-40` |
| 401/403 redirect | ❌ Fail | The `api.request()` method throws an `Error` with the error message but **does not redirect to `/login`** on 401/403. The caller handles the error generically. There is no global interceptor. An expired or revoked token silently shows an error toast rather than redirecting the user to re-authenticate. |
| `credentials: "include"` | ⚠️ Partial | Set on all requests — `api.js:46`. Necessary only if session cookies are used (they are not currently). Harmless but unnecessary for a pure JWT flow. |

### Environment

| Check | Result | Evidence |
|---|---|---|
| `.env.local` in `.gitignore` | ✅ Pass | `.gitignore` rule `.env.*` covers it; `git ls-files` confirms it is not tracked |
| Secrets in `NEXT_PUBLIC_` vars | ✅ Pass | Only `NEXT_PUBLIC_CURRENCY=₫` and `NEXT_PUBLIC_API_BASE=http://localhost:5247` — no secrets or API keys exposed client-side |
| API base via Next.js rewrite | ✅ Pass | `next.config.mjs` proxies `/api/:path*` to the backend, so the real backend URL is not exposed to browsers in production |

### Route Protection (Admin)

| Check | Result | Evidence |
|---|---|---|
| Next.js middleware for `/admin` | ❌ Fail | No `middleware.ts` / `middleware.js` exists. There is no server-side route guard. |
| Client-side admin guard | ❌ Fail | `AdminLayout` (`src/views/admin/Layout.jsx`) renders the full admin shell without checking `isAdmin` or authentication state. Admin dashboard pages like `DashBoard.jsx` call admin APIs directly without verifying the user is an Admin first. The backend enforces authorization correctly, but the admin UI is fully rendered and accessible to unauthenticated users — they just get API errors. |
| `isAdmin` check | ⚠️ Partial | `AuthContext` exposes `isAdmin: user?.role === "Admin"`. Some components (`Navbar.jsx`) use it for conditional rendering of links, but admin page components themselves do not gate on it. |

---

## Priority Fix List

### 🔴 Critical

1. **JWT signing key exposed in `appsettings.json`** (`Jwt:SigningKey = "CinemaX@2026!SecureJwtKey#Hoang0"`).  
   Even though the file is gitignored now, this key should be rotated immediately and replaced with a key that has never appeared in any committed file. Any token signed with the current key must be considered compromised if the file was ever committed.

2. **Access token in `localStorage`** (`api.js:3`, `AuthContext.jsx:54`).  
   Move to an `httpOnly` cookie set by the backend on login, making it inaccessible to JavaScript. This requires a `/api/auth/set-cookie` endpoint or changing the login response to set a `Set-Cookie` header.

3. **No brute-force protection on `/api/auth/login`**.  
   Add ASP.NET Core rate limiting (`AddRateLimiter`) with a per-IP fixed-window policy on the `/api/auth/login` route (e.g. 5 attempts per minute). Consider account lockout after N failed attempts.

### 🟠 High

4. **No catch-all exception handler — stack traces leak in development**.  
   Add a generic `catch (Exception)` block in `ExceptionHandlingMiddleware` that logs the error and returns a sanitized `500` response with no internal details.

5. **Health endpoint leaks `ex.Message`** (`Program.cs` `/api/health/database`).  
   Replace `Results.Problem(ex.Message)` with `Results.Problem("Database unavailable")` and log the real exception server-side. Or require authentication for the health endpoint.

6. **No frontend route guard for `/admin`**.  
   Add a `middleware.ts` at the Next.js root that checks for a valid session/token before serving `/admin/*` routes. At minimum, add an auth check in `AdminLayout` that redirects to `/` if `!isAdmin`.

7. **No 401/403 redirect in frontend API client** (`api.js`).  
   In `api.request()`, detect `response.status === 401` and call `router.push('/login')` (or trigger the auth modal), clear localStorage, and reset the user state.

8. **In-memory revoked token store** (`InMemoryRevokedTokenRepository`).  
   On process restart, all revoked tokens (logged-out users) are forgotten, and their still-valid JWT tokens work again until expiry. Replace with a persistent store (Redis, database `RevokedAccessTokens` table — the scaffolded entity already exists at `Entities\Scaffolded\RevokedAccessToken.cs`).

### 🟡 Medium

9. **No security headers**.  
   Add middleware to set: `X-Content-Type-Options: nosniff`, `X-Frame-Options: DENY`, `Referrer-Policy: strict-origin-when-cross-origin`. For production also add `Strict-Transport-Security` and a `Content-Security-Policy`.

10. **No CORS policy configured**.  
    Define an explicit policy with `AddCors` and `UseCors` — allow only the known frontend origin(s). The current absence means the browser default applies, which may be too permissive or too restrictive depending on deployment.

11. **No refresh token**.  
    A 30-minute access token with no refresh means users are either frequently interrupted or the token lifetime is too long. Implement a refresh token (long-lived, stored server-side, single-use) so users stay logged in without re-authenticating.

12. **Swagger / OpenAPI endpoint unconditionally registered** (`app.MapOpenApi()`).  
    Move this inside the `if (IsDevelopment())` block so the OpenAPI schema endpoint is not reachable in production.

### 🔵 Low

13. **Input validation on Admin/Client request DTOs not confirmed**.  
    Verify that `MovieRequest`, `CinemaRequest`, `CreateBookingRequest`, and other request records have adequate validation (length limits, required fields). Add DataAnnotations or FluentValidation where missing.

14. **`credentials: "include"` on all requests** (`api.js:46`).  
    If no cookie-based auth is used, this flag is unnecessary. It broadens the attack surface if a subdomain is ever compromised. Remove unless session cookies are intentionally used.

15. **`AllowedHosts: "*"` in appsettings**.  
    This accepts requests for any `Host` header. In production, restrict to known hostnames to prevent host header injection.

---

*Report generated by automated read-only audit. No code was modified.*
