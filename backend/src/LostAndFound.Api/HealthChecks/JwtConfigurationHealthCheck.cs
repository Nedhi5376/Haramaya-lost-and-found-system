using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.Options;

namespace LostAndFound.Api.HealthChecks;

/// <summary>
/// Validates that JWT configuration (issuer, audience, signing key) is present
/// and that the signing key meets the minimum 32-byte requirement.
/// </summary>
public class JwtConfigurationHealthCheck : IHealthCheck
{
    private const int MinimumKeyBytes = 32;

    private readonly string? _issuer;
    private readonly string? _audience;
    private readonly string? _key;

    public JwtConfigurationHealthCheck(
        string? issuer,
        string? audience,
        string? key)
    {
        _issuer = issuer;
        _audience = audience;
        _key = key;
    }

    public Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        var issues = new List<string>();

        if (string.IsNullOrWhiteSpace(_issuer))
            issues.Add("Jwt:Issuer is not configured.");

        if (string.IsNullOrWhiteSpace(_audience))
            issues.Add("Jwt:Audience is not configured.");

        if (string.IsNullOrWhiteSpace(_key))
            issues.Add("Jwt:Key is not configured.");
        else if (_key.Length > 0 && System.Text.Encoding.UTF8.GetByteCount(_key) < MinimumKeyBytes)
            issues.Add($"Jwt:Key must be at least {MinimumKeyBytes} UTF-8 bytes.");

        if (issues.Count > 0)
        {
            return Task.FromResult(
                HealthCheckResult.Unhealthy(
                    description: string.Join(" ", issues)));
        }

        return Task.FromResult(
            HealthCheckResult.Healthy(
                description: "JWT issuer, audience, and signing key are configured."));
    }
}
