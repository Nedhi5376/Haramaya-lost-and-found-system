using LostAndFound.Api.DTOs.Admin;
using LostAndFound.Api.DTOs.Common;
using LostAndFound.Api.Middleware;
using LostAndFound.Api.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace LostAndFound.Api.Controllers;

/// <summary>
/// US-13: System Administrator user account management.
/// </summary>
[ApiController]
[Route("api/admin/users")]
[Authorize(Roles = "System Administrator")]
public class AdminUsersController : ControllerBase
{
    private readonly IAdminUserService _adminUserService;

    public AdminUsersController(IAdminUserService adminUserService)
        => _adminUserService = adminUserService;

    /// <summary>
    /// US-13: List user accounts with optional search and filters (never includes password hashes).
    /// </summary>
    /// <param name="search">Optional case-insensitive match on full name or email.</param>
    /// <param name="roleId">Optional filter by role id (see GET /api/admin/roles).</param>
    /// <param name="isActive">Optional filter by active flag.</param>
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<List<AdminUserDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetAll(
        [FromQuery] string? search,
        [FromQuery] int? roleId,
        [FromQuery] bool? isActive)
    {
        var users = await _adminUserService.GetAllUsersAsync(search, roleId, isActive);
        return Ok(ApiResponse<List<AdminUserDto>>.Ok(users, "Users loaded successfully."));
    }

    /// <summary>
    /// US-13: List available system roles for user creation/filtering.
    /// </summary>
    [HttpGet("/api/admin/roles")]
    [ProducesResponseType(typeof(ApiResponse<List<RoleDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetRoles()
    {
        var roles = await _adminUserService.GetRolesAsync();
        return Ok(ApiResponse<List<RoleDto>>.Ok(roles, "Roles loaded successfully."));
    }

    /// <summary>
    /// US-13: Create a user account with a specific role and initial password.
    /// </summary>
    /// <remarks>Use this for staff accounts (officer/administrator) instead of public registration. Role ids come from GET /api/admin/roles.</remarks>
    [HttpPost]
    [EnableRateLimiting("admin")]
    [AuditActionFilter("Create", "User")]
    [ProducesResponseType(typeof(ApiResponse<AdminUserDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Create([FromBody] CreateAdminUserRequest request)
    {
        var created = await _adminUserService.CreateUserAsync(request);
        return StatusCode(StatusCodes.Status201Created,
            ApiResponse<AdminUserDto>.Ok(created, "User created successfully."));
    }

    /// <summary>
    /// US-13: Change a user's role and/or active flag.
    /// </summary>
    /// <remarks>Both fields are optional; omit a field to leave it unchanged. Existing tokens are re-validated against the live account and role on the next request.</remarks>
    [HttpPatch("{id:int}")]
    [EnableRateLimiting("admin")]
    [AuditActionFilter("Update", "User")]
    [ProducesResponseType(typeof(ApiResponse<AdminUserDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateAdminUserRequest request)
    {
        var updated = await _adminUserService.UpdateUserAsync(id, request);
        return Ok(ApiResponse<AdminUserDto>.Ok(updated, "User updated successfully."));
    }

    /// <summary>
    /// US-13: Reset a user's password to a new temporary password.
    /// </summary>
    /// <remarks>Administrator-only recovery flow; the user should change it again after signing in.</remarks>
    [HttpPost("{id:int}/reset-password")]
    [EnableRateLimiting("admin")]
    [AuditActionFilter("ResetPassword", "User")]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> ResetPassword(int id, [FromBody] ResetUserPasswordRequest request)
    {
        await _adminUserService.ResetPasswordAsync(id, request);
        return Ok(ApiResponse<object?>.Ok(null, "Password reset successfully."));
    }
}
