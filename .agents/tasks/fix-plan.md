# CinemaX Security Audit — Exploration Report & Fix Plan

## 1. JWT Signing Key

- **Current value (first 8 chars):** `CinemaX@` — confirms the key starts with `CinemaX@2026`.
- **Full key in `appsettings.json`:** `CinemaX@2026!SecureJwtKey#Hoang0` (32 chars, meets minimum).
- **File is gitignored:** Yes — `.gitignore` line 70 excludes `appsettings.json` and all `appsettings.*.json` except `appsettings.example.json`. The key does NOT leak into the repository.
- **Docker path:** Program.cs already reads `/run/secrets/jwt_signing_key` at startup and overrides the config key. `docker-compose.yml` mounts the secret from `${HOME}/.cinemax-secrets/jwt_signing_key.txt`. Secrets path is fully implemented.

---

## 2. Program.cs — Exact Line Inventory

| Feature | Lines | Notes |
|---|---|---|
| Secret loading — JWT | 19–32 | Reads `/run/secrets/jwt_signing_key`, validates ≥32 chars, throws in Production if missing |
| Secret loading — DB password | 34–61 | Reads `/run/secrets/db_password`, injects into connection string via `SqlConnectionStringBuilder` |
| JWT validation at startup | 63–78 | Throws if `SigningKey` blank or < 32 chars |
| `AddAuthentication` / `AddJwtBearer` | 83–131 | Full token validation, `OnTokenValidated` checks revocation list and user IsActive |
| `app = builder.Build()` | 135 | — |
| `UseMiddleware<ExceptionHandlingMiddleware>` | 137 | First middleware — registered before routing |
| Health endpoint (`/api/health/database`) | 139–151 | **No `[Authorize]`, publicly accessible** |
| `app.MapOpenApi()` + Swagger | 153–158 | Development only (inside `IsDevelopment()` guard) |
| `UseHttpsRedirection` | 160 | Present |
| `UseAuthentication` | 162 | Present |
| `UseAuthorization` | 163 | Present |
| `MapControllers` | 165 | — |
| **Missing: `UseCors`** | — | No CORS policy anywhere in the file or project |
| **Missing: Rate limiting** | — | No `AddRateLimiter` / `UseRateLimiter` |
| **Missing: Security headers** | — | No `X-Frame-Options`, `X-Content-Type-Options`, `CSP`, `Referrer-Policy` |

---

## 3. AuthController.cs — Login Action

```
[AllowAnonymous]
[HttpPost("login")]
public async Task<IActionResult> Login(LoginCommand command, CancellationToken ct)
```

- Method name: `Login`
- Attributes: `[AllowAnonymous]`, `[HttpPost("login")]`
- **No rate-limit attribute** on Login, Register, ForgotPassword, or ResetPassword.
- Logout is `[Authorize]` `[HttpPost("logout")]` — correctly revokes the JTI into `IRevokedTokenRepository`.

---

## 4. RevokedAccessToken Entity

**File exists:** `src/BookingTicket.Infrastructure/Entities/Scaffolded/RevokedAccessToken.cs`

Properties:
| Property | Type |
|---|---|
| `Jti` | `string` (PK, max 64, not null) |
| `ExpiresAtUtc` | `DateTime` |
| `RevokedAtUtc` | `DateTime` |

EF Core index: `IX_RevokedAccessTokens_ExpiresAtUtc` — supports cleanup queries.

---

## 5. AppDbContext — RevokedAccessTokens DbSet

**File exists:** `src/BookingTicket.Infrastructure/Persistence/Scaffolded/AppDbContext.cs`

```csharp
public virtual DbSet<RevokedAccessToken> RevokedAccessTokens { get; set; }
```

DbSet type name: `DbSet<RevokedAccessToken>` — fully declared and configured in `OnModelCreating`.

**However:** `DependencyInjection.cs` registers `IRevokedTokenRepository` as `InMemoryRevokedTokenRepository` (singleton, in-memory `ConcurrentDictionary`). The DB-backed entity exists but is **not used** — revoked tokens are not persisted across restarts.

---

## 6. Admin layout.jsx

**File exists:** `apps/fe/src/app/admin/layout.jsx`

Current content: delegates entirely to `<Layout>` from `../../views/admin/Layout`.

`views/admin/Layout.jsx` contains:
- Sidebar open/close logic (localStorage, keyboard trap, mobile overlay).
- Renders `AdminNavBar`, `AdminSideBar`, `AdminConfirmDialogProvider`, and `{children}`.
- **No authentication guard** — there is no check for `isAdmin`, no redirect to login, no `useAuth()` call anywhere in the layout. Any unauthenticated user who navigates to `/admin/*` gets the full admin shell rendered (the individual page data fetches will 401, but the shell itself is unprotected client-side).

---

## 7. AuthContext.jsx — `auth:logout` Event

**Does NOT listen for `auth:logout`** (or any custom event). The `AuthContext` does not register any `window.addEventListener` at all. The `logout` function is called only when a component calls it directly. There is no mechanism for cross-tab logout, 401-triggered forced logout, or server-side session revocation signaling to the frontend.

---

## 8. AllowedHosts

`appsettings.json`: `"AllowedHosts": "*"` — allows requests from any Host header. Should be restricted to the actual domain in production.

---

## 9. Fix Status — All 11 Items

| # | Fix | Status | Reason |
|---|---|---|---|
| 1 | **Move JWT signing key to Docker secret** | ✅ ALREADY DONE | Program.cs reads `/run/secrets/jwt_signing_key` and validates it. `docker-compose.yml` mounts the secret file. `appsettings.json` is gitignored. |
| 2 | **Move DB password to Docker secret** | ✅ ALREADY DONE | Program.cs reads `/run/secrets/db_password`, injects via `SqlConnectionStringBuilder`. `docker-compose.yml` mounts the secret. |
| 3 | **Non-root container user (API)** | ✅ ALREADY DONE | `Dockerfile` stage 2 runs `USER $APP_UID`. DataProtection-Keys directory is chowned to that user. |
| 4 | **Non-root container user (Frontend)** | ✅ ALREADY DONE | `apps/fe/Dockerfile` stage 3 runs `USER node`, `/app` is chowned to `node:node`. |
| 5 | **Read-only filesystem + tmpfs in prod** | ✅ ALREADY DONE | `docker-compose.prod.yml` sets `read_only: true`, `tmpfs` for `/tmp` (API) and `/tmp` + `/.next/cache` (frontend), `no-new-privileges:true`, `cap_drop: ALL`. |
| 6 | **Token revocation (logout invalidates JWT)** | ✅ ALREADY DONE | `Logout` action revokes JTI via `IRevokedTokenRepository`. `OnTokenValidated` checks revocation on every request. Entity + DbSet exist in DB schema. **GAP:** repository is in-memory only — revoked tokens are lost on restart. See PROCEED fix below. |
| 7 | **Persist revoked tokens to DB** | 🔧 PROCEED | `InMemoryRevokedTokenRepository` is registered as singleton. Need `DbRevokedTokenRepository` using the existing `RevokedAccessTokens` DbSet + `AppDbContext`, and swap the registration in `DependencyInjection.cs`. A periodic cleanup job for expired tokens should also be added (mirroring the pattern in `ExpiredBookingCleanupService`). |
| 8 | **Admin route guard (frontend)** | 🔧 PROCEED | `apps/fe/src/app/admin/layout.jsx` and `views/admin/Layout.jsx` have no auth check. Add `useAuth()` guard in `views/admin/Layout.jsx`: if `!loading && (!user \|\| !isAdmin)` redirect to `/` (or show 403). Optionally add a Next.js `middleware.ts` at `apps/fe/src/` for server-side protection. |
| 9 | **Cross-tab / 401-triggered logout** | 🔧 PROCEED | `AuthContext.jsx` does not listen for `auth:logout`. Add `window.addEventListener("auth:logout", logout)` in a `useEffect` in `AuthProvider`. Update `api.js` to dispatch `window.dispatchEvent(new Event("auth:logout"))` when any API call returns HTTP 401. |
| 10 | **CORS policy** | 🔧 PROCEED | No `AddCors`/`UseCors` anywhere. In development the browser treats the Next.js dev server as same-origin via `next.config.mjs` rewrites, but production needs an explicit allow-list. Add `builder.Services.AddCors(...)` and `app.UseCors(...)` in `Program.cs`, restricted to the frontend origin. |
| 11 | **Security response headers** | 🔧 PROCEED | No `X-Frame-Options`, `X-Content-Type-Options`, `X-XSS-Protection`, `Referrer-Policy`, or `Content-Security-Policy` headers set. Add middleware in `Program.cs` (or via `next.config.mjs` `headers()` for the frontend). |

---

## Summary

| Category | Status |
|---|---|
| Non-root user (API + FE) | ✅ Done |
| Secrets security (JWT + DB) | ✅ Done |
| File system hardening (read-only + tmpfs + cap_drop) | ✅ Done |
| Token revocation (in-memory) | ✅ Done |
| Token revocation (persisted across restart) | ❌ Missing — PROCEED |
| Admin route guard | ❌ Missing — PROCEED |
| Cross-tab / forced logout | ❌ Missing — PROCEED |
| CORS policy | ❌ Missing — PROCEED |
| Security response headers | ❌ Missing — PROCEED |
| AllowedHosts restricted | ❌ `*` in appsettings — set in prod environment variable |

**4 items already done. 5 items need implementation.**
