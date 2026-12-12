using BookingTicket.Application.Features.Client.Bookings;
using BookingTicket.Application.Features.Shared.Common;
using System;
using System.Collections.Generic;
using System.Text;

namespace BookingTicket.Application.Abstractions.Persistence
{
    public interface IBookingRepository
    {
        Task<HoldSeatsResponse> HoldSeatsAsync(
        int userId,
        int showtimeId,
        HoldSeatsRequest request,
        CancellationToken ct = default);

        Task<BookingDto> CreateAsync(
            int userId,
            CreateBookingRequest request,
            CancellationToken ct = default);

        Task<PageResult<BookingDto>> ListMineAsync(
            int userId,
            int page,
            int pageSize,
            CancellationToken ct = default);

        Task<BookingDto?> GetMineAsync(
            int userId,
            int bookingId,
            CancellationToken ct = default);

        Task<bool> CancelMineAsync(
            int userId,
            int bookingId,
            CancellationToken ct = default);

        Task<PageResult<BookingDto>> AdminListAsync(
            AdminBookingFilter filter,
            CancellationToken ct = default);

        Task<BookingDto?> AdminGetAsync(
            int bookingId,
            CancellationToken ct = default);

        Task<int> ExpirePendingAsync(
            DateTime nowUtc,
            CancellationToken ct = default);
    }
}
