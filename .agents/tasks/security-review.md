# Security hardening for CinemaX — rate limiting, CORS, headers, token persistence, auth guards

The change applies the five remaining security fixes identified in the audit: brute-force protection on the login endpoint, explicit CORS policy, security response headers, DB-persisted token revocation (replacing the in-memory store), and auth guards on both the frontend admin route and the API client's 401 path. Every fix was verified against the actual source files. Both the .NET build and the Next.js build passed with zero errors.

Watch for: (**confirmed**) `UseRateLimiter` is placed after `UseHttpsRedirection` rather than before it — HTTP-to-HTTPS redirects bypass rate limiting. (**confirmed**) The 401 handler in `api.js` fires on every 401, including the login call itself — a failed login attempt will trigger the logout event and wipe any existing session. (**likely**) `Register`, `ForgotPassword`, and `ResetPassword` endpoints remain unprotected by any rate limiter, leaving them open to enumeration and abuse.

**Verdict**: NEEDS_CHANGES

---

## High-level view

The rate limiter is registered correctly and scoped to the login action only, but its position in the middleware pipeline means HTTPS-redirect responses escape it. Any HTTP request to `/api/auth/login` gets redirected before the limiter sees it; only HTTPS requests are counted.

CORS is wired with a tight origin allow-list (`localhost:3000` and `localhost:3001`) and `AllowCredentials`. There is no production origin in the list, so the policy needs updating before deployment.

Token revocation now writes to the database via `DbRevokedTokenRepository`, replacing the singleton in-memory store. An `ExpiredRevokedTokenCleanupService` runs hourly to prune expired rows.

The admin shell guard in `views/admin/Layout.jsx` redirects unauthenticated or non-admin users to `/` and returns `null` until auth state resolves. The `app/admin/layout.jsx` wrapper is a server component with no `middleware.ts` backing it, so the guard is client-only — the server still delivers the full page HTML before JS fires.

The `api.js` 401 handler dispatches `auth:logout` and clears the token. The handler fires unconditionally: a failed login attempt (which also returns 401) will dispatch `auth:logout` and wipe any valid session held in the same tab.

---

<details>
<summary>Issues (4)</summary>

1. **Rate limiter after HTTPS redirect** — `UseRateLimiter()` is called after `UseHttpsRedirection()` in `Program.cs`. HTTP requests to `/api/auth/login` receive a redirect before the limiter counts them. Move `app.UseRateLimiter()` before `app.UseHttpsRedirection()`.

2. **Login 401 triggers logout event** — In `api.js`, the 401 branch dispatches `auth:logout` on every 401 response, including the login endpoint. A user who fails to log in will have their existing valid session cleared. Gate the dispatch with a path check: skip the event when the request path is `/api/auth/login`.

3. **Register, ForgotPassword, ResetPassword not rate-limited** — Only `Login` carries `[EnableRateLimiting("login")]`. `Register`, `ForgotPassword`, and `ResetPassword` are unannotated `[AllowAnonymous]` endpoints. Add a separate fixed-window limiter (e.g. 10 req/min) and apply it to these three actions.

4. **Admin guard is client-only** — `views/admin/Layout.jsx` redirects unauthenticated users, but `app/admin/layout.jsx` is a Next.js server component with no `middleware.ts` backing it. A direct GET to any `/admin/*` route returns the full HTML to the client before the JS guard fires. Add a Next.js `middleware.ts` at `apps/fe/src/middleware.ts` that checks the presence of the auth cookie/token and redirects server-side on `/admin` routes.

</details>

---

<details>
<summary>Details</summary>

## Rate limiter pipeline position

`Program.cs` registers the `FixedWindowLimiter` named `"login"` correctly (5 req/min, queue 0, 429 on rejection) and `AuthController.Login` carries `[EnableRateLimiting("login")]`. The problem is ordering in the pipeline:

```
app.UseHttpsRedirection();   // line ~160
app.UseRateLimiter();        // line ~162
```

A POST to `http://localhost/api/auth/login` receives a 307 redirect to the HTTPS URL. That redirect is produced by `UseHttpsRedirection` before `UseRateLimiter` sees the request, so it is never counted against the window. An attacker on an HTTP client can hammer the redirect indefinitely. Move `UseRateLimiter` before `UseHttpsRedirection` to close this gap.

## 401 handler incorrectly clears active session

In `api.js` the 401 branch (lines ~52–57) unconditionally removes the access token from `localStorage` and dispatches `auth:logout`:

```js
if (response.status === 401) {
  if (typeof window !== "undefined") {
    window.localStorage.removeItem("cinemax.accessToken");
    window.dispatchEvent(new Event("auth:logout"));
  }
  throw new Error("Phiên đăng nhập hết hạn. Vui lòng đăng nhập lại.");
}
```

The `Login` action also returns 401 on bad credentials (`return Unauthorized(...)`). A user already logged in who opens the login modal and submits wrong credentials will have their valid session wiped mid-interaction. The fix is to exclude the login path from triggering the event — either check `path !== "/api/auth/login"` before dispatching, or have the login flow use a separate fetch that does not go through `api.request`.

## Unprotected anonymous endpoints

`Register`, `ForgotPassword`, and `ResetPassword` are `[AllowAnonymous]` with no rate-limit attribute. The audit plan identified brute-force on login as the primary concern and the fix targeted only that, but registration and password-reset flows are equally abusable: `Register` can be used to create thousands of accounts; `ForgotPassword` can be used to enumerate which emails exist (the response is intentionally ambiguous, but repeated calls still generate email queue load). Both need a limiter.

## Admin route client-side guard gap

Since `app/admin/layout.jsx` is a server component with no associated `middleware.ts`, the server delivers the full page HTML to any client that requests `/admin/*`. The JS guard in `views/admin/Layout.jsx` fires on the client after hydration — an unauthenticated user sees a blank render momentarily before the redirect, and a crawler or API client receives the full HTML unconditionally. For a server-enforced boundary, add a Next.js `middleware.ts` at `apps/fe/src/` that checks the auth token before serving any `/admin` route.

</details>

---

<details>
<summary>File map</summary>

| File | Change |
|---|---|
| `apps/api/BookingTicket/Program.cs` | Added rate limiter, CORS policy, security headers middleware, fixed health endpoint error leak |
| `apps/api/BookingTicket/Controllers/AuthController.cs` | Added `[EnableRateLimiting("login")]` on `Login` only |
| `apps/api/BookingTicket/Middleware/ExceptionHandlingMiddleware.cs` | Added `ILogger` parameter and catch-all `Exception` block |
| `apps/api/.../DbRevokedTokenRepository.cs` | New — DB-backed token revocation repository |
| `apps/api/.../ExpiredRevokedTokenCleanupService.cs` | New — hourly cleanup of expired revoked tokens |
| `apps/api/.../DependencyInjection.cs` | Swapped in-memory → DB revocation repo; registered cleanup hosted service |
| `apps/api/BookingTicket/appsettings.json` | Rotated JWT signing key; restricted `AllowedHosts` |
| `apps/fe/src/views/admin/Layout.jsx` | Added `useAuth` guard with redirect and null-render before auth resolves |
| `apps/fe/src/lib/api.js` | Added 401 branch that clears token and dispatches `auth:logout` |
| `apps/fe/src/context/AuthContext.jsx` | Added `useEffect` listening for `auth:logout` event |

Full diff: `git diff main` from `D:\CinemaX`

</details>
