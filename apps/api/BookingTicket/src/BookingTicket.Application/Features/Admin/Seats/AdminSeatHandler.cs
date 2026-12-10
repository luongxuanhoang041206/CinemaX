using System;
using System.Collections.Generic;
using System.Text;

using BookingTicket.Application.Abstractions.Persistence;

namespace BookingTicket.Application.Features.Admin.Seats;

public sealed class AdminSeatHandler(ISeatRepository repository)
{
    public Task<IReadOnlyList<SeatDto>> ListByRoomAsync(
        int roomId,
        CancellationToken ct) =>
        repository.ListByRoomAsync(roomId, ct);

    public Task<IReadOnlyList<SeatDto>> GenerateAsync(
        int roomId,
        GenerateSeatsRequest request,
        CancellationToken ct) =>
        repository.GenerateAsync(roomId, request, ct);

    public Task<SeatDto?> UpdateTypeAsync(
        int seatId,
        UpdateSeatTypeRequest request,
        CancellationToken ct) =>
        repository.UpdateTypeAsync(seatId, request, ct);

    public Task<SeatDto?> UpdateActiveAsync(
        int seatId,
        UpdateSeatActiveRequest request,
        CancellationToken ct) =>
        repository.UpdateActiveAsync(seatId, request, ct);
}
