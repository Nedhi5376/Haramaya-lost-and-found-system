using System.ComponentModel.DataAnnotations;
using LostAndFound.Api.DTOs.Common;
using LostAndFound.Api.DTOs.LostReports;
using LostAndFound.Api.Helpers;
using LostAndFound.Api.Middleware;
using LostAndFound.Api.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace LostAndFound.Api.Controllers;

/// <summary>
/// US-05 and personal report history: list, view, edit, or cancel lost reports owned by the caller.
/// All endpoints require a Bearer token and only expose reports owned by the authenticated user.
/// </summary>
[ApiController]
[Route("api/lost-reports")]
[Authorize(Roles = "Campus User")]
public class LostReportsController : ControllerBase
{
    private readonly ILostReportService _lostReportService;

    public LostReportsController(ILostReportService lostReportService)
        => _lostReportService = lostReportService;

    /// <summary>
    /// List the caller's own lost reports with optional status filtering and pagination.
    /// </summary>
    /// <param name="status">Optional exact status filter: Open, Matched, Resolved, or Cancelled.</param>
    /// <param name="page">1-based page number (default 1; values below 1 are clamped to 1).</param>
    /// <param name="pageSize">Items per page (default 12, maximum 100).</param>
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<LostReportDetailDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetMine(
        [FromQuery] string? status,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = PaginationHelper.DefaultPageSize)
    {
        var result = await _lostReportService.GetMyLostReportsAsync(
            User.GetUserId(), status, page, pageSize);
        return Ok(ApiResponse<PagedResult<LostReportDetailDto>>.Ok(result, "Lost reports retrieved."));
    }

    /// <summary>
    /// Get one lost report owned by the caller, including category/location names and match linkage.
    /// </summary>
    /// <remarks>Returns 403 when the report belongs to another user and 404 when it does not exist.</remarks>
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(ApiResponse<LostReportDetailDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(int id)
    {
        var result = await _lostReportService.GetLostReportByIdAsync(id, User.GetUserId());
        return Ok(ApiResponse<LostReportDetailDto>.Ok(result, "Lost report retrieved."));
    }

    /// <summary>
    /// US-05: Edit an Open lost report owned by the caller.
    /// </summary>
    /// <remarks>Only the report owner may edit, and only while status is "Open".</remarks>
    [HttpPut("{id:int}")]
    [AuditActionFilter("Update", "LostReport")]
    [ProducesResponseType(typeof(ApiResponse<UpdatedLostReportResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateLostReportRequest request)
    {
        var updated = await _lostReportService.UpdateLostReportAsync(id, User.GetUserId(), request);
        return Ok(ApiResponse<UpdatedLostReportResponseDto>.Ok(updated, "Lost report updated successfully."));
    }

    /// <summary>Replace the photo attached to an Open lost report owned by the caller.</summary>
    /// <remarks>Accepts a real JPEG or PNG image up to 2 MB as multipart form data.</remarks>
    [HttpPut("{id:int}/photo")]
    [AuditActionFilter("ReplacePhoto", "LostReport")]
    [EnableRateLimiting("submissions")]
    [Consumes("multipart/form-data")]
    [ProducesResponseType(typeof(ApiResponse<UpdatedLostReportResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> ReplacePhoto(int id, [FromForm] ReplacePhotoRequest request)
    {
        var updated = await _lostReportService.ReplacePhotoAsync(id, User.GetUserId(), request.Photo);
        return Ok(ApiResponse<UpdatedLostReportResponseDto>.Ok(updated, "Lost report photo replaced."));
    }

    /// <summary>Request model for replacing a lost report photo.</summary>
    public class ReplacePhotoRequest
    {
        [Required]
        public IFormFile Photo { get; set; } = null!;
    }

    /// <summary>Remove the photo attached to an Open lost report owned by the caller.</summary>
    [HttpDelete("{id:int}/photo")]
    [AuditActionFilter("RemovePhoto", "LostReport")]
    [ProducesResponseType(typeof(ApiResponse<UpdatedLostReportResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> RemovePhoto(int id)
    {
        var updated = await _lostReportService.RemovePhotoAsync(id, User.GetUserId());
        return Ok(ApiResponse<UpdatedLostReportResponseDto>.Ok(updated, "Lost report photo removed."));
    }

    /// <summary>
    /// US-05: Cancel an Open lost report owned by the caller.
    /// </summary>
    /// <remarks>Only Open reports can be cancelled; Cancelled/Matched/Resolved reports return 409.</remarks>
    [HttpPatch("{id:int}/cancel")]
    [AuditActionFilter("Cancel", "LostReport")]
    [ProducesResponseType(typeof(ApiResponse<CancelLostReportResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Cancel(int id)
    {
        var cancelled = await _lostReportService.CancelLostReportAsync(id, User.GetUserId());
        return Ok(ApiResponse<CancelLostReportResponseDto>.Ok(cancelled, "Lost report cancelled."));
    }
}
