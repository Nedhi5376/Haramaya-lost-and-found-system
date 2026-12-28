using LostAndFound.Api.DTOs.Common;
using LostAndFound.Api.DTOs.Reference;
using LostAndFound.Api.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LostAndFound.Api.Controllers;

/// <summary>
/// Read-only reference data (active categories and campus locations) for all authenticated users.
/// </summary>
[ApiController]
[Route("api/reference")]
[Authorize]
public class ReferenceController : ControllerBase
{
    private readonly IReferenceService _referenceService;

    public ReferenceController(IReferenceService referenceService)
        => _referenceService = referenceService;

    /// <summary>
    /// List active item categories for report forms and search filters.
    /// </summary>
    /// <remarks>Inactive categories are excluded. Admin-only management routes live under /api/admin/categories.</remarks>
    [HttpGet("categories")]
    [ProducesResponseType(typeof(ApiResponse<List<CategoryOptionDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetCategories()
    {
        var categories = await _referenceService.GetActiveCategoriesAsync();
        return Ok(ApiResponse<List<CategoryOptionDto>>.Ok(categories, "Active categories loaded successfully."));
    }

    /// <summary>
    /// List active campus locations for report forms and search filters.
    /// </summary>
    /// <remarks>Inactive locations are excluded. Admin-only management routes live under /api/admin/locations.</remarks>
    [HttpGet("locations")]
    [ProducesResponseType(typeof(ApiResponse<List<LocationOptionDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetLocations()
    {
        var locations = await _referenceService.GetActiveLocationsAsync();
        return Ok(ApiResponse<List<LocationOptionDto>>.Ok(locations, "Active locations loaded successfully."));
    }
}
