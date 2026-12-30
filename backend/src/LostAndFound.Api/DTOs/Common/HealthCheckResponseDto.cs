namespace LostAndFound.Api.DTOs.Common;

/// <summary>
/// Individual health check result reported by the <c>GET /health</c> endpoint.
/// </summary>
public class HealthCheckEntryDto
{
    /// <summary>Name of the health check (for example "Database" or "JwtConfiguration").</summary>
    public string Name { get; set; } = string.Empty;

    /// <summary>Current status of the check: "Healthy", "Degraded", or "Unhealthy".</summary>
    public string Status { get; set; } = string.Empty;

    /// <summary>Human-readable description of the check result.</summary>
    public string Description { get; set; } = string.Empty;

    /// <summary>Time in milliseconds the check took to complete.</summary>
    public double DurationMilliseconds { get; set; }
}

/// <summary>
/// Aggregated health check response returned by <c>GET /health</c>.
/// Mirrors the standard <see cref="ApiResponse{T}"/> envelope so frontend
/// clients can consume it with the same error-handling pattern.
/// </summary>
public class HealthCheckResponseDto
{
    /// <summary>Overall status: "Healthy" when all checks pass, otherwise "Unhealthy".</summary>
    public string Status { get; set; } = string.Empty;

    /// <summary>Total time in milliseconds for all checks combined.</summary>
    public double TotalDurationMilliseconds { get; set; }

    /// <summary>Individual check results.</summary>
    public List<HealthCheckEntryDto> Entries { get; set; } = new();
}
