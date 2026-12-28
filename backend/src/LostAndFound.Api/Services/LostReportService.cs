using System.Linq.Expressions;
using LostAndFound.Api.Data;
using LostAndFound.Api.DTOs.Common;
using LostAndFound.Api.DTOs.LostReports;
using LostAndFound.Api.Helpers;
using LostAndFound.Api.Models;
using LostAndFound.Api.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace LostAndFound.Api.Services;

public class LostReportService : ILostReportService
{
    private static readonly string[] AllowedStatuses = ["Open", "Matched", "Resolved", "Cancelled"];

    private static readonly Expression<Func<LostReport, LostReportDetailDto>> DetailProjection = lr => new()
    {
        LostReportId = lr.LostReportId,
        ReferenceCode = lr.ReferenceCode,
        CategoryId = lr.CategoryId,
        CategoryName = lr.Category.CategoryName,
        LocationId = lr.LocationId,
        LocationName = lr.Location.LocationName,
        Title = lr.Title,
        Description = lr.Description,
        DateLost = lr.DateLost,
        PhotoUrl = lr.PhotoPath,
        Status = lr.Status,
        MatchId = lr.Match == null ? null : (int?)lr.Match.MatchId,
        MatchedFoundItemId = lr.Match == null ? null : (int?)lr.Match.FoundItemId,
        MatchedFoundItemReferenceCode = lr.Match == null ? null : lr.Match.FoundItem.ReferenceCode,
        CreatedAt = lr.CreatedAt,
        UpdatedAt = lr.UpdatedAt
    };

    private readonly AppDbContext _db;

    public LostReportService(AppDbContext db) => _db = db;

    public async Task<UpdatedLostReportResponseDto> UpdateLostReportAsync(
        int lostReportId, int userId, UpdateLostReportRequest request)
    {
        var report = await _db.LostReports.FirstOrDefaultAsync(lr => lr.LostReportId == lostReportId);
        if (report is null)
            throw new AppException("Lost report not found.", StatusCodes.Status404NotFound);

        if (report.ReporterUserId != userId)
            throw new AppException("You can only modify your own lost reports.", StatusCodes.Status403Forbidden);

        if (report.Status != "Open")
            throw new AppException("Only Open lost reports can be modified.", StatusCodes.Status409Conflict);

        if (!request.DateLost.HasValue)
            throw new AppException("Date lost is required.", StatusCodes.Status400BadRequest);

        if (request.DateLost.Value > DateOnly.FromDateTime(DateTime.UtcNow))
            throw new AppException("Date lost cannot be in the future.", StatusCodes.Status400BadRequest);

        var title = request.Title.Trim();
        var description = request.Description.Trim();
        if (string.IsNullOrWhiteSpace(title))
            throw new AppException("Title is required.", StatusCodes.Status400BadRequest);
        if (title.Length > 100)
            throw new AppException("Title cannot exceed 100 characters.", StatusCodes.Status400BadRequest);
        if (string.IsNullOrWhiteSpace(description))
            throw new AppException("Description is required.", StatusCodes.Status400BadRequest);
        if (description.Length > 1000)
            throw new AppException("Description cannot exceed 1000 characters.", StatusCodes.Status400BadRequest);

        await ReferenceValidationHelper.EnsureActiveReferencesAsync(_db, request.CategoryId, request.LocationId);

        report.Title = title;
        report.CategoryId = request.CategoryId;
        report.LocationId = request.LocationId;
        report.DateLost = request.DateLost.Value;
        report.Description = description;
        report.UpdatedAt = DateTime.UtcNow;

        await _db.SaveChangesAsync();

        return new UpdatedLostReportResponseDto
        {
            LostReportId = report.LostReportId,
            ReferenceCode = report.ReferenceCode,
            CategoryId = report.CategoryId,
            LocationId = report.LocationId,
            Title = report.Title,
            Description = report.Description,
            DateLost = report.DateLost,
            PhotoUrl = report.PhotoPath,
            Status = report.Status,
            CreatedAt = report.CreatedAt,
            UpdatedAt = report.UpdatedAt
        };
    }

    public async Task<CancelLostReportResponseDto> CancelLostReportAsync(int lostReportId, int userId)
    {
        var report = await _db.LostReports.FirstOrDefaultAsync(lr => lr.LostReportId == lostReportId);
        if (report is null)
            throw new AppException("Lost report not found.", StatusCodes.Status404NotFound);

        if (report.ReporterUserId != userId)
            throw new AppException("You can only modify your own lost reports.", StatusCodes.Status403Forbidden);

        if (report.Status != "Open")
            throw new AppException("Only Open lost reports can be cancelled.", StatusCodes.Status409Conflict);

        var now = DateTime.UtcNow;
        report.Status = "Cancelled";
        report.UpdatedAt = now;

        await _db.SaveChangesAsync();

        return new CancelLostReportResponseDto
        {
            LostReportId = report.LostReportId,
            Status = report.Status,
            UpdatedAt = now
        };
    }

    public async Task<PagedResult<LostReportDetailDto>> GetMyLostReportsAsync(
        int userId, string? status, int page, int pageSize)
    {
        if (!string.IsNullOrWhiteSpace(status) && !AllowedStatuses.Contains(status.Trim(), StringComparer.Ordinal))
            throw new AppException("Invalid status filter.", StatusCodes.Status400BadRequest);

        var (safePage, safePageSize) = PaginationHelper.Normalize(page, pageSize);

        var query = _db.LostReports
            .AsNoTracking()
            .Where(lr => lr.ReporterUserId == userId);

        if (!string.IsNullOrWhiteSpace(status))
        {
            var statusFilter = status.Trim();
            query = query.Where(lr => lr.Status == statusFilter);
        }

        var totalCount = await query.CountAsync();
        var skip = PaginationHelper.GetSkip(safePage, safePageSize, totalCount);

        var items = skip is null
            ? new List<LostReportDetailDto>()
            : await query
                .OrderByDescending(lr => lr.CreatedAt)
                .ThenByDescending(lr => lr.LostReportId)
                .Skip(skip.Value)
                .Take(safePageSize)
                .Select(DetailProjection)
                .ToListAsync();

        return PaginationHelper.Create(items, totalCount, safePage, safePageSize);
    }

    public async Task<LostReportDetailDto> GetLostReportByIdAsync(int lostReportId, int userId)
    {
        var report = await _db.LostReports
            .AsNoTracking()
            .FirstOrDefaultAsync(lr => lr.LostReportId == lostReportId);
        if (report is null)
            throw new AppException("Lost report not found.", StatusCodes.Status404NotFound);

        if (report.ReporterUserId != userId)
            throw new AppException("You can only view your own lost reports.", StatusCodes.Status403Forbidden);

        return await _db.LostReports
            .AsNoTracking()
            .Where(lr => lr.LostReportId == lostReportId)
            .Select(DetailProjection)
            .FirstAsync();
    }
}
