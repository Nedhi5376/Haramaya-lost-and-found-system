using LostAndFound.Api.DTOs.Auth;
using LostAndFound.Api.DTOs.Common;
using LostAndFound.Api.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace LostAndFound.Api.Controllers;

/// <summary>
/// US-01 and US-02: public account registration and JWT login.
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
    /// <remarks>Use the returned token in Swagger's Authorize button or as "Authorization: Bearer &lt;token&gt;".</remarks>
    [HttpPost("login")]
    [ProducesResponseType(typeof(ApiResponse<LoginResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Login([FromBody] LoginRequest request)
    {
        var result = await _authService.LoginAsync(request);
        return Ok(ApiResponse<LoginResponseDto>.Ok(result, "Login successful."));
    }
}
