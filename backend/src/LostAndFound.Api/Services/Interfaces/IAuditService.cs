using LostAndFound.Api.DTOs.Audit;
using LostAndFound.Api.DTOs.Common;

namespace LostAndFound.Api.Services.Interfaces;

public interface IAuditService
{
    Task LogAsync(int? userId, string action, string entityType, int? entityId, string? oldValues, string? newValues, string? ipAddress, CancellationToken ct = default);
    Task<PagedResult<AuditEventDto>> GetAuditEventsAsync(AuditQueryDto query, CancellationToken ct = default);
}