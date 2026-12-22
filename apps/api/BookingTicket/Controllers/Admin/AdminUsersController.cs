using BookingTicket.Application.Abstractions.Identity;
using BookingTicket.Application.Features.Admin.Users;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace BookingTicket.Controllers.Admin;

[ApiController]
[Authorize(Roles = "Admin")]
public sealed class AdminUsersController(
    AdminUsersHandler handler,
    ICurrentUserService currentUser) : ControllerBase
{
    [HttpGet("api/admin/customers")]
    public async Task<IActionResult> ListCustomers([FromQuery] string? search, CancellationToken ct) =>
        Ok(await handler.ListCustomersAsync(search, ct));

    [HttpPatch("api/admin/customers/{id:int}/toggle-status")]
    public async Task<IActionResult> ToggleCustomerStatus(int id, CancellationToken ct)
    {
        if (currentUser.UserId is not int actorId) return Unauthorized();
        var result = await handler.ToggleUserStatusAsync(id, actorId, ct);
        return result is null ? NotFound() : Ok(result);
    }

    [HttpGet("api/admin/customers/{id:int}/bookings")]
    public async Task<IActionResult> CustomerBookings(int id, CancellationToken ct) =>
        Ok(await handler.GetCustomerBookingsAsync(id, ct));

    [HttpGet("api/admin/system/users")]
    public async Task<IActionResult> ListStaff(CancellationToken ct) =>
        Ok(await handler.ListStaffAsync(ct));

    [HttpPost("api/admin/system/users")]
    public async Task<IActionResult> CreateUser(CreateUserRequest request, CancellationToken ct)
    {
        if (currentUser.UserId is not int actorId) return Unauthorized();
        var created = await handler.CreateUserAsync(request, actorId, ct);
        return StatusCode(StatusCodes.Status201Created, created);
    }

    [HttpPut("api/admin/system/users/{id:int}")]
    public async Task<IActionResult> UpdateUser(int id, UpdateUserRequest request, CancellationToken ct)
    {
        if (currentUser.UserId is not int actorId) return Unauthorized();
        var updated = await handler.UpdateUserAsync(id, request, actorId, ct);
        return updated is null ? NotFound() : Ok(updated);
    }

    [HttpPatch("api/admin/system/users/{id:int}/toggle-status")]
    [HttpPatch("api/admin/users/{id:int}/toggle-status")]
    public async Task<IActionResult> ToggleUserStatus(int id, CancellationToken ct)
    {
        if (currentUser.UserId is not int actorId) return Unauthorized();
        var result = await handler.ToggleUserStatusAsync(id, actorId, ct);
        return result is null ? NotFound() : Ok(result);
    }

    [HttpPatch("api/admin/system/users/{id:int}/role")]
    [HttpPatch("api/admin/users/{id:int}/role")]
    public async Task<IActionResult> UpdateUserRole(int id, UpdateUserRoleRequest request, CancellationToken ct)
    {
        if (currentUser.UserId is not int actorId) return Unauthorized();
        var updated = await handler.UpdateUserRoleAsync(id, request, actorId, ct);
        return updated is null ? NotFound() : Ok(updated);
    }
}
