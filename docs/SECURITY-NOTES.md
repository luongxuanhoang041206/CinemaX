# CinemaX — Security Notes

> Tài liệu này giải thích **các tính năng bảo mật đang hoạt động** trong dự án, được triển khai như thế nào, và những gì cần làm thêm khi deploy production.

---

## 1. Non-Root User

### Hiện trạng trong project
- **Backend Dockerfile** (`apps/api/BookingTicket/Dockerfile`): build hai stage. Stage runtime kết thúc bằng `USER $APP_UID` — ASP.NET Core base image tự tạo user không phải root, process chạy với user đó.
- **Frontend Dockerfile** (`apps/fe/Dockerfile`): stage cuối chạy `USER node`, thư mục `/app` được `chown node:node` trước khi switch user.
- Thư mục DataProtection Keys (`/home/app/.aspnet/DataProtection-Keys`) được tạo sẵn và chown cho `$APP_UID` để app có thể ghi mà không cần root.

### Cách đạt được
Trong Dockerfile, sau khi copy artifacts:
```dockerfile
# Backend
RUN chown -R $APP_UID:$APP_UID /app
USER $APP_UID

# Frontend
RUN chown -R node:node /app
USER node
```
Container sẽ bị từ chối nếu cố escalate privilege nhờ `no-new-privileges: true` trong docker-compose.

---

## 2. Secrets Security

### Hiện trạng trong project
| Secret | Cách lưu |
|--------|----------|
| JWT SigningKey | `appsettings.json` (gitignored) — production dùng Docker secret `/run/secrets/jwt_signing_key` |
| DB connection string | `appsettings.json` — password inject qua `/run/secrets/db_password` |
| Email credentials | `appsettings.json` — để trống, user tự điền |
| SePay API key | `appsettings.json` — để trống, user tự điền |

### Cách hoạt động
`Program.cs` đọc secret file khi khởi động:
```csharp
var jwtKeyPath = "/run/secrets/jwt_signing_key";
if (File.Exists(jwtKeyPath))
{
    var secret = File.ReadAllText(jwtKeyPath).Trim();
    // validate >= 32 chars, throw nếu không đủ
    builder.Configuration["Jwt:SigningKey"] = secret;
}
```

`docker-compose.yml` mount secret từ host:
```yaml
secrets:
  jwt_signing_key:
    file: ${HOME}/.cinemax-secrets/jwt_signing_key.txt
```

### Quy tắc gitignore
```
appsettings.json          ← file thật, không commit
appsettings.*.json        ← Development, Production, v.v.
!appsettings.example.json ← file mẫu, được commit
.env
.env.*
.env.docker
```

### Để đạt được hoàn toàn
1. Tạo thư mục secrets trên host: `mkdir ~/.cinemax-secrets`
2. Tạo file key: `openssl rand -base64 32 > ~/.cinemax-secrets/jwt_signing_key.txt`
3. Chmod: `chmod 600 ~/.cinemax-secrets/*`
4. Docker Swarm / Kubernetes: dùng `docker secret create` hoặc K8s `Secret` object thay vì file.

---

## 3. File System Hardening

### Hiện trạng trong project
Cấu hình trong `docker-compose.prod.yml`:
```yaml
services:
  api:
    read_only: true              # filesystem chỉ đọc
    tmpfs:
      - /tmp                     # thư mục tmp được phép ghi
    security_opt:
      - no-new-privileges:true   # process không thể leo thang đặc quyền
    cap_drop:
      - ALL                      # bỏ toàn bộ Linux capabilities

  fe:
    read_only: true
    tmpfs:
      - /tmp
      - /.next/cache             # Next.js cần ghi cache
    security_opt:
      - no-new-privileges:true
    cap_drop:
      - ALL
```

`.dockerignore` loại khỏi build context:
```
appsettings*.json
.env*
node_modules/
bin/
obj/
.next/
```

### Ý nghĩa
- `read_only: true`: nếu attacker RCE được vào container, không thể ghi webshell hay modify file.
- `cap_drop: ALL`: container không có quyền `CAP_NET_RAW`, `CAP_SYS_ADMIN`, v.v. — giảm attack surface.
- `no-new-privileges`: ngăn `setuid` binary leo thang thành root.

---

## 4. Network Security

### Hiện trạng trong project

#### CORS
`Program.cs` đăng ký policy tường minh:
```csharp
builder.Services.AddCors(options =>
{
    options.AddPolicy("FrontendPolicy", policy =>
        policy.WithOrigins("http://localhost:3000", "https://localhost:3000",
                           "http://localhost:3001", "https://localhost:3001")
              .AllowAnyHeader()
              .AllowAnyMethod()
              .AllowCredentials());
});
app.UseCors("FrontendPolicy"); // trước UseAuthentication
```
> **Cần làm thêm khi production**: thêm domain thật vào `WithOrigins(...)`, ví dụ `"https://cinemax.vn"`.

#### HTTPS
```csharp
app.UseRateLimiter();       // trước HTTPS redirect để đếm cả HTTP
app.UseHttpsRedirection();  // redirect HTTP → HTTPS
```

#### Rate Limiting
```csharp
// Login: 5 req/phút/IP
[EnableRateLimiting("login")]   // AuthController.Login
// Register / ForgotPassword / ResetPassword: 10 req/phút/IP
[EnableRateLimiting("anonymous")]
```
Vị trí `UseRateLimiter()` đặt **trước** `UseHttpsRedirection()` — quan trọng, không được đổi thứ tự.

#### Security Headers
Middleware inline trong `Program.cs`:
```
X-Content-Type-Options: nosniff
X-Frame-Options: DENY
Referrer-Policy: strict-origin-when-cross-origin
X-XSS-Protection: 1; mode=block
```

#### AllowedHosts
`appsettings.json`: `"localhost;127.0.0.1"` — production cần đổi thành domain thật.

---

## 5. Security Verification

### JWT
- Algorithm: **HS256** (`HmacSha256`)
- Key: tối thiểu 32 bytes, startup throw nếu ngắn hơn
- Issuer + Audience validation: bật
- ClockSkew: 30 giây
- Lifetime: 30 phút (cấu hình qua `Jwt:AccessTokenMinutes`)

### Token Revocation (Logout)
- Mỗi JWT có claim `jti` (unique ID)
- Khi logout: ghi `jti` + `expiresAt` vào bảng `RevokedAccessTokens` (SQL Server)
- Mỗi request authenticated: `OnTokenValidated` gọi `IsRevokedAsync(jti)` — reject nếu đã revoke
- `ExpiredRevokedTokenCleanupService`: chạy mỗi giờ, xóa row hết hạn
- **Revocation tồn tại qua restart server** (dùng DB, không phải in-memory)

### Password
- **PBKDF2-SHA256**, 210.000 iterations, 16-byte random salt, 32-byte output
- Constant-time compare (`CryptographicOperations.FixedTimeEquals`)
- Format: `pbkdf2-sha256$210000$<base64-salt>$<base64-hash>`

### Role-Based Authorization
- Admin endpoints: `[Authorize(Roles = "Admin")]` hoặc `"Admin,Staff"` trên toàn bộ controller
- `OnTokenValidated` kiểm tra `user.IsActive` — tài khoản bị khóa bị từ chối dù token còn hạn

### Exception Handling
- `ExceptionHandlingMiddleware` catch tất cả `Exception`
- Log đầy đủ server-side, trả về client: `{"message": "Đã xảy ra lỗi hệ thống. Vui lòng thử lại sau."}`
- Không bao giờ trả `ex.Message`, stack trace, hoặc internal detail ra ngoài

### Admin Route Guard
- **Server-side** (`apps/fe/src/middleware.ts`): kiểm tra cookie `cinemax.isLoggedIn=1` trên mọi route `/admin/*` trước khi JS chạy. Cookie được set khi login, xóa khi logout.
- **Client-side** (`views/admin/Layout.jsx`): kiểm tra `isAdmin` từ `AuthContext`, redirect về `/` nếu không phải Admin.
- **API level**: backend vẫn enforce `[Authorize(Roles="Admin")]` — lớp bảo vệ cuối cùng.

### Frontend 401 Handling
`api.js` khi nhận 401 từ bất kỳ endpoint nào **ngoại trừ** `/api/auth/login`:
1. Xóa token khỏi `localStorage`
2. Dispatch event `auth:logout`
3. `AuthContext` nghe event này → `setUser(null)` → redirect về `/`

---

## Những gì chưa làm (defer)

| Vấn đề | Lý do chưa làm |
|--------|---------------|
| JWT trong `localStorage` (XSS risk) | Cần refactor toàn bộ auth flow sang `httpOnly` cookie — để riêng |
| Refresh token | Cần bảng `RefreshTokens` + endpoint mới — để riêng |
| Middleware.ts chỉ check cookie, không check role | Cookie không chứa role claim; để check role cần JWT trong cookie |
| Input validation trên tất cả request DTO | Cần rà soát từng DTO trong Application layer |
| Production CORS origins | Chưa có domain thật để điền |
| `Register` trả về full user object | Minor info disclosure, fix sau |

---

*Cập nhật lần cuối sau commit `1354c54`*
