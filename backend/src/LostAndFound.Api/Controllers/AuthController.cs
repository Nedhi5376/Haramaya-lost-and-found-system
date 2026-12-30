using LostAndFound.Api.DTOs.Auth;
using LostAndFound.Api.DTOs.Common;
using LostAndFound.Api.Helpers;
using LostAndFound.Api.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace LostAndFound.Api.Controllers;

/// <summary>
/// US-01 and US-02: public account registration/login plus authenticated profile and password management.
/// </summary>
[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly IAuthService _authService;

    public AuthController(IAuthService authService) => _authService = authService;

    /// <summary>
    /// US-01: Register a new Campus User account.
    /// </summary>
    /// <remarks>Always creates a "Campus User" role account. Email is normalized to lowercase.</remarks>
    [HttpPost("register")]
    [EnableRateLimiting("auth")]
    [ProducesResponseType(typeof(ApiResponse<UserSummaryDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Register([FromBody] RegisterRequest request)
    {
        var result = await _authService.RegisterAsync(request);
        return StatusCode(StatusCodes.Status201Created,
            ApiResponse<UserSummaryDto>.Ok(result, "Account registered successfully."));
    }

    /// <summary>
    /// US-02: Log in and receive a JWT bearer token.
    /// </summary>
    /// <remarks>Use the returned token in Swagger's Authorize button or as "Authorization: Bearer &lt;token&gt;". Tokens are checked against the live user account and role on every request.</remarks>
    [HttpPost("login")]
    [EnableRateLimiting("auth")]
    [ProducesResponseType(typeof(ApiResponse<LoginResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Login([FromBody] LoginRequest request)
    {
        var result = await _authService.LoginAsync(request);
        return Ok(ApiResponse<LoginResponseDto>.Ok(result, "Login successful."));
    }

    /// <summary>
    /// Get the authenticated caller's profile.
    /// </summary>
    [HttpGet("me")]
    [Authorize]
    [ProducesResponseType(typeof(ApiResponse<UserProfileDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetMe()
    {
        var profile = await _authService.GetProfileAsync(User.GetUserId());
        return Ok(ApiResponse<UserProfileDto>.Ok(profile, "Profile loaded successfully."));
    }

    /// <summary>
    /// Update the authenticated caller's full name and/or phone number.
    /// </summary>
    /// <remarks>Omitted fields are left unchanged. Email and role changes are administrator-only operations.</remarks>
    [HttpPatch("me")]
    [Authorize]
    [ProducesResponseType(typeof(ApiResponse<UserProfileDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> UpdateMe([FromBody] UpdateProfileRequest request)
    {
        var profile = await _authService.UpdateProfileAsync(User.GetUserId(), request);
        return Ok(ApiResponse<UserProfileDto>.Ok(profile, "Profile updated successfully."));
    }

    /// <summary>
    /// Change the authenticated caller's password after verifying the current password.
    /// </summary>
    [HttpPost("change-password")]
    [Authorize]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordRequest request)
    {
        await _authService.ChangePasswordAsync(User.GetUserId(), request);
        return Ok(ApiResponse<object?>.Ok(null, "Password changed successfully."));
    }
}
