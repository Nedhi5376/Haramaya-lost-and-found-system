using System.ComponentModel.DataAnnotations;

namespace LostAndFound.Api.DTOs.Claims;

/// <summary>
/// US-09 request body for POST /api/claims.
/// </summary>
public class CreateClaimRequest
{
    /// <summary>Id of an Available found item (must be greater than 0).</summary>
    [Range(1, int.MaxValue, ErrorMessage = "Found item id must be a positive number.")]
    public int FoundItemId { get; set; }

    /// <summary>Proof of ownership; required, 15 to 1000 characters.</summary>
    public string? ProofDescription { get; set; }

    /// <summary>Contact phone number; required, max 25 characters.</summary>
    public string? ContactPhone { get; set; }
}

/// <summary>
/// US-09 response payload.
/// </summary>
public class ClaimSubmittedResponseDto
{
    public int ClaimId { get; set; }
    public int FoundItemId { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTime SubmittedAt { get; set; }
}

/// <summary>
/// Response payload for DELETE /api/claims/{id} (withdrawing a Pending claim).
/// </summary>
public class WithdrawnClaimResponseDto
{
    public int ClaimId { get; set; }
    public int FoundItemId { get; set; }
}
