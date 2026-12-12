using System;
using System.Collections.Generic;
using System.Text;

using BookingTicket.Application.Abstractions.Persistence;
using BookingTicket.Application.Features.Client.Bookings;
using BookingTicket.Application.Features.Shared.Common;

namespace BookingTicket.Application.Features.Admin.Bookings;

public sealed class AdminBookingHandler(IBookingRepository repository)
{
    public Task<PageResult<BookingDto>> ListAsync(
        AdminBookingFilter filter,
        CancellationToken ct = default) =>
        repository.AdminListAsync(
            filter with
            {
                Page = Math.Max(1, filter.Page),
                PageSize = Math.Clamp(filter.PageSize, 1, 100)
            },
            ct);

    public Task<BookingDto?> GetAsync(
        int bookingId,
        CancellationToken ct = default) =>
        repository.AdminGetAsync(bookingId, ct);
}