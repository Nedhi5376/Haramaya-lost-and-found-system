using LostAndFound.Api.DTOs.Claims;
using LostAndFound.Api.DTOs.Common;
using LostAndFound.Api.Helpers;
using LostAndFound.Api.Middleware;
using LostAndFound.Api.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace LostAndFound.Api.Controllers;

/// <summary>
/// US-09: Campus User ownership claim submission and withdrawal.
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
    /// <remarks>
    /// Each Campus User may have only one active (Pending or Approved) claim per item.
    /// Users cannot claim items they reported as found, and a matched item is reserved for the reporter of its matched lost report.
    /// </remarks>
    [HttpPost]
    [AuditActionFilter("Submit", "Claim")]
    [EnableRateLimiting("submissions")]
    [ProducesResponseType(typeof(ApiResponse<ClaimSubmittedResponseDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> SubmitClaim([FromBody] CreateClaimRequest request)
    {
        var result = await _claimService.SubmitClaimAsync(User.GetUserId(), request);

        return StatusCode(StatusCodes.Status201Created,
            ApiResponse<ClaimSubmittedResponseDto>.Ok(result, "Claim submitted successfully."));
    }

    /// <summary>
    /// Withdraw the caller's own Pending claim before it is reviewed.
    /// </summary>
    /// <remarks>Only Pending claims can be withdrawn. Approved or Rejected claims stay in history.</remarks>
    [HttpDelete("{id:int}")]
    [AuditActionFilter("Withdraw", "Claim")]
    [ProducesResponseType(typeof(ApiResponse<WithdrawnClaimResponseDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status403Forbidden)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ApiResponse<object>), StatusCodes.Status409Conflict)]
    public async Task<IActionResult> WithdrawClaim(int id)
    {
        var result = await _claimService.WithdrawClaimAsync(id, User.GetUserId());
        return Ok(ApiResponse<WithdrawnClaimResponseDto>.Ok(result, "Claim withdrawn successfully."));
    }
}
