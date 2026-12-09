using BookingTicket.Application.Abstractions.Persistence;
using BookingTicket.Application.Features.Shared.Common;
using BookingTicket.Application.Features.Shared.Contracts;

namespace BookingTicket.Application.Features.Admin.Cinemas;

public sealed class AdminCinemaHandler(ICinemaRepository repository)
{
    public Task<PageResult<CinemaDto>> ListAsync(
        string? city,
        string? search,
        bool? isActive,
        int page,
        int pageSize,
        CancellationToken ct = default) =>
        repository.ListAsync(city, search, isActive, page, pageSize, ct);

    public Task<CinemaDto?> GetByIdAsync(int id, CancellationToken ct = default) =>
        repository.GetByIdAsync(id, activeOnly: false, ct);

    public Task<CinemaDto> CreateAsync(CinemaRequest request, CancellationToken ct = default) =>
        repository.CreateAsync(request, ct);

    public Task<CinemaDto?> UpdateAsync(int id, CinemaRequest request, CancellationToken ct = default) =>
        repository.UpdateAsync(id, request, ct);

    public Task<bool> DeleteAsync(int id, CancellationToken ct = default) =>
        repository.DeleteAsync(id, ct);
}
