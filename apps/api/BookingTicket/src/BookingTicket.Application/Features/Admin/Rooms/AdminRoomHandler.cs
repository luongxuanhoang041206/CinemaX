using BookingTicket.Application.Abstractions.Persistence;

namespace BookingTicket.Application.Features.Admin.Rooms;

public sealed class AdminRoomHandler(IRoomRepository repository)
{
    public Task<IReadOnlyList<RoomDto>> ListAsync(int? cinemaId, CancellationToken ct = default) =>
        repository.ListAsync(cinemaId, ct);

    public Task<RoomDto?> GetByIdAsync(int id, CancellationToken ct = default) =>
        repository.GetByIdAsync(id, ct);

    public Task<RoomDto> CreateAsync(RoomRequest request, CancellationToken ct = default) =>
        repository.CreateAsync(request, ct);

    public Task<RoomDto?> UpdateAsync(int id, RoomRequest request, CancellationToken ct = default) =>
        repository.UpdateAsync(id, request, ct);

    public Task<bool> DeleteAsync(int id, CancellationToken ct = default) =>
        repository.DeleteAsync(id, ct);
}
