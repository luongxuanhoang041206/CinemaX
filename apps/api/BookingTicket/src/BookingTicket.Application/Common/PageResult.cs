namespace BookingTicket.Application.Common;

public sealed record PageResult<T>(int Page, int PageSize, int Total, IReadOnlyList<T> Items);
