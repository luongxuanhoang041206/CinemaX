# CinemaX Backend Roadmap (`BookingTicket`)

> **Lưu ý:** Roadmap này được xây dựng dựa trên **toàn bộ 26 entity đã scaffold từ SQL Server** (`Entities/Scaffolded/`) và **kiến trúc Clean Architecture (Admin / Client / Shared)** hiện tại của project.

---

## Trạng thái hiện tại (Đã xong)

- [x] **Kiến trúc nền**: Clean Architecture 4 layer (`Domain`, `Application`, `Infrastructure`, `API`), tách `Features/Admin`, `Features/Client`, `Features/Shared`, `Controllers/Admin`, `Controllers/Client`, `ExceptionHandlingMiddleware`.
- [x] **Movies & Genres**: Client list (search, filter `status`/`genreId`, paging), `now-showing`, `coming-soon`, `genres`, detail; Admin CRUD + search + gắn thể loại.
- [x] **Cinemas & Rooms**: Client xem danh sách & chi tiết rạp `IsActive`; Admin CRUD rạp và phòng chiếu.
- [x] **Food & Combos (F&B)**: Client xem menu, categories, foods, combos (kèm alias `/api/foods`, `/api/combos`); Admin CRUD + toggle bật/tắt bán.

---

## Lộ trình tiếp theo đến khi hoàn thiện

### Phase 1: Authentication & Authorization (Ưu tiên số 1)
> Cần làm trước để khóa toàn bộ `/api/admin/*` và xác định `UserId` cho luồng đặt vé.

- **Entities liên quan**: `User`, `PasswordResetToken`
- **Shared (`Features/Shared/Authentication/`)**:
  - `POST /api/auth/register` — đăng ký tài khoản (`Customer`), hash password (BCrypt/PBKDF2).
  - `POST /api/auth/login` — đăng nhập, cấp JWT Access Token (kèm `UserId`, `Role`).
  - `GET /api/auth/me` — lấy thông tin user đang đăng nhập.
  - `POST /api/auth/forgot-password` & `POST /api/auth/reset-password` — tạo/kiểm tra `PasswordResetToken`.
- **Bảo mật**:
  - Cấu hình JWT Bearer Authentication trong `Program.cs` / `Infrastructure/Identity/`.
  - Gắn `[Authorize(Roles = "Admin")]` lên toàn bộ `Controllers/Admin/*`.
  - Gắn `[Authorize]` lên các endpoint Client cần đăng nhập (đặt vé, thanh toán, review, lịch sử vé).

---

### Phase 2: Seats & Showtimes (Ghế & Lịch chiếu)
> Khung xương để khách chọn phòng, giờ chiếu và sơ đồ ghế.

- **Entities liên quan**: `Seat`, `Showtime`, `ShowtimeSeat`
- **Admin (`Features/Admin/Seats/`, `Features/Admin/Showtimes/`)**:
  - **Seats**: Sinh sơ đồ ghế hàng loạt theo phòng (`RoomId`, `SeatRow`, `SeatNumber`, `SeatType` Normal/VIP/Couple), cập nhật loại ghế / bật tắt `IsActive`.
  - **Showtimes**: CRUD suất chiếu (`MovieId`, `RoomId`, `ShowDate`, `StartTime`, `BasePrice`, `VipMultiplier`), kiểm tra trùng giờ chiếu trong cùng phòng, tự động sinh `ShowtimeSeats` cho từng ghế active của phòng.
- **Client (`Features/Client/Showtimes/`)**:
  - `GET /api/client/showtimes` — lọc theo `movieId`, `cinemaId`, `date`.
  - `GET /api/client/showtimes/{id}/seats` — trả sơ đồ ghế + trạng thái (`Available`, `Held`, `Booked`) của suất chiếu.

---

### Phase 3: Seat Hold & Booking (Giữ ghế & Tạo đơn đặt vé)
> Nghiệp vụ cốt lõi, cần xử lý transaction & concurrency (tránh 2 người đặt trùng 1 ghế).

- **Entities liên quan**: `Booking`, `BookingDetail`, `BookingFood`, `BookingCombo`, `ShowtimeSeat`
- **Client (`Features/Client/Bookings/`)**:
  - **Giữ ghế tạm thời** (`POST /api/client/showtimes/{id}/hold-seats`): đổi `ShowtimeSeat.Status = "Held"`, set `HeldUntil` (vd +10 phút), dùng transaction / optimistic check tránh race condition.
  - **Tạo đơn đặt vé** (`POST /api/client/bookings`): tính tổng tiền ghế + đồ ăn (`BookingFood`) + combo (`BookingCombo`), tạo `Booking` (`Status = "Pending"`, `ExpiresAt`), gắn `BookingId` vào `ShowtimeSeat`.
  - **Xem đơn & Hủy đơn**: `GET /api/client/bookings/my`, `GET /api/client/bookings/{id}`, `POST /api/client/bookings/{id}/cancel` (nhả ghế nếu đang `Pending`).
- **Background Job (Infrastructure)**:
  - HostedService định kỳ giải phóng `ShowtimeSeat` hết hạn `HeldUntil` và hủy `Booking` quá hạn `ExpiresAt`.
- **Admin (`Features/Admin/Bookings/`)**:
  - Xem danh sách đơn đặt vé (lọc theo ngày, trạng thái, rạp), chi tiết đơn.

---

### Phase 4: Promotions & Payments (Khuyến mãi & Thanh toán)
> Hoàn tất thanh toán và xuất vé.

- **Entities liên quan**: `Promotion`, `PromotionRedemption`, `Payment`, `BankTransaction`
- **Admin (`Features/Admin/Promotions/`)**:
  - CRUD mã khuyến mãi (`Code`, điều kiện áp dụng, hạn dùng, số lượt tối đa).
- **Client (`Features/Client/Payments/`, `Features/Client/Promotions/`)**:
  - Validate / áp dụng mã giảm giá vào `Booking` (`PromotionRedemption` với trạng thái `Reserved` -> `Redeemed`).
  - Tạo giao dịch thanh toán (`Payment`), xử lý webhook/callback ngân hàng (`BankTransaction`), cập nhật `Booking.Status = "Paid"` và `ShowtimeSeat.Status = "Booked"`.

---

### Phase 5: Tickets & Check-in (Xuất vé QR & Soát vé tại rạp)
- **Entities liên quan**: `Ticket`, `TicketCheckInLog`
- **Client**:
  - Tự động sinh `Ticket` (mã `TicketCode`, `Qrtoken`) ngay khi thanh toán thành công.
  - `GET /api/client/tickets/my` & `GET /api/client/bookings/{id}/tickets`.
- **Staff / Admin (`Features/Admin/Tickets/`)**:
  - `POST /api/admin/tickets/check-in` — quét QR/mã vé, kiểm tra hợp lệ/chưa sử dụng, đổi trạng thái vé và ghi `TicketCheckInLog`.

---

### Phase 6: Reviews, Users, CMS & Dashboard (Hoàn thiện hệ thống)
- **Reviews (`Features/Client/Reviews/`)**:
  - Client xem đánh giá theo phim, viết/sửa/xóa đánh giá (`UserId` + `MovieId` unique, kiểm tra đã mua vé nếu cần).
- **Admin Users (`Features/Admin/Users/`)**:
  - Quản lý danh sách user, khóa/mở khóa (`IsActive`), phân quyền `Role`.
- **Admin Dashboard & Audit (`Features/Admin/Dashboard/`)**:
  - Thống kê doanh thu, số vé bán theo ngày/phim/rạp.
  - Xem `AuditLog`, cấu hình `SystemSetting`, quản lý nội dung `WebsiteContent`.

---

### Checklist Kỹ thuật trước khi Production
1. Viết Unit/Integration Test cho luồng giữ ghế, tính tiền, thanh toán và check-in.
2. Dọn các file demo cũ (`Domain/Entities/Movie.cs`, `Infrastructure/Persistence/AppDbContext.cs`, `WeatherForecast*`).
3. Thêm Healthcheck + Logging chuẩn + CORS cho Next.js frontend.
