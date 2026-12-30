using LostAndFound.Api.DTOs.Audit;
using LostAndFound.Api.DTOs.Common;
using LostAndFound.Api.Helpers;
using LostAndFound.Api.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace LostAndFound.Api.Controllers;

/// <summary>
/// Audit log queries (System Administrator only).
/// </summary>
[ApiController]
[Route("api/audit")]
[Authorize(Roles = "System Administrator")]
public class AuditController : ControllerBase
{
    private readonly IAuditService _auditService;

    public AuditController(IAuditService auditService) => _auditService = auditService;

    /// <summary>
    /// Query audit events with optional filters and pagination.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> Get([FromQuery] AuditQueryDto query)
    {
        var result = await _auditService.GetAuditEventsAsync(query);
        return Ok(ApiResponse<PagedResult<AuditEventDto>>.Ok(result, "Audit events retrieved."));
    }
}