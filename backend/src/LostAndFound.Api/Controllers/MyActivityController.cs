using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using LostAndFound.Api.DTOs.Common;
using LostAndFound.Api.DTOs.Dashboard;
using LostAndFound.Api.Helpers;
using LostAndFound.Api.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LostAndFound.Api.Controllers;

/// <summary>
/// US-12: personal 3-tab activity dashboard for the logged-in user.
/// </summary>
[ApiController]
[Route("api/my-activity")]
[Authorize]
public class MyActivityController : ControllerBase
{
    private readonly IMyActivityService _myActivityService;

    public MyActivityController(IMyActivityService myActivityService)
        => _myActivityService = myActivityService;

    /// <summary>
    /// US-12: Get the caller's lost reports, found reports, and claims.
    /// </summary>
    /// <remarks>Only records owned by the authenticated caller are returned. "privateDetails" is never returned.</remarks>
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<MyActivityResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetMyActivity()
    {
        var sub = User.FindFirstValue(JwtRegisteredClaimNames.Sub)
               ?? User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!int.TryParse(sub, out var userId))
            throw new AppException("Invalid user token.", StatusCodes.Status401Unauthorized);

        var result = await _myActivityService.GetMyActivityAsync(userId);
        return Ok(ApiResponse<MyActivityResponseDto>.Ok(result, "Personal activity loaded successfully."));
    }
}
