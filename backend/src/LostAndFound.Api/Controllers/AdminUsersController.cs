using LostAndFound.Api.DTOs.Admin;
using LostAndFound.Api.DTOs.Common;
using LostAndFound.Api.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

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
    /// US-13: List all user accounts (never includes password hashes).
    /// </summary>
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<List<AdminUserDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetAll()
    {
        var users = await _adminUserService.GetAllUsersAsync();
        return Ok(ApiResponse<List<AdminUserDto>>.Ok(users, "Users loaded successfully."));
    }

    /// <summary>
    /// US-13: Change a user's role and/or active flag.
    /// </summary>
    /// <remarks>Both fields are optional; omit a field to leave it unchanged.</remarks>
    [HttpPatch("{id:int}")]
    [ProducesResponseType(typeof(ApiResponse<AdminUserDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateAdminUserRequest request)
    {
        var updated = await _adminUserService.UpdateUserAsync(id, request);
        return Ok(ApiResponse<AdminUserDto>.Ok(updated, "User updated successfully."));
    }
}
