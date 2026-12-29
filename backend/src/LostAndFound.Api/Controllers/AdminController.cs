using LostAndFound.Api.DTOs.Admin;
using LostAndFound.Api.DTOs.Common;
using LostAndFound.Api.Middleware;
using LostAndFound.Api.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace LostAndFound.Api.Controllers;

/// <summary>
/// US-13: System Administrator reference-data management for categories and campus locations.
/// </summary>
[ApiController]
[Route("api/admin")]
[Authorize(Roles = "System Administrator")]
public class AdminController : ControllerBase
{
    private readonly IAdminService _adminService;

    public AdminController(IAdminService adminService) => _adminService = adminService;

    /// <summary>
    /// US-13: List all item categories (active and inactive).
    /// </summary>
    [HttpGet("categories")]
    [ProducesResponseType(typeof(ApiResponse<List<CategoryDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetCategories()
    {
        var categories = await _adminService.GetAllCategoriesAsync();
        return Ok(ApiResponse<List<CategoryDto>>.Ok(categories, "Categories loaded successfully."));
    }

    /// <summary>
    /// US-13: Create an item category.
    /// </summary>
    /// <remarks>Names are unique case-insensitively; max 100 characters.</remarks>
    [HttpPost("categories")]
    [EnableRateLimiting("admin")]
    [AuditActionFilter("Create", "Category")]
    [ProducesResponseType(typeof(ApiResponse<CategoryDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CreateCategory([FromBody] CreateCategoryRequest request)
    {
        var created = await _adminService.CreateCategoryAsync(request);
        return StatusCode(StatusCodes.Status201Created,
            ApiResponse<CategoryDto>.Ok(created, "Category created successfully."));
    }

    /// <summary>
    /// US-13: Update a category name and/or active flag.
    /// </summary>
    /// <remarks>Provide name, isActive, or both. Omitted fields stay unchanged.</remarks>
    [HttpPut("categories/{id:int}")]
    [EnableRateLimiting("admin")]
    [AuditActionFilter("Update", "Category")]
    [ProducesResponseType(typeof(ApiResponse<CategoryDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> UpdateCategory(int id, [FromBody] UpdateCategoryRequest request)
    {
        var updated = await _adminService.UpdateCategoryAsync(id, request);
        return Ok(ApiResponse<CategoryDto>.Ok(updated, "Category updated successfully."));
    }

    /// <summary>
    /// US-13: Delete a category that is not referenced by any lost report or found item.
    /// </summary>
    /// <remarks>Returns 409 if in use; deactivate it instead.</remarks>
    [HttpDelete("categories/{id:int}")]
    [EnableRateLimiting("admin")]
    [AuditActionFilter("Delete", "Category")]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> DeleteCategory(int id)
    {
        await _adminService.DeleteCategoryAsync(id);
        return Ok(ApiResponse<object?>.Ok(null, "Category deleted successfully."));
    }

    /// <summary>
    /// US-13: List all campus locations (active and inactive).
    /// </summary>
    [HttpGet("locations")]
    [ProducesResponseType(typeof(ApiResponse<List<LocationDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetLocations()
    {
        var locations = await _adminService.GetAllLocationsAsync();
        return Ok(ApiResponse<List<LocationDto>>.Ok(locations, "Locations loaded successfully."));
    }

    /// <summary>
    /// US-13: Create a campus location.
    /// </summary>
    /// <remarks>Names are unique case-insensitively; max 120 characters.</remarks>
    [HttpPost("locations")]
    [EnableRateLimiting("admin")]
    [AuditActionFilter("Create", "Location")]
    [ProducesResponseType(typeof(ApiResponse<LocationDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> CreateLocation([FromBody] CreateLocationRequest request)
    {
        var created = await _adminService.CreateLocationAsync(request);
        return StatusCode(StatusCodes.Status201Created,
            ApiResponse<LocationDto>.Ok(created, "Location created successfully."));
    }

    /// <summary>
    /// US-13: Update a campus location name and/or active flag.
    /// </summary>
    /// <remarks>Provide name, isActive, or both. Omitted fields stay unchanged.</remarks>
    [HttpPut("locations/{id:int}")]
    [EnableRateLimiting("admin")]
    [AuditActionFilter("Update", "Location")]
    [ProducesResponseType(typeof(ApiResponse<LocationDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> UpdateLocation(int id, [FromBody] UpdateLocationRequest request)
    {
        var updated = await _adminService.UpdateLocationAsync(id, request);
        return Ok(ApiResponse<LocationDto>.Ok(updated, "Location updated successfully."));
    }

    /// <summary>
    /// US-13: Delete a campus location that is not referenced by any lost report or found item.
    /// </summary>
    /// <remarks>Returns 409 if in use; deactivate it instead.</remarks>
    [HttpDelete("locations/{id:int}")]
    [EnableRateLimiting("admin")]
    [AuditActionFilter("Delete", "Location")]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> DeleteLocation(int id)
    {
        await _adminService.DeleteLocationAsync(id);
        return Ok(ApiResponse<object?>.Ok(null, "Location deleted successfully."));
    }
}
