using System;
using System.Collections.Generic;
using System.Text;
using BookingTicket.Application.Abstractions.Identity;
using BookingTicket.Application.Abstractions.Persistence;
using BookingTicket.Application.Features.Shared.Common;
using BookingTicket.Domain.Exceptions;

namespace BookingTicket.Application.Features.Client.Bookings;

public sealed class ClientBookingHandler(
    IBookingRepository repository,
    ICurrentUserService currentUser)
{
    private int RequireUserId() =>
        currentUser.UserId
        ?? throw new AppValidationException("Yêu cầu đăng nhập.");

    public Task<HoldSeatsResponse> HoldSeatsAsync(
        int showtimeId,
        HoldSeatsRequest request,
        CancellationToken ct = default) =>
        repository.HoldSeatsAsync(RequireUserId(), showtimeId, request, ct);

    public Task<BookingDto> CreateAsync(
        CreateBookingRequest request,
        CancellationToken ct = default) =>
        repository.CreateAsync(RequireUserId(), request, ct);

    public Task<PageResult<BookingDto>> ListMineAsync(
        int page,
        int pageSize,
        CancellationToken ct = default) =>
        repository.ListMineAsync(
            RequireUserId(),
            Math.Max(1, page),
            Math.Clamp(pageSize, 1, 100),
            ct);

    public Task<BookingDto?> GetMineAsync(
        int bookingId,
        CancellationToken ct = default) =>
        repository.GetMineAsync(RequireUserId(), bookingId, ct);

    public Task<bool> CancelMineAsync(
        int bookingId,
        CancellationToken ct = default) =>
        repository.CancelMineAsync(RequireUserId(), bookingId, ct);
}