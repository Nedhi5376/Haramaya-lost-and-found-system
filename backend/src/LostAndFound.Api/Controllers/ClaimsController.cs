using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using LostAndFound.Api.DTOs.Claims;
using LostAndFound.Api.DTOs.Common;
using LostAndFound.Api.Helpers;
using LostAndFound.Api.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LostAndFound.Api.Controllers;

/// <summary>
/// US-09: Campus User ownership claim submission.
/// </summary>
[ApiController]
[Route("api/claims")]
[Authorize(Roles = "Campus User")]
public class ClaimsController : ControllerBase
{
    private readonly IClaimService _claimService;

    public ClaimsController(IClaimService claimService) => _claimService = claimService;

    /// <summary>
    /// US-09: Submit an ownership claim for an Available found item.
    /// </summary>
    /// <remarks>Each Campus User may have only one active (Pending or Approved) claim per item.</remarks>
    [HttpPost]
    [ProducesResponseType(typeof(ApiResponse<ClaimSubmittedResponseDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> SubmitClaim([FromBody] CreateClaimRequest request)
    {
        var userId = GetCurrentUserId();
        var result = await _claimService.SubmitClaimAsync(userId, request);
        return StatusCode(StatusCodes.Status201Created,
            ApiResponse<ClaimSubmittedResponseDto>.Ok(result, "Claim submitted successfully."));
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
