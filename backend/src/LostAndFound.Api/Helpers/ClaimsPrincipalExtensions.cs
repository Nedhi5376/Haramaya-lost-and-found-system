using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

namespace LostAndFound.Api.Helpers;

/// <summary>
/// Shared helpers for reading the authenticated user's identity from JWT claims.
/// </summary>
public static class ClaimsPrincipalExtensions
{
    /// <summary>
    /// Returns the authenticated user's database id from the token's "sub" claim.
    /// Throws a 401 <see cref="AppException"/> if the claim is missing or malformed.
    /// </summary>
    public static int GetUserId(this ClaimsPrincipal principal)
    {
        var sub = principal.FindFirstValue(JwtRegisteredClaimNames.Sub)
               ?? principal.FindFirstValue(ClaimTypes.NameIdentifier);

        if (!int.TryParse(sub, out var userId) || userId <= 0)
            throw new AppException("Invalid user token.", StatusCodes.Status401Unauthorized);

        return userId;
    }
}
