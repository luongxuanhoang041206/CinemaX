using BookingTicket.Application.Features.Admin.Bookings;
using BookingTicket.Application.Features.Admin.Tickets;
using BookingTicket.Application.Abstractions.Identity;
using BookingTicket.Application.Features.Admin.Dashboard;
using BookingTicket.Application.Features.Client.Bookings;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BookingTicket.Controllers.Admin;

[ApiController]
[Authorize(Roles = "Admin,Staff")]
[Route("api/admin/bookings")]
public sealed class AdminBookingsController(AdminBookingHandler handler, AdminTicketHandler tickets, ICurrentUserService currentUser, AdminOperationsHandler operations)
    : ControllerBase
{
    [HttpGet("/api/admin/payments")]
    public Task<AdminPaymentPage> Payments([FromQuery] string? keyword, [FromQuery] string? status,
        [FromQuery] string? method, [FromQuery] DateOnly? fromDate, [FromQuery] DateOnly? toDate,
        [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken ct = default) =>
        operations.PaymentsAsync(keyword, status, method, fromDate, toDate, page, pageSize, ct);

    [HttpGet("/api/admin/payments/summary")]
    public Task<AdminPaymentSummary> PaymentSummary([FromQuery] string? method, [FromQuery] DateOnly? fromDate,
        [FromQuery] DateOnly? toDate, CancellationToken ct) => operations.PaymentSummaryAsync(method, fromDate, toDate, ct);

    [HttpGet("/api/admin/payments/{id:int}")]
    public async Task<IActionResult> Payment(int id, CancellationToken ct)
    {
        var result = await operations.PaymentAsync(id, ct);
        return result is null ? NotFound() : Ok(result);
    }

    [HttpGet("/api/admin/users")]
    public Task<BookingTicket.Application.Features.Shared.Common.PageResult<UserItem>> Users(
        [FromQuery] string? keyword, [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken ct = default) =>
        operations.UsersAsync(keyword, page, pageSize, ct);

    [HttpGet("/api/admin/audit-logs")]
    public Task<BookingTicket.Application.Features.Shared.Common.PageResult<AuditItem>> Audit(
        [FromQuery] string? entityType, [FromQuery] int page = 1, [FromQuery] int pageSize = 20, CancellationToken ct = default) =>
        operations.AuditAsync(entityType, page, pageSize, ct);

    [HttpGet("/api/admin/dashboard")]
    public Task<DashboardResult> Dashboard([FromQuery] DateOnly from, [FromQuery] DateOnly to, CancellationToken ct) =>
        operations.DashboardAsync(from, to, ct);

    [HttpGet("/api/admin/system-settings")]
    public Task<IReadOnlyList<SettingItem>> Settings(CancellationToken ct) => operations.SettingsAsync(ct);

    [HttpPut("/api/admin/system-settings/{key}")]
    public async Task<IActionResult> SaveSetting(string key, SettingRequest request, CancellationToken ct) =>
        currentUser.UserId is int id ? Ok(await operations.SaveSettingAsync(key, request, id, ct)) : Unauthorized();

    [HttpGet("/api/admin/website-content")]
    public Task<IReadOnlyList<ContentItem>> Contents(CancellationToken ct) => operations.ContentsAsync(ct);

    [HttpPut("/api/admin/website-content/{key}")]
    public async Task<IActionResult> SaveContent(string key, ContentRequest request, CancellationToken ct) =>
        currentUser.UserId is int id ? Ok(await operations.SaveContentAsync(key, request, id, ct)) : Unauthorized();

    [HttpPost("/api/admin/website-content/{key}/publish")]
    public async Task<IActionResult> Publish(string key, CancellationToken ct) =>
        currentUser.UserId is int id ? Ok(await operations.PublishAsync(key, id, ct)) : Unauthorized();

    [HttpPost("/api/admin/tickets/check-in")]
    public async Task<IActionResult> CheckIn(CheckInRequest request, CancellationToken ct) =>
        currentUser.UserId is int id ? Ok(await tickets.CheckInAsync(id, request, ct)) : Unauthorized();

    [HttpGet]
    public async Task<IActionResult> List(
        [FromQuery] DateOnly? fromDate,
        [FromQuery] DateOnly? toDate,
        [FromQuery] string? status,
        [FromQuery] int? cinemaId,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
    {
        var filter = new AdminBookingFilter(
            fromDate, toDate, status, cinemaId,
            Math.Max(1, page), Math.Clamp(pageSize, 1, 100));

        return Ok(await handler.ListAsync(filter, ct));
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> Get(int id, CancellationToken ct)
    {
        var booking = await handler.GetAsync(id, ct);
        return booking is null ? NotFound() : Ok(booking);
    }
}
