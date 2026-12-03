using BookingTicket.Application.Abstractions;
using BookingTicket.Application.Cinemas;
using BookingTicket.Application.Common;
using BookingTicket.Application.Fnb;
using BookingTicket.Application.Genres;
using BookingTicket.Application.Movies;
using BookingTicket.Application.Rooms;
using BookingTicket.Infrastructure.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;
using ScaffoldedDbContext = BookingTicket.Infrastructure.Persistence.Scaffolded.AppDbContext;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddDbContext<ScaffoldedDbContext>(options =>
    options.UseSqlServer(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddControllers();
builder.Services.AddOpenApi();

// Composition Root: đăng ký repository & handler theo từng module nghiệp vụ.
builder.Services.AddScoped<IMovieRepository, MovieRepository>();
builder.Services.AddScoped<MovieHandler>();

builder.Services.AddScoped<IGenreRepository, GenreRepository>();
builder.Services.AddScoped<GenreHandler>();

builder.Services.AddScoped<ICinemaRepository, CinemaRepository>();
builder.Services.AddScoped<CinemaHandler>();

builder.Services.AddScoped<IRoomRepository, RoomRepository>();
builder.Services.AddScoped<RoomHandler>();

builder.Services.AddScoped<IFnbRepository, FnbRepository>();
builder.Services.AddScoped<FnbHandler>();

builder.Services.AddAuthorization();

var app = builder.Build();

app.Use(async (context, next) =>
{
    try
    {
        await next();
    }
    catch (AppNotFoundException ex)
    {
        context.Response.StatusCode = StatusCodes.Status404NotFound;
        await context.Response.WriteAsJsonAsync(new { message = ex.Message });
    }
    catch (AppConflictException ex)
    {
        context.Response.StatusCode = StatusCodes.Status409Conflict;
        await context.Response.WriteAsJsonAsync(new { message = ex.Message });
    }
    catch (AppValidationException ex)
    {
        context.Response.StatusCode = StatusCodes.Status400BadRequest;
        await context.Response.WriteAsJsonAsync(new { message = ex.Message });
    }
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
        return Results.Problem(ex.Message);
    }
});

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

app.Run();
