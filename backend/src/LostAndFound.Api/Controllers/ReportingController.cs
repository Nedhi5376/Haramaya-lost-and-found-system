using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using LostAndFound.Api.DTOs.Common;
using LostAndFound.Api.DTOs.Reporting;
using LostAndFound.Api.Helpers;
using LostAndFound.Api.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LostAndFound.Api.Controllers;

/// <summary>
/// US-03 and US-04: create lost reports and found item reports.
/// </summary>
[ApiController]
[Authorize]
public class ReportingController : ControllerBase
{
    private readonly IReportingService _reportingService;

    public ReportingController(IReportingService reportingService)
        => _reportingService = reportingService;

    /// <summary>
    /// US-03: Report a lost item (optional JPG/PNG photo up to 2 MB).
    /// </summary>
    /// <remarks>Uses multipart/form-data. Photo must be image/jpeg or image/png and at most 2097152 bytes.</remarks>
    [HttpPost("api/lost-reports")]
    [Consumes("multipart/form-data")]
    [ProducesResponseType(typeof(ApiResponse<LostReportResponseDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> CreateLostReport([FromForm] CreateLostReportRequest request)
    {
        var userId = GetCurrentUserId();
        var result = await _reportingService.CreateLostReportAsync(userId, request);
        return StatusCode(StatusCodes.Status201Created,
            ApiResponse<LostReportResponseDto>.Ok(result, "Lost item report submitted successfully."));
    }

    /// <summary>
    /// US-04: Report a found item for officer verification.
    /// </summary>
    /// <remarks>"privateDetails" is stored for officer review and is never returned to campus users.</remarks>
    [HttpPost("api/found-items")]
    [ProducesResponseType(typeof(ApiResponse<FoundItemResponseDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> CreateFoundItem([FromBody] CreateFoundItemRequest request)
    {
        var userId = GetCurrentUserId();
        var result = await _reportingService.CreateFoundItemAsync(userId, request);
        return StatusCode(StatusCodes.Status201Created,
            ApiResponse<FoundItemResponseDto>.Ok(result, "Found item report submitted and awaiting verification."));
    }

    private int GetCurrentUserId()
    {
        var sub = User.FindFirstValue(JwtRegisteredClaimNames.Sub)
               ?? User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!int.TryParse(sub, out var userId))
            throw new AppException("Invalid user token.", StatusCodes.Status401Unauthorized);
        return userId;
    }
}
