namespace LostAndFound.Api.DTOs.Claims;

/// <summary>
/// US-09 request body for POST /api/claims.
/// </summary>
public class CreateClaimRequest
{
    /// <summary>Id of an Available found item.</summary>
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
