using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using LostAndFound.Api.DTOs.Common;
using LostAndFound.Api.DTOs.LostReports;
using LostAndFound.Api.Helpers;
using LostAndFound.Api.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LostAndFound.Api.Controllers;

/// <summary>
/// US-05: edit or cancel an existing lost report.
/// </summary>
[ApiController]
[Route("api/lost-reports")]
[Authorize]
public class LostReportsController : ControllerBase
{
    private readonly ILostReportService _lostReportService;

    public LostReportsController(ILostReportService lostReportService)
        => _lostReportService = lostReportService;

    /// <summary>
    /// US-05: Edit an Open lost report owned by the caller.
    /// </summary>
    /// <remarks>Only the report owner may edit, and only while status is "Open".</remarks>
    [HttpPut("{id:int}")]
    [ProducesResponseType(typeof(ApiResponse<UpdatedLostReportResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateLostReportRequest request)
    {
        var userId = GetCurrentUserId();
        var updated = await _lostReportService.UpdateLostReportAsync(id, userId, request);
        return Ok(ApiResponse<UpdatedLostReportResponseDto>.Ok(updated, "Lost report updated successfully."));
    }

    /// <summary>
    /// US-05: Cancel an Open lost report owned by the caller.
    /// </summary>
    [HttpPatch("{id:int}/cancel")]
    [ProducesResponseType(typeof(ApiResponse<CancelLostReportResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Cancel(int id)
    {
        var userId = GetCurrentUserId();
        var cancelled = await _lostReportService.CancelLostReportAsync(id, userId);
        return Ok(ApiResponse<CancelLostReportResponseDto>.Ok(cancelled, "Lost report cancelled."));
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
