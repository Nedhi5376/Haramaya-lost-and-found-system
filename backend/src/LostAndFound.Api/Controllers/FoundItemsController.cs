using LostAndFound.Api.DTOs.Common;
using LostAndFound.Api.DTOs.FoundItems;
using LostAndFound.Api.DTOs.Reporting;
using LostAndFound.Api.Helpers;
using LostAndFound.Api.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LostAndFound.Api.Controllers;

/// <summary>
/// US-06: search and view verified Available found items, plus reporter edit/withdraw for pending found reports.
/// </summary>
[ApiController]
[Route("api/found-items")]
[Authorize]
public class FoundItemsController : ControllerBase
{
    private readonly IFoundItemService _foundItemService;

    public FoundItemsController(IFoundItemService foundItemService)
        => _foundItemService = foundItemService;

    /// <summary>
    /// US-06: Search and filter Available found items.
    /// </summary>
    /// <remarks>Only items with status "Available" are returned. "privateDetails" is never included.</remarks>
    /// <param name="query">Keyword/category/location/date filters plus page and pageSize (default 12, max 100).</param>
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<PublicFoundItemDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Search([FromQuery] FoundItemSearchQuery query)
    {
        var result = await _foundItemService.SearchAvailableAsync(query);
        return Ok(ApiResponse<PagedResult<PublicFoundItemDto>>.Ok(result, "Found items retrieved."));
    }

    /// <summary>
    /// Get one Available found item by id (campus-safe view; never includes privateDetails).
    /// </summary>
    /// <remarks>Non-Available items are only visible to officers via GET /api/officer/found-items/{id}.</remarks>
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(ApiResponse<PublicFoundItemDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(int id)
    {
        var item = await _foundItemService.GetAvailableByIdAsync(id);
        return Ok(ApiResponse<PublicFoundItemDto>.Ok(item, "Found item retrieved."));
    }

    /// <summary>
    /// Update the caller's own found item report while it is still "Pending Verification".
    /// </summary>
    /// <remarks>Only the reporter may edit, and only while the item is awaiting officer verification.</remarks>
    [HttpPut("{id:int}")]
    [Authorize(Roles = "Campus User")]
    [ProducesResponseType(typeof(ApiResponse<FoundItemResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> UpdatePending(int id, [FromBody] UpdateFoundItemRequest request)
    {
        var updated = await _foundItemService.UpdatePendingFoundItemAsync(
            id, User.GetUserId(), request);
        return Ok(ApiResponse<FoundItemResponseDto>.Ok(updated, "Found item report updated."));
    }

    /// <summary>
    /// Withdraw the caller's own found item report while it is still "Pending Verification".
    /// </summary>
    /// <remarks>Deletes the pending report. Verified/rejected/claimed/returned items cannot be withdrawn.</remarks>
    [HttpDelete("{id:int}")]
    [Authorize(Roles = "Campus User")]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> WithdrawPending(int id)
    {
        await _foundItemService.WithdrawPendingFoundItemAsync(id, User.GetUserId());
        return Ok(ApiResponse<object?>.Ok(null, "Found item report withdrawn."));
    }
}
