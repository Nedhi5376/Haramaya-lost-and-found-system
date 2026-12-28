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
    /// <remarks>
    /// Only records owned by the authenticated caller are returned and "privateDetails" is never returned.
    /// Approved claims expose storageBinCode/pickupInstructions only until handover is recorded; afterwards
    /// pickup fields are null and isHandedOver/handoverId/handedOverAt are populated.
    /// </remarks>
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<MyActivityResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> GetMyActivity()
    {
        var result = await _myActivityService.GetMyActivityAsync(User.GetUserId());
        return Ok(ApiResponse<MyActivityResponseDto>.Ok(result, "Personal activity loaded successfully."));
    }
}
