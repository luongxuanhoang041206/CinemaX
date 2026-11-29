using BookingTicket.Application.Abstractions;
using BookingTicket.Application.Movies;
using BookingTicket.Domain.Entities;
using BookingTicket.Infrastructure.Persistence;
using BookingTicket.Infrastructure.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Demo: mặc định dùng InMemory để chạy luồng get film ngay, không cần SQL Server.
// Đổi "UseInMemoryDatabase": false trong appsettings.json để dùng SQL Server thật.
var useInMemory = builder.Configuration.GetValue<bool>("UseInMemoryDatabase", true);
builder.Services.AddDbContext<AppDbContext>(options =>
{
    if (useInMemory)
        options.UseInMemoryDatabase("MovieBookingDemo");
    else
        options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection"));
});
// Add services to the container.

builder.Services.AddControllers();
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();

// Composition Root: API chọn implementation cụ thể cho interface của Application.
builder.Services.AddScoped<IMovieRepository, MovieRepository>();
builder.Services.AddScoped<GetMovieQueryHandler>();

var app = builder.Build();

// Demo/learning: tạo bảng + 1 phim mẫu nếu DB chưa có (không dùng cho production).
using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    db.Database.EnsureCreated();

    if (!db.Movies.Any())
    {
        db.Movies.Add(new Movie
        {
            Title = "Inception",
            Year = 2010,
            Director = "Christopher Nolan"
        });
        db.SaveChanges();
    }
}

app.MapGet("/api/health/database", async (AppDbContext db) =>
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

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();
