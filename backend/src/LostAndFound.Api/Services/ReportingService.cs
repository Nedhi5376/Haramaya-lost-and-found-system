using LostAndFound.Api.Data;
using LostAndFound.Api.DTOs.Reporting;
using LostAndFound.Api.Helpers;
using LostAndFound.Api.Models;
using LostAndFound.Api.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace LostAndFound.Api.Services;

public class ReportingService : IReportingService
{
    private const long MaxPhotoBytes = 2 * 1024 * 1024; // 2 MB
    private static readonly string[] AllowedContentTypes = ["image/jpeg", "image/png"];

    private readonly AppDbContext _db;
    private readonly IWebHostEnvironment _env;

    public ReportingService(AppDbContext db, IWebHostEnvironment env)
    {
        _db = db;
        _env = env;
    }

    public async Task<LostReportResponseDto> CreateLostReportAsync(int userId, CreateLostReportRequest request)
    {
        if (!request.DateLost.HasValue)
            throw new AppException("Date lost is required.", StatusCodes.Status400BadRequest);

        if (request.DateLost.Value > DateOnly.FromDateTime(DateTime.UtcNow))
            throw new AppException("Date lost cannot be in the future.", StatusCodes.Status400BadRequest);

        await ReferenceValidationHelper.EnsureActiveReferencesAsync(_db, request.CategoryId, request.LocationId);

        string? photoPath = null;
        string? photoContentType = null;
        int? photoSizeBytes = null;
        string? uploadedFilePath = null;

        if (request.Photo is { Length: > 0 })
        {
            var contentType = request.Photo.ContentType.ToLowerInvariant();
            if (!AllowedContentTypes.Contains(contentType))
                throw new AppException("Only JPG and PNG images are allowed.", StatusCodes.Status400BadRequest);

            if (request.Photo.Length > MaxPhotoBytes)
                throw new AppException("Photo size must be 2 MB or less.", StatusCodes.Status400BadRequest);

            await EnsureValidImageSignatureAsync(request.Photo, contentType);

            var ext = contentType == "image/png" ? ".png" : ".jpg";
            var uploadsDir = Path.Combine(_env.ContentRootPath, "Uploads", "lost-photos");
            Directory.CreateDirectory(uploadsDir);

            var fileName = $"{Guid.NewGuid():N}{ext}";
            var fullPath = Path.Combine(uploadsDir, fileName);

            await using (var stream = request.Photo.OpenReadStream())
            await using (var fileStream = new FileStream(fullPath, FileMode.Create))
            {
                await stream.CopyToAsync(fileStream);
            }

            uploadedFilePath = fullPath;
            photoPath = $"/uploads/lost-photos/{fileName}";
            photoContentType = contentType;
            photoSizeBytes = (int)request.Photo.Length;
        }

        var now = DateTime.UtcNow;
        var report = new LostReport
        {
            ReporterUserId = userId,
            CategoryId = request.CategoryId,
            LocationId = request.LocationId,
            Title = request.Title.Trim(),
            Description = request.Description.Trim(),
            DateLost = request.DateLost.Value,
            PhotoPath = photoPath,
            PhotoContentType = photoContentType,
            PhotoSizeBytes = photoSizeBytes,
            Status = "Open",
            CreatedAt = now,
            UpdatedAt = now
        };

        try
        {
            var saved = false;
            for (var attempt = 0; attempt < 10 && !saved; attempt++)
            {
                report.ReferenceCode = await GenerateUniqueLostReportCodeAsync();
                _db.LostReports.Add(report);
                try
                {
                    await _db.SaveChangesAsync();
                    saved = true;
                }
                catch (DbUpdateException ex) when (ex.IsUniqueConstraintViolation() && attempt < 9)
                {
                    _db.Entry(report).State = EntityState.Detached;
                    report.LostReportId = 0;
                }
            }

            if (!saved)
                throw new AppException("Could not generate a unique reference code. Please try again.",
                    StatusCodes.Status500InternalServerError);
        }
        catch
        {
            if (uploadedFilePath is not null && File.Exists(uploadedFilePath))
                File.Delete(uploadedFilePath);
            throw;
        }

        return new LostReportResponseDto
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
            CreatedAt = report.CreatedAt
        };
    }

    public async Task<FoundItemResponseDto> CreateFoundItemAsync(int userId, CreateFoundItemRequest request)
    {
        if (!request.DateFound.HasValue)
            throw new AppException("Date found is required.", StatusCodes.Status400BadRequest);

        if (request.DateFound.Value > DateOnly.FromDateTime(DateTime.UtcNow))
            throw new AppException("Date found cannot be in the future.", StatusCodes.Status400BadRequest);

        var (category, location) = await ReferenceValidationHelper.EnsureActiveReferencesAsync(
            _db, request.CategoryId, request.LocationId);

        var now = DateTime.UtcNow;
        var item = new FoundItem
        {
            FoundByUserId = userId,
            CategoryId = request.CategoryId,
            LocationId = request.LocationId,
            Title = request.Title.Trim(),
            PublicDescription = request.PublicDescription.Trim(),
            PrivateDetails = string.IsNullOrWhiteSpace(request.PrivateDetails)
                ? null
                : request.PrivateDetails.Trim(),
            DateFound = request.DateFound.Value,
            Status = "Pending Verification",
            CreatedAt = now
        };

        var saved = false;
        for (var attempt = 0; attempt < 10 && !saved; attempt++)
        {
            item.ReferenceCode = await GenerateUniqueFoundItemCodeAsync();
            _db.FoundItems.Add(item);
            try
            {
                await _db.SaveChangesAsync();
                saved = true;
            }
            catch (DbUpdateException ex) when (ex.IsUniqueConstraintViolation() && attempt < 9)
            {
                _db.Entry(item).State = EntityState.Detached;
                item.FoundItemId = 0;
            }
        }

        if (!saved)
            throw new AppException("Could not generate a unique reference code. Please try again.",
                StatusCodes.Status500InternalServerError);

        return new FoundItemResponseDto
        {
            FoundItemId = item.FoundItemId,
            ReferenceCode = item.ReferenceCode,
            CategoryId = item.CategoryId,
            CategoryName = category.CategoryName,
            LocationId = item.LocationId,
            LocationName = location.LocationName,
            Title = item.Title,
            PublicDescription = item.PublicDescription,
            DateFound = item.DateFound,
            Status = item.Status,
            CreatedAt = item.CreatedAt
        };
    }

    private static async Task EnsureValidImageSignatureAsync(IFormFile photo, string contentType)
    {
        await using var stream = photo.OpenReadStream();
        var header = new byte[8];
        var bytesRead = await stream.ReadAsync(header.AsMemory(0, header.Length));

        var valid = contentType switch
        {
            "image/jpeg" => bytesRead >= 3 &&
                            header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF,
            "image/png" => bytesRead >= 8 &&
                           header[0] == 0x89 && header[1] == 0x50 && header[2] == 0x4E && header[3] == 0x47 &&
                           header[4] == 0x0D && header[5] == 0x0A && header[6] == 0x1A && header[7] == 0x0A,
            _ => false
        };

        if (!valid)
            throw new AppException("File content does not match a valid JPEG or PNG image.",
                StatusCodes.Status400BadRequest);
    }

    private async Task<string> GenerateUniqueLostReportCodeAsync()
    {
        for (var attempt = 0; attempt < 10; attempt++)
        {
            var code = ReferenceCodeHelper.GenerateLostReportCode();
            if (!await _db.LostReports.AnyAsync(lr => lr.ReferenceCode == code))
                return code;
        }
        throw new AppException("Could not generate a unique reference code. Please try again.", StatusCodes.Status500InternalServerError);
    }

    private async Task<string> GenerateUniqueFoundItemCodeAsync()
    {
        for (var attempt = 0; attempt < 10; attempt++)
        {
            var code = ReferenceCodeHelper.GenerateFoundItemCode();
            if (!await _db.FoundItems.AnyAsync(fi => fi.ReferenceCode == code))
                return code;
        }
        throw new AppException("Could not generate a unique reference code. Please try again.", StatusCodes.Status500InternalServerError);
    }
}
