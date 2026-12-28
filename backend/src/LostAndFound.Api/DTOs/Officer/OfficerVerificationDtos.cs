namespace LostAndFound.Api.DTOs.Officer;

/// <summary>
/// US-07 pending verification queue row (officer only; includes privateDetails).
/// </summary>
public class PendingFoundItemDto
{
    public int FoundItemId { get; set; }
    public string ReferenceCode { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public int CategoryId { get; set; }
    public string CategoryName { get; set; } = string.Empty;
    public int LocationId { get; set; }
    public string LocationName { get; set; } = string.Empty;
    public string PublicDescription { get; set; } = string.Empty;
    public string? PrivateDetails { get; set; }
    public DateOnly DateFound { get; set; }
    public string Status { get; set; } = string.Empty;
    public int FoundByUserId { get; set; }
    public string FoundByName { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}

/// <summary>
/// US-07 verify request body.
/// </summary>
public class VerifyFoundItemRequest
{
    /// <summary>Storage bin/location code where the item is kept; required, max 40 characters.</summary>
    public string? StorageBinCode { get; set; }
}

/// <summary>
/// US-07 verify response payload.
/// </summary>
public class VerifyFoundItemResponseDto
{
    public int FoundItemId { get; set; }
    public string Status { get; set; } = string.Empty;
    public string StorageBinCode { get; set; } = string.Empty;
    public int CheckedByUserId { get; set; }
    public DateTime CheckedAt { get; set; }
}

/// <summary>
/// US-07 reject request body.
/// </summary>
public class RejectFoundItemRequest
{
    /// <summary>Reason the item is rejected; required, max 500 characters.</summary>
    public string? RejectionNote { get; set; }
}

/// <summary>
/// US-07 reject response payload.
/// </summary>
public class RejectFoundItemResponseDto
{
    public int FoundItemId { get; set; }
    public string Status { get; set; } = string.Empty;
    public string RejectionNote { get; set; } = string.Empty;
    public int CheckedByUserId { get; set; }
    public DateTime CheckedAt { get; set; }
}
