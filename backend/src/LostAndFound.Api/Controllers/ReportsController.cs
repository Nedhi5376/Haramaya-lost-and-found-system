using LostAndFound.Api.DTOs.Common;
using LostAndFound.Api.DTOs.Reports;
using LostAndFound.Api.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LostAndFound.Api.Controllers;

/// <summary>
/// US-14: summary, breakdown, and aging reports for officers and administrators.
/// </summary>
[ApiController]
[Route("api/reports")]
[Authorize(Roles = "Lost & Found Officer,System Administrator")]
public class ReportsController : ControllerBase
{
    private readonly IReportService _reportService;

    public ReportsController(IReportService reportService) => _reportService = reportService;

    /// <summary>
    /// US-14: Generate the summary report with optional date range filters.
    /// </summary>
    /// <param name="startDate">Optional inclusive start date ("YYYY-MM-DD") applied to DateLost/DateFound.</param>
    /// <param name="endDate">Optional inclusive end date ("YYYY-MM-DD") applied to DateLost/DateFound.</param>
    /// <remarks>Aging unclaimed items are always computed for Available items found more than 30 days ago.</remarks>
    [HttpGet("summary")]
    [ProducesResponseType(typeof(ApiResponse<SummaryReportDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetSummary(
        [FromQuery] DateOnly? startDate,
        [FromQuery] DateOnly? endDate)
    {
        var report = await _reportService.GetSummaryReportAsync(startDate, endDate);
        return Ok(ApiResponse<SummaryReportDto>.Ok(report, "Summary report generated."));
    }
}
