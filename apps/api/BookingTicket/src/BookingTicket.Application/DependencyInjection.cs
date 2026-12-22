using BookingTicket.Application.Features.Admin.Bookings;
using BookingTicket.Application.Features.Admin.Tickets;
using BookingTicket.Application.Features.Admin.Users;
using BookingTicket.Application.Features.Admin.Dashboard;
using BookingTicket.Application.Features.Client.Tickets;
using BookingTicket.Application.Features.Admin.Cinemas;
using BookingTicket.Application.Features.Admin.Fnb;
using BookingTicket.Application.Features.Admin.Genres;
using BookingTicket.Application.Features.Admin.Movies;
using BookingTicket.Application.Features.Admin.Promotions;
using BookingTicket.Application.Features.Admin.Rooms;
using BookingTicket.Application.Features.Admin.Seats;
using BookingTicket.Application.Features.Admin.Showtimes;
using BookingTicket.Application.Features.Client.Bookings;
using BookingTicket.Application.Features.Client.Cinemas;
using BookingTicket.Application.Features.Client.Fnb;
using BookingTicket.Application.Features.Client.Movies;
using BookingTicket.Application.Features.Client.Promotions;
using BookingTicket.Application.Features.Client.Payments;
using BookingTicket.Application.Features.Client.Showtimes;
using BookingTicket.Application.Features.Shared.Authentication.Commands.ForgotPassword;
using BookingTicket.Application.Features.Shared.Authentication.Commands.Login;
using BookingTicket.Application.Features.Shared.Authentication.Commands.Register;
using BookingTicket.Application.Features.Shared.Authentication.Commands.ResetPassword;
using BookingTicket.Application.Features.Shared.Authentication.Queries.GetMe;
using Microsoft.Extensions.DependencyInjection;

namespace BookingTicket.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        // Admin handlers
        services.AddScoped<AdminBookingHandler>();
        services.AddScoped<AdminMovieHandler>();
        services.AddScoped<AdminGenreHandler>();
        services.AddScoped<AdminCinemaHandler>();
        services.AddScoped<AdminRoomHandler>();
        services.AddScoped<AdminSeatHandler>();
        services.AddScoped<AdminShowtimeHandler>();
        services.AddScoped<AdminFnbHandler>();
        services.AddScoped<AdminPromotionHandler>();
        services.AddScoped<AdminTicketHandler>();
        services.AddScoped<AdminOperationsHandler>();
        services.AddScoped<AdminUsersHandler>();
        services.AddScoped<ClientTicketHandler>();

        // Client handlers
        services.AddScoped<ClientBookingHandler>();
        services.AddScoped<ClientMovieHandler>();
        services.AddScoped<ClientShowtimeHandler>();
        services.AddScoped<ClientCinemaHandler>();
        services.AddScoped<ClientFnbHandler>();
        services.AddScoped<ClientPromotionHandler>();
        services.AddScoped<ClientPaymentHandler>();

        services.AddScoped<LoginHandler>();
        services.AddScoped<RegisterHandler>();
        services.AddScoped<ForgotPasswordHandler>();
        services.AddScoped<ResetPasswordHandler>();
        services.AddScoped<GetMeHandler>();

        return services;
    }
}
