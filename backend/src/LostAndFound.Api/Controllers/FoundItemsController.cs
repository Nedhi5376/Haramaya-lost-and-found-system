using LostAndFound.Api.DTOs.Common;
using LostAndFound.Api.DTOs.FoundItems;
using LostAndFound.Api.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LostAndFound.Api.Controllers;

/// <summary>
/// US-06: public search of verified available found items.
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
}
