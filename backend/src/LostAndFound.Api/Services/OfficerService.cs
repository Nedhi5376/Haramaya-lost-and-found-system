using System.Linq.Expressions;
using LostAndFound.Api.Data;
using LostAndFound.Api.DTOs.Common;
using LostAndFound.Api.DTOs.Officer;
using LostAndFound.Api.Helpers;
using LostAndFound.Api.Models;
using LostAndFound.Api.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace LostAndFound.Api.Services;

public class OfficerService : IOfficerService
{
    private const string AutoRejectReason = "Approved for another verified claimant.";
    private static readonly string[] AllowedFoundItemStatuses =
        ["Pending Verification", "Available", "Claimed", "Returned", "Rejected"];

    private static readonly Expression<Func<FoundItem, OfficerFoundItemDto>> OfficerFoundItemProjection = fi => new()
    {
        FoundItemId = fi.FoundItemId,
        ReferenceCode = fi.ReferenceCode,
        Title = fi.Title,
        CategoryId = fi.CategoryId,
        CategoryName = fi.Category.CategoryName,
        LocationId = fi.LocationId,
        LocationName = fi.Location.LocationName,
        PublicDescription = fi.PublicDescription,
        PrivateDetails = fi.PrivateDetails,
        DateFound = fi.DateFound,
        Status = fi.Status,
        StorageBinCode = fi.StorageBinCode,
        RejectionNote = fi.RejectionNote,
        FoundByUserId = fi.FoundByUserId,
        FoundByName = fi.FoundByUser.FullName,
        CheckedByUserId = fi.CheckedByUserId,
        CheckedByName = fi.CheckedByUser == null ? null : fi.CheckedByUser.FullName,
        CheckedAt = fi.CheckedAt,
        CreatedAt = fi.CreatedAt,
        MatchId = fi.Match == null ? null : (int?)fi.Match.MatchId,
        MatchedLostReportId = fi.Match == null ? null : (int?)fi.Match.LostReportId,
        MatchedLostReportReferenceCode = fi.Match == null ? null : fi.Match.LostReport.ReferenceCode,
        ClaimCount = fi.Claims.Count,
        ApprovedClaimId = fi.Claims
            .Where(c => c.Status == "Approved")
            .Select(c => (int?)c.ClaimId)
            .FirstOrDefault(),
        HandoverId = fi.Claims
            .Where(c => c.Handover != null)
            .Select(c => (int?)c.Handover!.HandoverId)
            .FirstOrDefault()
    };

    private readonly AppDbContext _db;
    private readonly INotificationService _notifications;

    public OfficerService(AppDbContext db, INotificationService notifications)
    {
        _db = db;
        _notifications = notifications;
    }

    public async Task<List<PendingFoundItemDto>> GetPendingFoundItemsAsync()
    {
        return await _db.FoundItems
            .AsNoTracking()
            .Where(fi => fi.Status == "Pending Verification")
            .OrderBy(fi => fi.CreatedAt)
            .ThenBy(fi => fi.FoundItemId)
            .Select(fi => new PendingFoundItemDto
            {
                FoundItemId = fi.FoundItemId,
                ReferenceCode = fi.ReferenceCode,
                Title = fi.Title,
                CategoryId = fi.CategoryId,
                CategoryName = fi.Category.CategoryName,
                LocationId = fi.LocationId,
                LocationName = fi.Location.LocationName,
                PublicDescription = fi.PublicDescription,
                PrivateDetails = fi.PrivateDetails,
                DateFound = fi.DateFound,
                Status = fi.Status,
                FoundByUserId = fi.FoundByUserId,
                FoundByName = fi.FoundByUser.FullName,
                CreatedAt = fi.CreatedAt
            })
            .ToListAsync();
    }

    public async Task<PagedResult<OfficerFoundItemDto>> GetFoundItemsAsync(
        string? status, string? keyword, int page, int pageSize)
    {
        if (!string.IsNullOrWhiteSpace(status) &&
            !AllowedFoundItemStatuses.Contains(status.Trim(), StringComparer.Ordinal))
            throw new AppException("Invalid status filter.", StatusCodes.Status400BadRequest);

        var (safePage, safePageSize) = PaginationHelper.Normalize(page, pageSize);

        var query = _db.FoundItems.AsNoTracking().AsQueryable();

        if (!string.IsNullOrWhiteSpace(status))
        {
            var statusFilter = status.Trim();
            query = query.Where(fi => fi.Status == statusFilter);
        }

        if (!string.IsNullOrWhiteSpace(keyword))
        {
            var term = keyword.Trim().ToLowerInvariant();
            query = query.Where(fi =>
                fi.Title.ToLower().Contains(term) ||
                fi.PublicDescription.ToLower().Contains(term) ||
                fi.ReferenceCode.ToLower().Contains(term));
        }

        var totalCount = await query.CountAsync();
        var skip = PaginationHelper.GetSkip(safePage, safePageSize, totalCount);

        var items = skip is null
            ? new List<OfficerFoundItemDto>()
            : await query
                .OrderByDescending(fi => fi.CreatedAt)
                .ThenByDescending(fi => fi.FoundItemId)
                .Skip(skip.Value)
                .Take(safePageSize)
                .Select(OfficerFoundItemProjection)
                .ToListAsync();

        return PaginationHelper.Create(items, totalCount, safePage, safePageSize);
    }

    public async Task<OfficerFoundItemDto> GetFoundItemByIdAsync(int foundItemId)
    {
        var item = await _db.FoundItems
            .AsNoTracking()
            .Where(fi => fi.FoundItemId == foundItemId)
            .Select(OfficerFoundItemProjection)
            .FirstOrDefaultAsync();

        if (item is null)
            throw new AppException("Found item not found.", StatusCodes.Status404NotFound);

        return item;
    }

    public async Task<List<SuggestedMatchDto>> GetSuggestedMatchesAsync(int foundItemId)
    {
        var foundItem = await _db.FoundItems
            .AsNoTracking()
            .FirstOrDefaultAsync(fi => fi.FoundItemId == foundItemId);
        if (foundItem is null)
            throw new AppException("Found item not found.", StatusCodes.Status404NotFound);

        if (foundItem.Status != "Available")
            throw new AppException(
                "Suggested matches are only available for an unmatched Available found item.",
                StatusCodes.Status409Conflict);

        var isAlreadyMatched = await _db.Matches.AnyAsync(m => m.FoundItemId == foundItemId);
        if (isAlreadyMatched)
            throw new AppException(
                "Suggested matches are only available for an unmatched Available found item.",
                StatusCodes.Status409Conflict);

        var openReports = await _db.LostReports
            .AsNoTracking()
            .Include(lr => lr.Category)
            .Include(lr => lr.Location)
            .Where(lr => lr.Status == "Open" && lr.Match == null && lr.CategoryId == foundItem.CategoryId)
            .ToListAsync();

        List<SuggestedMatchDto> suggestions = openReports
            .Select(lr =>
            {
                var categoryMatches = lr.CategoryId == foundItem.CategoryId;
                var locationMatches = lr.LocationId == foundItem.LocationId;
                var dateDiff = Math.Abs(foundItem.DateFound.DayNumber - lr.DateLost.DayNumber);
                var score = (categoryMatches ? 50 : 0)
                          + (locationMatches ? 30 : 0)
                          + Math.Max(0, 20 - dateDiff);

                return new SuggestedMatchDto
                {
                    LostReportId = lr.LostReportId,
                    ReferenceCode = lr.ReferenceCode,
                    Title = lr.Title,
                    Description = lr.Description,
                    CategoryId = lr.CategoryId,
                    CategoryName = lr.Category.CategoryName,
                    LocationId = lr.LocationId,
                    LocationName = lr.Location.LocationName,
                    DateLost = lr.DateLost,
                    Status = lr.Status,
                    CategoryMatches = categoryMatches,
                    LocationMatches = locationMatches,
                    DateDifferenceDays = dateDiff,
                    MatchScore = score
                };
            })
            .OrderByDescending(s => s.MatchScore)
            .ThenBy(s => s.DateDifferenceDays)
            .ThenBy(s => s.LostReportId)
            .ToList();

        return suggestions;
    }

    public async Task<MatchResponseDto> ConfirmMatchAsync(int officerUserId, ConfirmMatchRequest request)
    {
        await using var transaction = await _db.Database.BeginTransactionAsync();
        try
        {
            var lostReport = await _db.LostReports
                .Include(lr => lr.Match)
                .FirstOrDefaultAsync(lr => lr.LostReportId == request.LostReportId);
            if (lostReport is null)
                throw new AppException("Lost report not found.", StatusCodes.Status404NotFound);

            var foundItem = await _db.FoundItems
                .Include(fi => fi.Match)
                .FirstOrDefaultAsync(fi => fi.FoundItemId == request.FoundItemId);
            if (foundItem is null)
                throw new AppException("Found item not found.", StatusCodes.Status404NotFound);

            if (lostReport.Status is "Resolved" or "Cancelled")
                throw new AppException("Resolved or cancelled lost reports cannot be matched.", StatusCodes.Status409Conflict);

            if (lostReport.Status == "Matched" || lostReport.Match is not null)
                throw new AppException("Lost report is already matched.", StatusCodes.Status409Conflict);

            if (foundItem.Status != "Available")
                throw new AppException("Only available found items can be matched.", StatusCodes.Status409Conflict);

            if (foundItem.Match is not null)
                throw new AppException("Found item is already matched.", StatusCodes.Status409Conflict);

            var now = DateTime.UtcNow;
            var match = new Match
            {
                LostReportId = lostReport.LostReportId,
                FoundItemId = foundItem.FoundItemId,
                MatchedByUserId = officerUserId,
                MatchedAt = now
            };

            _db.Matches.Add(match);
            lostReport.Status = "Matched";
            lostReport.UpdatedAt = now;

            await _db.SaveChangesAsync();
            await transaction.CommitAsync();

            return new MatchResponseDto
            {
                MatchId = match.MatchId,
                LostReportId = match.LostReportId,
                FoundItemId = match.FoundItemId,
                LostReportStatus = lostReport.Status,
                MatchedAt = now
            };
        }
        catch (AppException)
        {
            await transaction.RollbackAsync();
            throw;
        }
        catch (DbUpdateException ex)
        {
            await transaction.RollbackAsync();
            if (ex.IsUniqueConstraintViolation())
                throw new AppException("Match could not be created because the report or item is already matched.",
                    StatusCodes.Status409Conflict);
            throw;
        }
    }

    public async Task<PagedResult<MatchDetailDto>> GetMatchesAsync(int page, int pageSize)
    {
        var (safePage, safePageSize) = PaginationHelper.Normalize(page, pageSize);
        var query = _db.Matches.AsNoTracking();

        var totalCount = await query.CountAsync();
        var skip = PaginationHelper.GetSkip(safePage, safePageSize, totalCount);

        var items = skip is null
            ? new List<MatchDetailDto>()
            : await query
                .OrderByDescending(m => m.MatchedAt)
                .ThenByDescending(m => m.MatchId)
                .Skip(skip.Value)
                .Take(safePageSize)
                .Select(m => new MatchDetailDto
                {
                    MatchId = m.MatchId,
                    LostReportId = m.LostReportId,
                    LostReportReferenceCode = m.LostReport.ReferenceCode,
                    LostReportTitle = m.LostReport.Title,
                    LostReportStatus = m.LostReport.Status,
                    FoundItemId = m.FoundItemId,
                    FoundItemReferenceCode = m.FoundItem.ReferenceCode,
                    FoundItemTitle = m.FoundItem.Title,
                    FoundItemStatus = m.FoundItem.Status,
                    CategoryName = m.FoundItem.Category.CategoryName,
                    LocationName = m.FoundItem.Location.LocationName,
                    MatchedByUserId = m.MatchedByUserId,
                    MatchedByName = m.MatchedByUser.FullName,
                    MatchedAt = m.MatchedAt
                })
                .ToListAsync();

        return PaginationHelper.Create(items, totalCount, safePage, safePageSize);
    }

    public async Task<MatchDetailDto> GetMatchByIdAsync(int matchId)
    {
        var match = await _db.Matches
            .AsNoTracking()
            .Where(m => m.MatchId == matchId)
            .Select(m => new MatchDetailDto
            {
                MatchId = m.MatchId,
                LostReportId = m.LostReportId,
                LostReportReferenceCode = m.LostReport.ReferenceCode,
                LostReportTitle = m.LostReport.Title,
                LostReportStatus = m.LostReport.Status,
                FoundItemId = m.FoundItemId,
                FoundItemReferenceCode = m.FoundItem.ReferenceCode,
                FoundItemTitle = m.FoundItem.Title,
                FoundItemStatus = m.FoundItem.Status,
                CategoryName = m.FoundItem.Category.CategoryName,
                LocationName = m.FoundItem.Location.LocationName,
                MatchedByUserId = m.MatchedByUserId,
                MatchedByName = m.MatchedByUser.FullName,
                MatchedAt = m.MatchedAt
            })
            .FirstOrDefaultAsync();

        if (match is null)
            throw new AppException("Match not found.", StatusCodes.Status404NotFound);

        return match;
    }

    public async Task<List<PendingClaimReviewDto>> GetPendingClaimsAsync()
    {
        return await _db.Claims
            .AsNoTracking()
            .Where(c => c.Status == "Pending")
            .OrderBy(c => c.SubmittedAt)
            .ThenBy(c => c.ClaimId)
            .Select(c => new PendingClaimReviewDto
            {
                ClaimId = c.ClaimId,
                FoundItemId = c.FoundItemId,
                FoundItemReferenceCode = c.FoundItem.ReferenceCode,
                FoundItemTitle = c.FoundItem.Title,
                PublicDescription = c.FoundItem.PublicDescription,
                PrivateDetails = c.FoundItem.PrivateDetails,
                StorageBinCode = c.FoundItem.StorageBinCode,
                ClaimantUserId = c.ClaimantUserId,
                ClaimantName = c.ClaimantUser.FullName,
                ClaimantEmail = c.ClaimantUser.Email,
                ContactPhone = c.ContactPhone,
                ProofDescription = c.ProofDescription,
                Status = c.Status,
                SubmittedAt = c.SubmittedAt
            })
            .ToListAsync();
    }

    public async Task<List<ApprovedClaimDto>> GetApprovedClaimsAsync(bool readyOnly)
    {
        var query = _db.Claims
            .AsNoTracking()
            .Where(c => c.Status == "Approved");

        if (readyOnly)
            query = query.Where(c => c.Handover == null);

        return await query
            .OrderBy(c => c.ReviewedAt ?? c.SubmittedAt)
            .ThenBy(c => c.ClaimId)
            .Select(c => new ApprovedClaimDto
            {
                ClaimId = c.ClaimId,
                FoundItemId = c.FoundItemId,
                FoundItemReferenceCode = c.FoundItem.ReferenceCode,
                FoundItemTitle = c.FoundItem.Title,
                CategoryName = c.FoundItem.Category.CategoryName,
                LocationName = c.FoundItem.Location.LocationName,
                StorageBinCode = c.FoundItem.StorageBinCode,
                ClaimantUserId = c.ClaimantUserId,
                ClaimantName = c.ClaimantUser.FullName,
                ClaimantEmail = c.ClaimantUser.Email,
                ContactPhone = c.ContactPhone,
                ProofDescription = c.ProofDescription,
                Status = c.Status,
                ReviewedByUserId = c.ReviewedByUserId,
                ReviewedAt = c.ReviewedAt,
                IsHandedOver = c.Handover != null,
                HandoverId = c.Handover == null ? null : (int?)c.Handover.HandoverId,
                HandedOverAt = c.Handover == null ? null : c.Handover.HandedOverAt
            })
            .ToListAsync();
    }

    public async Task<VerifyFoundItemResponseDto> VerifyFoundItemAsync(
        int foundItemId, int officerUserId, VerifyFoundItemRequest request)
    {
        var storageBinCode = request.StorageBinCode?.Trim();
        if (string.IsNullOrWhiteSpace(storageBinCode))
            throw new AppException("Storage location code is required.", StatusCodes.Status400BadRequest);

        if (storageBinCode.Length > 40)
            throw new AppException("Storage location code cannot exceed 40 characters.", StatusCodes.Status400BadRequest);

        var item = await _db.FoundItems.FirstOrDefaultAsync(fi => fi.FoundItemId == foundItemId);
        if (item is null)
            throw new AppException("Found item not found.", StatusCodes.Status404NotFound);

        if (item.Status != "Pending Verification")
            throw new AppException("Only items pending verification can be verified.", StatusCodes.Status409Conflict);

        var now = DateTime.UtcNow;
        item.Status = "Available";
        item.StorageBinCode = storageBinCode;
        item.CheckedByUserId = officerUserId;
        item.CheckedAt = now;
        item.RejectionNote = null;

        await _db.SaveChangesAsync();

        return new VerifyFoundItemResponseDto
        {
            FoundItemId = item.FoundItemId,
            Status = item.Status,
            StorageBinCode = item.StorageBinCode,
            CheckedByUserId = officerUserId,
            CheckedAt = now
        };
    }

    public async Task<RejectFoundItemResponseDto> RejectFoundItemAsync(
        int foundItemId, int officerUserId, RejectFoundItemRequest request)
    {
        var rejectionNote = request.RejectionNote?.Trim();
        if (string.IsNullOrWhiteSpace(rejectionNote))
            throw new AppException("Rejection note is required.", StatusCodes.Status400BadRequest);

        if (rejectionNote.Length > 500)
            throw new AppException("Rejection note cannot exceed 500 characters.", StatusCodes.Status400BadRequest);

        var item = await _db.FoundItems.FirstOrDefaultAsync(fi => fi.FoundItemId == foundItemId);
        if (item is null)
            throw new AppException("Found item not found.", StatusCodes.Status404NotFound);

        if (item.Status != "Pending Verification")
            throw new AppException("Only items pending verification can be rejected.", StatusCodes.Status409Conflict);

        var now = DateTime.UtcNow;
        item.Status = "Rejected";
        item.RejectionNote = rejectionNote;
        item.StorageBinCode = null;
        item.CheckedByUserId = officerUserId;
        item.CheckedAt = now;

        await _db.SaveChangesAsync();

        return new RejectFoundItemResponseDto
        {
            FoundItemId = item.FoundItemId,
            Status = item.Status,
            RejectionNote = item.RejectionNote,
            CheckedByUserId = officerUserId,
            CheckedAt = now
        };
    }

    public async Task<ApproveClaimResponseDto> ApproveClaimAsync(int claimId, int officerUserId)
    {
        await using var transaction = await _db.Database.BeginTransactionAsync();
        try
        {
            var claim = await _db.Claims
                .Include(c => c.FoundItem)
                    .ThenInclude(fi => fi.Match)
                        .ThenInclude(m => m!.LostReport)
                .FirstOrDefaultAsync(c => c.ClaimId == claimId);
            if (claim is null)
                throw new AppException("Claim not found.", StatusCodes.Status404NotFound);

            if (claim.Status != "Pending")
                throw new AppException("Only pending claims can be approved.", StatusCodes.Status409Conflict);

            if (claim.FoundItem.Status != "Available")
                throw new AppException("Found item is no longer available for approval.", StatusCodes.Status409Conflict);

            if (claim.ClaimantUserId == claim.FoundItem.FoundByUserId)
                throw new AppException(
                    "A claim submitted by the user who reported the item as found cannot be approved.",
                    StatusCodes.Status409Conflict);

            var linkedReport = claim.FoundItem.Match?.LostReport;
            if (linkedReport is not null && linkedReport.ReporterUserId != claim.ClaimantUserId)
                throw new AppException(
                    "This found item is reserved for the reporter of its matched lost report.",
                    StatusCodes.Status409Conflict);

            var now = DateTime.UtcNow;

            claim.Status = "Approved";
            claim.ReviewedByUserId = officerUserId;
            claim.ReviewedAt = now;
            claim.RejectionReason = null;

            claim.FoundItem.Status = "Claimed";

            var otherPendingClaims = await _db.Claims
                .Where(c => c.FoundItemId == claim.FoundItemId && c.ClaimId != claim.ClaimId && c.Status == "Pending")
                .ToListAsync();

            foreach (var other in otherPendingClaims)
            {
                other.Status = "Rejected";
                other.ReviewedByUserId = officerUserId;
                other.ReviewedAt = now;
                other.RejectionReason = AutoRejectReason;
            }

            await _db.SaveChangesAsync();
            await transaction.CommitAsync();

            await _notifications.CreateAsync(
                claim.ClaimantUserId,
                "Claim approved",
                $"Your claim for found item {claim.FoundItemId} has been approved. Contact the Lost & Found office to arrange pickup.",
                "ClaimApproved",
                "Claim",
                claim.ClaimId);

            foreach (var other in otherPendingClaims)
            {
                await _notifications.CreateAsync(
                    other.ClaimantUserId,
                    "Claim rejected",
                    $"Your claim for found item {other.FoundItemId} was rejected because another claimant was approved.",
                    "ClaimRejected",
                    "Claim",
                    other.ClaimId);
            }

            return new ApproveClaimResponseDto
            {
                ClaimId = claim.ClaimId,
                Status = claim.Status,
                ItemStatus = claim.FoundItem.Status,
                AutoRejectedCount = otherPendingClaims.Count,
                ReviewedAt = now
            };
        }
        catch (AppException)
        {
            await transaction.RollbackAsync();
            throw;
        }
        catch (DbUpdateException ex)
        {
            await transaction.RollbackAsync();
            if (ex.IsUniqueConstraintViolation())
                throw new AppException("Another claim has already been approved for this item.",
                    StatusCodes.Status409Conflict);
            throw;
        }
    }

    public async Task<RejectClaimResponseDto> RejectClaimAsync(
        int claimId, int officerUserId, RejectClaimRequest request)
    {
        var reason = request.RejectionReason?.Trim();
        if (string.IsNullOrWhiteSpace(reason))
            throw new AppException("Rejection reason is required.", StatusCodes.Status400BadRequest);
        if (reason.Length > 500)
            throw new AppException("Rejection reason cannot exceed 500 characters.", StatusCodes.Status400BadRequest);

        var claim = await _db.Claims.FirstOrDefaultAsync(c => c.ClaimId == claimId);
        if (claim is null)
            throw new AppException("Claim not found.", StatusCodes.Status404NotFound);

        if (claim.Status != "Pending")
            throw new AppException("Only pending claims can be rejected.", StatusCodes.Status409Conflict);

        var now = DateTime.UtcNow;
        claim.Status = "Rejected";
        claim.RejectionReason = reason;
        claim.ReviewedByUserId = officerUserId;
        claim.ReviewedAt = now;

        await _db.SaveChangesAsync();

        await _notifications.CreateAsync(
            claim.ClaimantUserId,
            "Claim rejected",
            $"Your claim for found item {claim.FoundItemId} has been rejected: {reason}.",
            "ClaimRejected",
            "Claim",
            claim.ClaimId);

        return new RejectClaimResponseDto
        {
            ClaimId = claim.ClaimId,
            Status = claim.Status,
            RejectionReason = claim.RejectionReason,
            ReviewedAt = now
        };
    }

    public async Task<HandoverResponseDto> RecordHandoverAsync(int officerUserId, RecordHandoverRequest request)
    {
        var idDocType = request.IdDocumentType?.Trim();
        var idDocNumber = request.IdDocumentNumber?.Trim();
        var notes = string.IsNullOrWhiteSpace(request.Notes) ? null : request.Notes.Trim();

        if (string.IsNullOrWhiteSpace(idDocType))
            throw new AppException("ID document type is required.", StatusCodes.Status400BadRequest);
        if (idDocType.Length > 50)
            throw new AppException("ID document type cannot exceed 50 characters.", StatusCodes.Status400BadRequest);

        if (string.IsNullOrWhiteSpace(idDocNumber))
            throw new AppException("ID document number is required.", StatusCodes.Status400BadRequest);
        if (idDocNumber.Length > 60)
            throw new AppException("ID document number cannot exceed 60 characters.", StatusCodes.Status400BadRequest);

        if (notes is { Length: > 500 })
            throw new AppException("Notes cannot exceed 500 characters.", StatusCodes.Status400BadRequest);

        await using var transaction = await _db.Database.BeginTransactionAsync();
        try
        {
            var claim = await _db.Claims
                .Include(c => c.Handover)
                .Include(c => c.FoundItem)
                    .ThenInclude(fi => fi.Match)
                        .ThenInclude(m => m!.LostReport)
                .FirstOrDefaultAsync(c => c.ClaimId == request.ClaimId);

            if (claim is null)
                throw new AppException("Claim not found.", StatusCodes.Status404NotFound);

            if (claim.Handover is not null || claim.FoundItem.Status == "Returned")
                throw new AppException("Handover has already been recorded for this item.", StatusCodes.Status409Conflict);

            if (claim.Status != "Approved" || claim.FoundItem.Status != "Claimed")
                throw new AppException("An approved claim is required before handover.", StatusCodes.Status409Conflict);

            var now = DateTime.UtcNow;
            var handover = new Handover
            {
                ClaimId = claim.ClaimId,
                HandedByUserId = officerUserId,
                IdDocumentType = idDocType,
                IdDocumentNumber = idDocNumber,
                Notes = notes,
                HandedOverAt = now
            };

            _db.Handovers.Add(handover);
            claim.FoundItem.Status = "Returned";

            if (claim.FoundItem.Match?.LostReport is not null)
            {
                var linkedReport = claim.FoundItem.Match.LostReport;
                if (linkedReport.Status != "Cancelled")
                {
                    linkedReport.Status = "Resolved";
                    linkedReport.UpdatedAt = now;
                }
            }

            await _db.SaveChangesAsync();
            await transaction.CommitAsync();

            await _notifications.CreateAsync(
                claim.ClaimantUserId,
                "Item ready for collection",
                $"Your approved item {claim.FoundItem.ReferenceCode} ({claim.FoundItem.Title}) is ready for collection. Please bring your ID to the Lost & Found office.",
                "HandoverReady",
                "Handover",
                handover.HandoverId);

            return await GetHandoverByIdAsync(handover.HandoverId);
        }
        catch (AppException)
        {
            await transaction.RollbackAsync();
            throw;
        }
        catch (DbUpdateException ex)
        {
            await transaction.RollbackAsync();
            if (ex.IsUniqueConstraintViolation())
                throw new AppException("Handover has already been recorded for this item.",
                    StatusCodes.Status409Conflict);
            throw;
        }
    }

    public async Task<PagedResult<HandoverResponseDto>> GetHandoversAsync(int page, int pageSize)
    {
        var (safePage, safePageSize) = PaginationHelper.Normalize(page, pageSize);
        var query = _db.Handovers.AsNoTracking();

        var totalCount = await query.CountAsync();
        var skip = PaginationHelper.GetSkip(safePage, safePageSize, totalCount);

        var items = skip is null
            ? new List<HandoverResponseDto>()
            : (await HandoverQuery()
                .OrderByDescending(h => h.HandedOverAt)
                .ThenByDescending(h => h.HandoverId)
                .Skip(skip.Value)
                .Take(safePageSize)
                .ToListAsync())
                .Select(MapHandover)
                .ToList();

        return PaginationHelper.Create(items, totalCount, safePage, safePageSize);
    }

    public async Task<HandoverResponseDto> GetHandoverByIdAsync(int handoverId)
    {
        var handover = await HandoverQuery().FirstOrDefaultAsync(h => h.HandoverId == handoverId);
        if (handover is null)
            throw new AppException("Handover not found.", StatusCodes.Status404NotFound);
        return MapHandover(handover);
    }

    private IQueryable<Handover> HandoverQuery() => _db.Handovers
        .AsNoTracking()
        .Include(h => h.HandedByUser)
        .Include(h => h.Claim)
            .ThenInclude(c => c.ClaimantUser)
        .Include(h => h.Claim)
            .ThenInclude(c => c.FoundItem)
                .ThenInclude(fi => fi.Match)
                    .ThenInclude(m => m!.LostReport);

    private static HandoverResponseDto MapHandover(Handover h)
    {
        var linkedReport = h.Claim.FoundItem.Match?.LostReport;
        return new HandoverResponseDto
        {
            HandoverId = h.HandoverId,
            ClaimId = h.ClaimId,
            ClaimStatus = h.Claim.Status,
            FoundItemId = h.Claim.FoundItemId,
            FoundItemReferenceCode = h.Claim.FoundItem.ReferenceCode,
            FoundItemTitle = h.Claim.FoundItem.Title,
            ItemStatus = h.Claim.FoundItem.Status,
            ClaimantUserId = h.Claim.ClaimantUserId,
            ClaimantName = h.Claim.ClaimantUser.FullName,
            ClaimantEmail = h.Claim.ClaimantUser.Email,
            IdDocumentType = h.IdDocumentType,
            IdDocumentNumberMasked = MaskDocumentNumber(h.IdDocumentNumber),
            Notes = h.Notes,
            HandedByUserId = h.HandedByUserId,
            HandedByName = h.HandedByUser.FullName,
            LostReportId = linkedReport?.LostReportId,
            LostReportReferenceCode = linkedReport?.ReferenceCode,
            LostReportStatus = linkedReport?.Status,
            HandedOverAt = h.HandedOverAt
        };
    }

    private static string MaskDocumentNumber(string value)
    {
        var trimmed = value.Trim();
        if (trimmed.Length <= 4)
            return "****";
        return "****" + trimmed[^4..];
    }
}
