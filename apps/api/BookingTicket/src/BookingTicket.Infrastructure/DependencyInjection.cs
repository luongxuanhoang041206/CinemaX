using BookingTicket.Application.Abstractions.Persistence;
using BookingTicket.Infrastructure.Persistence.Repositories;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using BookingTicket.Application.Abstractions.Identity;
using BookingTicket.Infrastructure.Identity;
using ScaffoldedDbContext = BookingTicket.Infrastructure.Persistence.Scaffolded.AppDbContext;
using BookingTicket.Application.Features.Admin.Bookings;
using BookingTicket.Application.Features.Client.Bookings;
using BookingTicket.Infrastructure.BackgroundJobs;
namespace BookingTicket.Infrastructure;
// DB duoc cau hinh trong nay
public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddDbContext<ScaffoldedDbContext>(options =>
            options.UseSqlServer(configuration.GetConnectionString("DefaultConnection")));

        services.AddScoped<IMovieRepository, MovieRepository>();
        services.AddScoped<IGenreRepository, GenreRepository>();
        services.AddScoped<ICinemaRepository, CinemaRepository>();
        services.AddScoped<IRoomRepository, RoomRepository>();
        services.AddScoped<ISeatRepository, SeatRepository>();
        services.AddScoped<IShowtimeRepository, ShowtimeRepository>();
        services.AddScoped<IFnbRepository, FnbRepository>();
        services.AddScoped<IBookingRepository, BookingRepository>();
        services.AddScoped<IPromotionRepository, PromotionRepository>();
        services.AddScoped<IPaymentRepository, PaymentRepository>();
        services.AddScoped<ITicketRepository, TicketRepository>();
        services.AddScoped<IOperationsRepository, OperationsRepository>();
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IUserManagementRepository, UserManagementRepository>();
        services.AddScoped<IPasswordResetTokenRepository, PasswordResetTokenRepository>();
        services.AddScoped<IRevokedTokenRepository, DbRevokedTokenRepository>();

        services.AddScoped<IPasswordHasher, BCryptPasswordHasher>();
        services.AddScoped<ITokenService, JwtTokenService>();
        services.AddScoped<IEmailSender, EmailSender>();
        services.AddScoped<ICurrentUserService, CurrentUserService>();

        services.AddHttpContextAccessor();
        services.AddHostedService<ExpiredBookingCleanupService>();
        services.AddHostedService<ExpiredRevokedTokenCleanupService>();
        return services;
    }
}
