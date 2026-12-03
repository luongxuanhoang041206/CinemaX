using BookingTicket.Application.Abstractions;
using BookingTicket.Application.Common;

namespace BookingTicket.Application.Cinemas;

public sealed class CinemaHandler(ICinemaRepository repository)
{
    public Task<PageResult<CinemaDto>> ListAsync(
        string? city,
        string? search,
        bool? isActive,
        int page,
        int pageSize,
        CancellationToken ct = default) =>
        repository.ListAsync(city, search, isActive, page, pageSize, ct);

    public Task<IReadOnlyList<CinemaDto>> ListActiveAsync(
        string? city = null,
        string? search = null,
        CancellationToken ct = default) =>
        repository.ListActiveAsync(city, search, ct);

    public Task<CinemaDto?> GetByIdAsync(int id, bool activeOnly, CancellationToken ct = default) =>
        repository.GetByIdAsync(id, activeOnly, ct);

    public Task<CinemaDto> CreateAsync(CinemaRequest request, CancellationToken ct = default) =>
        repository.CreateAsync(request, ct);

    public Task<CinemaDto?> UpdateAsync(int id, CinemaRequest request, CancellationToken ct = default) =>
        repository.UpdateAsync(id, request, ct);

    public Task<bool> DeleteAsync(int id, CancellationToken ct = default) =>
        repository.DeleteAsync(id, ct);
}
