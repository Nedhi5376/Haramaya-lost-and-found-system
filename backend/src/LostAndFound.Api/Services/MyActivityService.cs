using LostAndFound.Api.Data;
using LostAndFound.Api.DTOs.Dashboard;
using LostAndFound.Api.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace LostAndFound.Api.Services;

public class MyActivityService : IMyActivityService
{
    private const string PotentialMatchNotice =
        "A potential match has been recorded by the Lost & Found Office. Please wait for officer verification or contact the office.";

    private readonly AppDbContext _db;

    public MyActivityService(AppDbContext db) => _db = db;

    public async Task<MyActivityResponseDto> GetMyActivityAsync(int userId)
    {
        var lostReports = await _db.LostReports
            .AsNoTracking()
            .Where(lr => lr.ReporterUserId == userId)
            .OrderByDescending(lr => lr.CreatedAt)
            .ThenByDescending(lr => lr.LostReportId)
            .Select(lr => new MyLostReportDto
            {
                LostReportId = lr.LostReportId,
                ReferenceCode = lr.ReferenceCode,
                Title = lr.Title,
                Description = lr.Description,
                CategoryName = lr.Category.CategoryName,
                LocationName = lr.Location.LocationName,
                DateLost = lr.DateLost,
                PhotoUrl = lr.PhotoPath,
                Status = lr.Status,
                IsMatched = lr.Match != null,
                MatchNotice = lr.Match == null
                    ? null
                    : lr.Status == "Resolved"
                        ? "This item has been returned. Your lost report is resolved."
                        : lr.Status == "Cancelled"
                            ? null
                            : PotentialMatchNotice,
                MatchId = lr.Match == null ? null : (int?)lr.Match.MatchId,
                MatchedFoundItemId = lr.Match == null ? null : (int?)lr.Match.FoundItemId,
                MatchedFoundItemReferenceCode = lr.Match == null ? null : lr.Match.FoundItem.ReferenceCode,
                CreatedAt = lr.CreatedAt,
                UpdatedAt = lr.UpdatedAt
            })
            .ToListAsync();

        var foundReports = await _db.FoundItems
            .AsNoTracking()
            .Where(fi => fi.FoundByUserId == userId)
            .OrderByDescending(fi => fi.CreatedAt)
            .ThenByDescending(fi => fi.FoundItemId)
            .Select(fi => new MyFoundReportDto
            {
                FoundItemId = fi.FoundItemId,
                ReferenceCode = fi.ReferenceCode,
                Title = fi.Title,
                PublicDescription = fi.PublicDescription,
                CategoryName = fi.Category.CategoryName,
                LocationName = fi.Location.LocationName,
                DateFound = fi.DateFound,
                Status = fi.Status,
                RejectionNote = fi.Status == "Rejected" ? fi.RejectionNote : null,
                CreatedAt = fi.CreatedAt
            })
            .ToListAsync();

        var claims = await _db.Claims
            .AsNoTracking()
            .Where(c => c.ClaimantUserId == userId)
            .OrderByDescending(c => c.SubmittedAt)
            .ThenByDescending(c => c.ClaimId)
            .Select(c => new MyClaimDto
            {
                ClaimId = c.ClaimId,
                FoundItemId = c.FoundItemId,
                FoundItemReferenceCode = c.FoundItem.ReferenceCode,
                FoundItemTitle = c.FoundItem.Title,
                FoundItemCategoryName = c.FoundItem.Category.CategoryName,
                FoundItemLocationName = c.FoundItem.Location.LocationName,
                FoundItemDateFound = c.FoundItem.DateFound,
                Status = c.Status,
                SubmittedAt = c.SubmittedAt,
                StorageBinCode = c.Status == "Approved" && c.Handover == null
                    ? c.FoundItem.StorageBinCode
                    : null,
                PickupInstructions = c.Status == "Approved" && c.Handover == null
                    ? "Visit the Haramaya University Lost & Found Office with your Campus ID to collect this item."
                    : null,
                RejectionReason = c.Status == "Rejected" ? c.RejectionReason : null,
                IsHandedOver = c.Handover != null,
                HandoverId = c.Handover == null ? null : (int?)c.Handover.HandoverId,
                HandedOverAt = c.Handover == null ? null : c.Handover.HandedOverAt
            })
            .ToListAsync();

        return new MyActivityResponseDto
        {
            LostReports = lostReports,
            FoundReports = foundReports,
            Claims = claims
        };
    }
}
