using Microsoft.AspNetCore.Authorization;
using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace LostAndFound.Api.Helpers;

/// <summary>
/// Appends the endpoint's access level (public or allowed role(s)) to Swagger descriptions so frontend
/// developers can see authorization requirements directly in the OpenAPI UI.
/// </summary>
public class SwaggerAuthorizationFilter : IOperationFilter
{
    public void Apply(OpenApiOperation operation, OperationFilterContext context)
    {
        var methodAttributes = context.MethodInfo.GetCustomAttributes(true).OfType<IAuthorizeData>();
        var typeAttributes = context.MethodInfo.DeclaringType?.GetCustomAttributes(true).OfType<IAuthorizeData>()
                             ?? Enumerable.Empty<IAuthorizeData>();
        var claims = methodAttributes.Concat(typeAttributes).ToList();

        string accessText;
        if (claims.Count == 0)
        {
            accessText = "**Access:** Public (no Bearer token required).";
        }
        else
        {
            var roles = claims
                .SelectMany(c => (c.Roles ?? string.Empty)
                    .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                .Distinct(StringComparer.Ordinal)
                .ToList();

            accessText = roles.Count > 0
                ? $"**Access:** Requires Bearer token — role(s): {string.Join(", ", roles)}."
                : "**Access:** Requires Bearer token (any authenticated role).";
        }

        operation.Description = string.IsNullOrWhiteSpace(operation.Description)
            ? accessText
            : $"{operation.Description}\n\n{accessText}";
    }
}
