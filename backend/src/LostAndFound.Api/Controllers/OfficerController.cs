using LostAndFound.Api.DTOs.Common;
using LostAndFound.Api.DTOs.Officer;
using LostAndFound.Api.Helpers;
using LostAndFound.Api.Middleware;
using LostAndFound.Api.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LostAndFound.Api.Controllers;

/// <summary>
/// Officer-only workflows: verification (US-07), matching (US-08), claim review (US-10), handover (US-11),
/// plus inventory, match records, and handover receipt history.
/// </summary>
[ApiController]
[Route("api/officer")]
[Authorize(Roles = "Lost & Found Officer")]
public class OfficerController : ControllerBase
{
    private readonly IOfficerService _officerService;

    public OfficerController(IOfficerService officerService) => _officerService = officerService;

    /// <summary>
    /// US-07: List found items awaiting verification (oldest first).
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
    /// List officer inventory (all statuses) with optional status/keyword filters and pagination.
    /// </summary>
    /// <remarks>Returns officer-only fields such as privateDetails, storage bin, rejection note, and match/claim linkage.</remarks>
    /// <param name="status">Optional exact status: Pending Verification, Available, Claimed, Returned, or Rejected.</param>
    /// <param name="keyword">Optional case-insensitive match on title, public description, or reference code.</param>
    /// <param name="page">1-based page number (default 1).</param>
    /// <param name="pageSize">Items per page (default 12, maximum 100).</param>
    [HttpGet("found-items")]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<OfficerFoundItemDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetFoundItems(
        [FromQuery] string? status,
        [FromQuery] string? keyword,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = PaginationHelper.DefaultPageSize)
    {
        var result = await _officerService.GetFoundItemsAsync(status, keyword, page, pageSize);
        return Ok(ApiResponse<PagedResult<OfficerFoundItemDto>>.Ok(result, "Found items retrieved."));
    }

    /// <summary>
    /// Get one found item with full officer details regardless of status.
    /// </summary>
    [HttpGet("found-items/{id:int}")]
    [ProducesResponseType(typeof(ApiResponse<OfficerFoundItemDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetFoundItemById(int id)
    {
        var item = await _officerService.GetFoundItemByIdAsync(id);
        return Ok(ApiResponse<OfficerFoundItemDto>.Ok(item, "Found item retrieved."));
    }

    /// <summary>
    /// US-07: Verify and publish a pending found item (sets status to Available).
    /// </summary>
    /// <remarks>Requires a storageBinCode. Only items in "Pending Verification" can be verified.</remarks>
    [HttpPatch("found-items/{id:int}/verify")]
    [AuditActionFilter("Verify", "FoundItem")]
    [ProducesResponseType(typeof(ApiResponse<VerifyFoundItemResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> VerifyFoundItem(int id, [FromBody] VerifyFoundItemRequest request)
    {
        var result = await _officerService.VerifyFoundItemAsync(id, User.GetUserId(), request);
        return Ok(ApiResponse<VerifyFoundItemResponseDto>.Ok(result, "Found item verified and published."));
    }

    /// <summary>
    /// US-07: Reject a pending found item with a note.
    /// </summary>
    /// <remarks>Requires a rejectionNote. Only items in "Pending Verification" can be rejected.</remarks>
    [HttpPatch("found-items/{id:int}/reject")]
    [AuditActionFilter("Reject", "FoundItem")]
    [ProducesResponseType(typeof(ApiResponse<RejectFoundItemResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> RejectFoundItem(int id, [FromBody] RejectFoundItemRequest request)
    {
        var result = await _officerService.RejectFoundItemAsync(id, User.GetUserId(), request);
        return Ok(ApiResponse<RejectFoundItemResponseDto>.Ok(result, "Found item rejected."));
    }

    /// <summary>
    /// US-08: Get ranked suggested matches for an unmatched Available found item.
    /// </summary>
    /// <remarks>Ranks Open unmatched lost reports in the same category by location match and date proximity.</remarks>
    [HttpGet("found-items/{id:int}/suggested-matches")]
    [ProducesResponseType(typeof(ApiResponse<List<SuggestedMatchDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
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
    [AuditActionFilter("ConfirmMatch", "Match")]
    [ProducesResponseType(typeof(ApiResponse<MatchResponseDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> ConfirmMatch([FromBody] ConfirmMatchRequest request)
    {
        var result = await _officerService.ConfirmMatchAsync(User.GetUserId(), request);
        return StatusCode(StatusCodes.Status201Created,
            ApiResponse<MatchResponseDto>.Ok(result, "Match confirmed successfully."));
    }

    /// <summary>
    /// List confirmed matches with pagination.
    /// </summary>
    /// <param name="page">1-based page number (default 1).</param>
    /// <param name="pageSize">Items per page (default 12, maximum 100).</param>
    [HttpGet("matches")]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<MatchDetailDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetMatches(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = PaginationHelper.DefaultPageSize)
    {
        var result = await _officerService.GetMatchesAsync(page, pageSize);
        return Ok(ApiResponse<PagedResult<MatchDetailDto>>.Ok(result, "Matches retrieved."));
    }

    /// <summary>
    /// Get one match record by id.
    /// </summary>
    [HttpGet("matches/{id:int}")]
    [ProducesResponseType(typeof(ApiResponse<MatchDetailDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetMatchById(int id)
    {
        var match = await _officerService.GetMatchByIdAsync(id);
        return Ok(ApiResponse<MatchDetailDto>.Ok(match, "Match retrieved."));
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
    /// List approved claims, optionally limited to claims still awaiting handover.
    /// </summary>
    /// <param name="readyOnly">When true, returns only approved claims with no handover recorded yet. Default false returns all approved claims with isHandedOver/handoverId/handedOverAt.</param>
    [HttpGet("claims/approved")]
    [ProducesResponseType(typeof(ApiResponse<List<ApprovedClaimDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetApprovedClaims([FromQuery] bool readyOnly = false)
    {
        var claims = await _officerService.GetApprovedClaimsAsync(readyOnly);
        return Ok(ApiResponse<List<ApprovedClaimDto>>.Ok(claims, "Approved claims retrieved."));
    }

    /// <summary>
    /// US-10: Approve a pending claim.
    /// </summary>
    /// <remarks>Marks the item "Claimed" and auto-rejects all other pending claims for that item.</remarks>
    [HttpPatch("claims/{id:int}/approve")]
    [AuditActionFilter("Approve", "Claim")]
    [ProducesResponseType(typeof(ApiResponse<ApproveClaimResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> ApproveClaim(int id)
    {
        var result = await _officerService.ApproveClaimAsync(id, User.GetUserId());
        return Ok(ApiResponse<ApproveClaimResponseDto>.Ok(result, "Claim approved and other pending claims rejected."));
    }

    /// <summary>
    /// US-10: Reject a pending claim with a reason.
    /// </summary>
    [HttpPatch("claims/{id:int}/reject")]
    [AuditActionFilter("Reject", "Claim")]
    [ProducesResponseType(typeof(ApiResponse<RejectClaimResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> RejectClaim(int id, [FromBody] RejectClaimRequest request)
    {
        var result = await _officerService.RejectClaimAsync(id, User.GetUserId(), request);
        return Ok(ApiResponse<RejectClaimResponseDto>.Ok(result, "Claim rejected."));
    }

    /// <summary>
    /// US-11: Record item handover to an approved claimant.
    /// </summary>
    /// <remarks>Marks the found item "Returned" and, if matched, resolves the linked lost report. Returns the full receipt (ID document number masked).</remarks>
    [HttpPost("handovers")]
    [AuditActionFilter("RecordHandover", "Handover")]
    [ProducesResponseType(typeof(ApiResponse<HandoverResponseDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> RecordHandover([FromBody] RecordHandoverRequest request)
    {
        var result = await _officerService.RecordHandoverAsync(User.GetUserId(), request);
        return StatusCode(StatusCodes.Status201Created,
            ApiResponse<HandoverResponseDto>.Ok(result, "Item handover recorded successfully."));
    }

    /// <summary>
    /// List recorded handovers (history/receipts) with pagination, newest first.
    /// </summary>
    /// <param name="page">1-based page number (default 1).</param>
    /// <param name="pageSize">Items per page (default 12, maximum 100).</param>
    [HttpGet("handovers")]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<HandoverResponseDto>>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    public async Task<IActionResult> GetHandovers(
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = PaginationHelper.DefaultPageSize)
    {
        var result = await _officerService.GetHandoversAsync(page, pageSize);
        return Ok(ApiResponse<PagedResult<HandoverResponseDto>>.Ok(result, "Handovers retrieved."));
    }

    /// <summary>
    /// Get one handover receipt by id (ID document number is masked).
    /// </summary>
    [HttpGet("handovers/{id:int}")]
    [ProducesResponseType(typeof(ApiResponse<HandoverResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetHandoverById(int id)
    {
        var handover = await _officerService.GetHandoverByIdAsync(id);
        return Ok(ApiResponse<HandoverResponseDto>.Ok(handover, "Handover receipt retrieved."));
    }
}
