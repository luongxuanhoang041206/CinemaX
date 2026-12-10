using BookingTicket.Application.Features.Admin.Seats;
using System;
using System.Collections.Generic;
using System.Text;

namespace BookingTicket.Application.Abstractions.Persistence
{
    public interface ISeatRepository
    {
        Task<IReadOnlyList<SeatDto>> ListByRoomAsync(
        int roomId,
        CancellationToken ct = default);

        Task<IReadOnlyList<SeatDto>> GenerateAsync(
            int roomId,
            GenerateSeatsRequest request,
            CancellationToken ct = default);

        Task<SeatDto?> UpdateTypeAsync(
            int seatId,
            UpdateSeatTypeRequest request,
            CancellationToken ct = default);

        Task<SeatDto?> UpdateActiveAsync(
            int seatId,
            UpdateSeatActiveRequest request,
            CancellationToken ct = default);
    }
}
