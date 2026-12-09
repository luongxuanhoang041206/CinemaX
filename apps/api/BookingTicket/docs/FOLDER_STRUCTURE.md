# Cấu trúc thư mục BookingTicket

Tài liệu này tóm tắt cấu trúc hiện tại của backend `BookingTicket` và trách nhiệm chính của từng thư mục.

## 1. Sơ đồ tổng quan

```text
BookingTicket/
├── Controllers/
├── Middleware/
├── Properties/
├── docs/
├── src/
│   ├── BookingTicket.Domain/
│   ├── BookingTicket.Application/
│   └── BookingTicket.Infrastructure/
├── Program.cs
├── appsettings.json
├── appsettings.Development.json
├── BookingTicket.csproj
└── BookingTicket.slnx
```

## 2. Luồng phụ thuộc giữa các project

```text
BookingTicket (API)
├── BookingTicket.Application
└── BookingTicket.Infrastructure
	├── BookingTicket.Application
	└── BookingTicket.Domain

BookingTicket.Application
└── BookingTicket.Domain

BookingTicket.Domain
└── Không phụ thuộc project nào
```

Nguyên tắc chính: dependency đi từ lớp ngoài vào lớp trong. `Domain` không được phụ thuộc vào API, database, Entity Framework hoặc Infrastructure.

## 3. Project API — `BookingTicket/`

Đây là lớp Presentation và Composition Root của ứng dụng. Project này nhận HTTP request, cấu hình ứng dụng và ghép các dependency thông qua Dependency Injection.

### Các thư mục và file chính

- `Controllers/`: Nhận HTTP request và gọi các handler ở Application.
  - `Admin/`: API quản trị phim, thể loại, rạp, phòng và đồ ăn/thức uống.
  - `Client/`: API dành cho client để xem phim, rạp và đồ ăn/thức uống.
  - `WeatherForecastController.cs`: Controller mẫu được tạo từ template.
- `Middleware/`: Các middleware dùng chung cho pipeline HTTP.
  - `ExceptionHandlingMiddleware.cs`: Xử lý exception tập trung.
- `Program.cs`: Entry point, đăng ký controller, Application, Infrastructure, middleware, database health check và endpoint.
- `appsettings.json`: Cấu hình mặc định, bao gồm connection string và các thiết lập ứng dụng.
- `appsettings.Development.json`: Cấu hình riêng cho môi trường Development.
- `Properties/launchSettings.json`: Cấu hình chạy local trong Visual Studio hoặc `dotnet run`.
- `BookingTicket.http`: Các request mẫu để kiểm tra API.

Controller chỉ nên xử lý transport-level concerns như đọc request, gọi handler và trả response; không đặt logic nghiệp vụ phức tạp trong controller.

## 4. Domain — `src/BookingTicket.Domain/`

Domain chứa các khái niệm và quy tắc nghiệp vụ cốt lõi. Layer này độc lập với database, HTTP, EF Core và các framework bên ngoài.

- `Entities/`: Các domain entity.
  - `Movie.cs`: Entity phim.
- `Enums/`: Các enum nghiệp vụ.
  - `MovieStatus.cs`: Trạng thái của phim.
- `Exceptions/`: Các exception nghiệp vụ dùng chung.
  - `AppExceptions.cs`.
- `Class1.cs`: File mẫu còn lại từ lúc tạo class library, hiện chưa chứa logic nghiệp vụ.

Khi thêm nghiệp vụ mới, các entity, value object, domain rule hoặc domain event nên được đặt ở layer này nếu chúng không phụ thuộc vào công nghệ bên ngoài.

## 5. Application — `src/BookingTicket.Application/`

Application chứa các use case và abstraction mà use case cần. Layer này điều phối nghiệp vụ nhưng không trực tiếp biết cách truy cập database hoặc xử lý HTTP.

- `Features/Admin/`: Use case dành cho khu vực quản trị.
  - `Cinemas/`: Handler và request cho rạp.
  - `Fnb/`: Handler và request cho đồ ăn/thức uống.
  - `Genres/`: Handler và request cho thể loại.
  - `Movies/`: Handler và request cho phim.
  - `Rooms/`: Handler và contract cho phòng chiếu.
- `Features/Client/`: Use case dành cho client.
  - `Cinemas/`: Handler lấy thông tin rạp.
  - `Fnb/`: Handler lấy thông tin đồ ăn/thức uống.
  - `Movies/`: Handler lấy thông tin phim.
- `Features/Shared/`: DTO và kiểu dùng chung giữa nhiều feature.
  - `Common/PageResult.cs`: Kết quả phân trang.
  - `Contracts/CatalogDtos.cs`: DTO cho dữ liệu catalog.
- `Abstractions/Persistence/`: Các interface repository do Application định nghĩa.
  - `IMovieRepository`, `IGenreRepository`, `ICinemaRepository`, `IRoomRepository`, `IFnbRepository`.
- `DependencyInjection.cs`: Đăng ký các handler của Application vào DI container.
- `Class1.cs`: File mẫu còn lại từ lúc tạo class library, hiện chưa chứa logic nghiệp vụ.

Application gọi repository thông qua interface. Implementation cụ thể của các interface này nằm ở Infrastructure.

## 6. Infrastructure — `src/BookingTicket.Infrastructure/`

Infrastructure chứa các chi tiết kỹ thuật bên ngoài như Entity Framework Core, SQL Server, DbContext và implementation của repository.

- `Entities/Scaffolded/`: Các entity được scaffold từ database.
  - Bao gồm các bảng như `Movie`, `Cinema`, `Room`, `Showtime`, `Seat`, `Booking`, `Ticket`, `User`, `Payment`, `FoodItem` và các bảng liên quan.
- `Persistence/`: Thành phần truy cập dữ liệu.
  - `AppDbContext.cs`: DbContext dùng cho phần persistence hiện tại.
  - `Scaffolded/AppDbContext.cs`: DbContext được scaffold từ database.
  - `Repositories/`: Implementation của các interface repository từ Application.
	- `MovieRepository.cs`
	- `GenreRepository.cs`
	- `CinemaRepository.cs`
	- `RoomRepository.cs`
	- `FnbRepository.cs`
- `DependencyInjection.cs`: Đăng ký DbContext và repository implementation, đồng thời cấu hình SQL Server.
- `Class1.cs`: File mẫu còn lại từ lúc tạo class library, hiện chưa chứa logic nghiệp vụ.

Infrastructure có thể tham chiếu Application và Domain, nhưng Domain không được tham chiếu ngược lại Infrastructure.

## 7. `docs/`

Chứa tài liệu kỹ thuật của project.

- `ARCHITECTURE.md`: Quyết định và nguyên tắc Clean Architecture.
- `ROADMAP.md`: Định hướng các bước phát triển tiếp theo.
- `FOLDER_STRUCTURE.md`: Tài liệu này, mô tả cấu trúc thư mục hiện tại.

## 8. Quy ước đặt code

- Logic nghiệp vụ cốt lõi đặt trong `Domain`.
- Use case, handler, DTO, request và abstraction đặt trong `Application`.
- Truy cập database và implementation repository đặt trong `Infrastructure`.
- Controller, middleware, cấu hình và DI composition đặt trong project API.
- Không đặt logic nghiệp vụ trực tiếp trong controller.
- Không để `Domain` phụ thuộc vào `Application`, `Infrastructure` hoặc ASP.NET Core.
- Tạo thư mục mới khi có file đầu tiên cần đặt vào đó, tránh tạo sẵn các folder rỗng.
