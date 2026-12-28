using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using LostAndFound.Api.DTOs.Common;
using LostAndFound.Api.DTOs.Officer;
using LostAndFound.Api.Helpers;
using LostAndFound.Api.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LostAndFound.Api.Controllers;

/// <summary>
/// Officer-only workflows: verification (US-07), matching (US-08), claim review (US-10), handover (US-11).
/// </summary>
[ApiController]
[Route("api/officer")]
[Authorize(Roles = "Lost & Found Officer")]
public class OfficerController : ControllerBase
{
    private readonly IOfficerService _officerService;

    public OfficerController(IOfficerService officerService) => _officerService = officerService;

    /// <summary>
    /// US-07: List found items awaiting verification.
    /// </summary>
    /// <remarks>Includes "privateDetails" for officer review only.</remarks>
    [HttpGet("found-items/pending")]
    [ProducesResponseType(typeof(ApiResponse<List<PendingFoundItemDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetPendingFoundItems()
    {
        var items = await _officerService.GetPendingFoundItemsAsync();
        return Ok(ApiResponse<List<PendingFoundItemDto>>.Ok(items, "Pending found items retrieved."));
    }

    /// <summary>
    /// US-07: Verify and publish a pending found item (sets status to Available).
    /// </summary>
    /// <remarks>Requires a storageBinCode. Only items in "Pending Verification" can be verified.</remarks>
    [HttpPatch("found-items/{id:int}/verify")]
    [ProducesResponseType(typeof(ApiResponse<VerifyFoundItemResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> VerifyFoundItem(int id, [FromBody] VerifyFoundItemRequest request)
    {
        var officerUserId = GetCurrentUserId();
        var result = await _officerService.VerifyFoundItemAsync(id, officerUserId, request);
        return Ok(ApiResponse<VerifyFoundItemResponseDto>.Ok(result, "Found item verified and published."));
    }

    /// <summary>
    /// US-07: Reject a pending found item with a note.
    /// </summary>
    /// <remarks>Requires a rejectionNote. Only items in "Pending Verification" can be rejected.</remarks>
    [HttpPatch("found-items/{id:int}/reject")]
    [ProducesResponseType(typeof(ApiResponse<RejectFoundItemResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> RejectFoundItem(int id, [FromBody] RejectFoundItemRequest request)
    {
        var officerUserId = GetCurrentUserId();
        var result = await _officerService.RejectFoundItemAsync(id, officerUserId, request);
        return Ok(ApiResponse<RejectFoundItemResponseDto>.Ok(result, "Found item rejected."));
    }

    /// <summary>
    /// US-08: Get ranked suggested matches for a found item.
    /// </summary>
    /// <remarks>Ranks Open lost reports in the same category by location match and date proximity.</remarks>
    [HttpGet("found-items/{id:int}/suggested-matches")]
    [ProducesResponseType(typeof(ApiResponse<List<SuggestedMatchDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetSuggestedMatches(int id)
    {
        var matches = await _officerService.GetSuggestedMatchesAsync(id);
        return Ok(ApiResponse<List<SuggestedMatchDto>>.Ok(matches, "Suggested matches retrieved."));
    }

    /// <summary>
    /// US-08: Confirm a match between an Open lost report and an Available found item.
    /// </summary>
    /// <remarks>Sets the lost report status to "Matched". Both records must be unmatched.</remarks>
    [HttpPost("matches")]
    [ProducesResponseType(typeof(ApiResponse<MatchResponseDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> ConfirmMatch([FromBody] ConfirmMatchRequest request)
    {
        var officerUserId = GetCurrentUserId();
        var result = await _officerService.ConfirmMatchAsync(officerUserId, request);
        return StatusCode(StatusCodes.Status201Created,
            ApiResponse<MatchResponseDto>.Ok(result, "Match confirmed successfully."));
    }

    /// <summary>
    /// US-10: List pending ownership claims for side-by-side review.
    /// </summary>
    /// <remarks>Includes claimant details and the found item's "privateDetails" for verification.</remarks>
    [HttpGet("claims/pending")]
    [ProducesResponseType(typeof(ApiResponse<List<PendingClaimReviewDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetPendingClaims()
    {
        var claims = await _officerService.GetPendingClaimsAsync();
        return Ok(ApiResponse<List<PendingClaimReviewDto>>.Ok(claims, "Pending claims retrieved."));
    }

    /// <summary>
    /// US-10: Approve a pending claim.
    /// </summary>
    /// <remarks>Marks the item "Claimed" and auto-rejects all other pending claims for that item.</remarks>
    [HttpPatch("claims/{id:int}/approve")]
    [ProducesResponseType(typeof(ApiResponse<ApproveClaimResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> ApproveClaim(int id)
    {
        var officerUserId = GetCurrentUserId();
        var result = await _officerService.ApproveClaimAsync(id, officerUserId);
        return Ok(ApiResponse<ApproveClaimResponseDto>.Ok(result, "Claim approved and other pending claims rejected."));
    }

    /// <summary>
    /// US-10: Reject a pending claim with a reason.
    /// </summary>
    [HttpPatch("claims/{id:int}/reject")]
    [ProducesResponseType(typeof(ApiResponse<RejectClaimResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> RejectClaim(int id, [FromBody] RejectClaimRequest request)
    {
        var officerUserId = GetCurrentUserId();
        var result = await _officerService.RejectClaimAsync(id, officerUserId, request);
        return Ok(ApiResponse<RejectClaimResponseDto>.Ok(result, "Claim rejected."));
    }

    /// <summary>
    /// US-11: Record item handover to an approved claimant.
    /// </summary>
    /// <remarks>Marks the found item "Returned" and, if matched, resolves the linked lost report.</remarks>
    [HttpPost("handovers")]
    [ProducesResponseType(typeof(ApiResponse<HandoverResponseDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> RecordHandover([FromBody] RecordHandoverRequest request)
    {
        var officerUserId = GetCurrentUserId();
        var result = await _officerService.RecordHandoverAsync(officerUserId, request);
        return StatusCode(StatusCodes.Status201Created,
            ApiResponse<HandoverResponseDto>.Ok(result, "Item handover recorded successfully."));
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
