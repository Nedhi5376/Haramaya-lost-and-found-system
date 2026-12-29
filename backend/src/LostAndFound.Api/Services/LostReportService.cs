using System.Linq.Expressions;
using LostAndFound.Api.Data;
using LostAndFound.Api.DTOs.Common;
using LostAndFound.Api.DTOs.LostReports;
using LostAndFound.Api.Helpers;
using LostAndFound.Api.Models;
using LostAndFound.Api.Services.Interfaces;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Hosting;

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
    private readonly IWebHostEnvironment _env;

    public LostReportService(AppDbContext db, IWebHostEnvironment env)
    {
        _db = db;
        _env = env;
    }

    public async Task<UpdatedLostReportResponseDto> ReplacePhotoAsync(
        int lostReportId, int userId, IFormFile photo)
    {
        var report = await GetEditableReportAsync(lostReportId, userId);
        var contentType = photo.ContentType.ToLowerInvariant();
        if (contentType is not ("image/jpeg" or "image/png"))
            throw new AppException("Only JPG and PNG images are allowed.", StatusCodes.Status400BadRequest);
        if (photo.Length is <= 0 or > 2 * 1024 * 1024)
            throw new AppException("Photo size must be between 1 byte and 2 MB.", StatusCodes.Status400BadRequest);
        await EnsureValidImageSignatureAsync(photo, contentType);

        var extension = contentType == "image/png" ? ".png" : ".jpg";
        var fileName = $"{Guid.NewGuid():N}{extension}";
        var uploadsDir = Path.Combine(_env.ContentRootPath, "Uploads", "lost-photos");
        Directory.CreateDirectory(uploadsDir);
        var newFilePath = Path.Combine(uploadsDir, fileName);
        var oldPhotoPath = report.PhotoPath;

        try
        {
            await using (var input = photo.OpenReadStream())
            await using (var output = new FileStream(newFilePath, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                await input.CopyToAsync(output);

            report.PhotoPath = $"/uploads/lost-photos/{fileName}";
            report.PhotoContentType = contentType;
            report.PhotoSizeBytes = checked((int)photo.Length);
            report.UpdatedAt = DateTime.UtcNow;
            await _db.SaveChangesAsync();
        }
        catch
        {
            if (File.Exists(newFilePath)) File.Delete(newFilePath);
            throw;
        }

        DeleteManagedPhoto(oldPhotoPath);
        return MapUpdated(report);
    }

    public async Task<UpdatedLostReportResponseDto> RemovePhotoAsync(int lostReportId, int userId)
    {
        var report = await GetEditableReportAsync(lostReportId, userId);
        var oldPhotoPath = report.PhotoPath;
        report.PhotoPath = null;
        report.PhotoContentType = null;
        report.PhotoSizeBytes = null;
        report.UpdatedAt = DateTime.UtcNow;
        await _db.SaveChangesAsync();
        DeleteManagedPhoto(oldPhotoPath);
        return MapUpdated(report);
    }

    private async Task<LostReport> GetEditableReportAsync(int lostReportId, int userId)
    {
        var report = await _db.LostReports.FirstOrDefaultAsync(lr => lr.LostReportId == lostReportId);
        if (report is null)
            throw new AppException("Lost report not found.", StatusCodes.Status404NotFound);
        if (report.ReporterUserId != userId)
            throw new AppException("You can only modify your own lost reports.", StatusCodes.Status403Forbidden);
        if (report.Status != "Open")
            throw new AppException("Matched or resolved reports cannot be modified.", StatusCodes.Status409Conflict);
        return report;
    }

    private static UpdatedLostReportResponseDto MapUpdated(LostReport report) => new()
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

    private void DeleteManagedPhoto(string? photoPath)
    {
        const string managedPrefix = "/uploads/lost-photos/";
        if (string.IsNullOrEmpty(photoPath) || !photoPath.StartsWith(managedPrefix, StringComparison.Ordinal))
            return;
        var fileName = Path.GetFileName(photoPath);
        if (string.IsNullOrEmpty(fileName)) return;
        var fullPath = Path.Combine(_env.ContentRootPath, "Uploads", "lost-photos", fileName);
        if (File.Exists(fullPath)) File.Delete(fullPath);
    }

    private static async Task EnsureValidImageSignatureAsync(IFormFile photo, string contentType)
    {
        await using var stream = photo.OpenReadStream();
        var header = new byte[8];
        var bytesRead = await stream.ReadAsync(header.AsMemory());
        var valid = contentType switch
        {
            "image/jpeg" => bytesRead >= 3 && header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF,
            "image/png" => bytesRead >= 8 && header[0] == 0x89 && header[1] == 0x50 &&
                           header[2] == 0x4E && header[3] == 0x47 && header[4] == 0x0D &&
                           header[5] == 0x0A && header[6] == 0x1A && header[7] == 0x0A,
            _ => false
        };
        if (!valid)
            throw new AppException("File content does not match a valid JPEG or PNG image.",
                StatusCodes.Status400BadRequest);
    }

    public async Task<UpdatedLostReportResponseDto> UpdateLostReportAsync(
        int lostReportId, int userId, UpdateLostReportRequest request)
    {
        var report = await _db.LostReports.FirstOrDefaultAsync(lr => lr.LostReportId == lostReportId);
        if (report is null)
            throw new AppException("Lost report not found.", StatusCodes.Status404NotFound);

        if (report.ReporterUserId != userId)
            throw new AppException("You can only modify your own lost reports.", StatusCodes.Status403Forbidden);

        if (report.Status != "Open")
            throw new AppException("Matched or resolved reports cannot be modified.", StatusCodes.Status409Conflict);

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

        return MapUpdated(report);
    }

    public async Task<CancelLostReportResponseDto> CancelLostReportAsync(int lostReportId, int userId)
    {
        var report = await _db.LostReports.FirstOrDefaultAsync(lr => lr.LostReportId == lostReportId);
        if (report is null)
            throw new AppException("Lost report not found.", StatusCodes.Status404NotFound);

        if (report.ReporterUserId != userId)
            throw new AppException("You can only modify your own lost reports.", StatusCodes.Status403Forbidden);

        if (report.Status != "Open")
            throw new AppException("Matched or resolved reports cannot be modified.", StatusCodes.Status409Conflict);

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
