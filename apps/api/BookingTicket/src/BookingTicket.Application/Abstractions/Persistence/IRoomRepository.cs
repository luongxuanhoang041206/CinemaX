using BookingTicket.Application.Features.Admin.Rooms;

namespace BookingTicket.Application.Abstractions.Persistence;

public interface IRoomRepository
{
    Task<IReadOnlyList<RoomDto>> ListAsync(int? cinemaId, CancellationToken ct = default);
    Task<RoomDto?> GetByIdAsync(int id, CancellationToken ct = default);
    Task<RoomDto> CreateAsync(RoomRequest request, CancellationToken ct = default);
    Task<RoomDto?> UpdateAsync(int id, RoomRequest request, CancellationToken ct = default);
    Task<bool> DeleteAsync(int id, CancellationToken ct = default);
}
