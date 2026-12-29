using LostAndFound.Api.Helpers;
using LostAndFound.Api.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Mvc.Infrastructure;

namespace LostAndFound.Api.Middleware;

public class AuditActionFilterAttribute : ActionFilterAttribute
{
    private readonly string _action;
    private readonly string _entityType;

    public AuditActionFilterAttribute(string action, string entityType)
    {
        _action = action;
        _entityType = entityType;
    }

    public override async Task OnActionExecutionAsync(ActionExecutingContext context, ActionExecutionDelegate next)
    {
        var resultContext = await next();
        var statusCode = resultContext.Result is IStatusCodeActionResult statusResult
            ? statusResult.StatusCode ?? StatusCodes.Status200OK
            : StatusCodes.Status200OK;
        if (resultContext.Exception is not null || statusCode >= StatusCodes.Status400BadRequest)
            return;

        int? userId = context.HttpContext.User.Identity?.IsAuthenticated == true
            ? context.HttpContext.User.GetUserId()
            : null;
        var ip = context.HttpContext.Connection.RemoteIpAddress?.ToString();

        int? entityId = context.ActionArguments.Values
            .OfType<int>()
            .Select(value => (int?)value)
            .FirstOrDefault();

        var auditService = context.HttpContext.RequestServices.GetRequiredService<IAuditService>();
        await auditService.LogAsync(
            userId,
            _action,
            _entityType,
            entityId,
            oldValues: null,
            newValues: null,
            ipAddress: ip);
    }
}
