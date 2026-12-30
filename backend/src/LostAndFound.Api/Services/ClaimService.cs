using System.Text.RegularExpressions;
using LostAndFound.Api.Data;
using LostAndFound.Api.DTOs.Claims;
using LostAndFound.Api.Helpers;
using LostAndFound.Api.Models;
using LostAndFound.Api.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace LostAndFound.Api.Services;

public class ClaimService : IClaimService
{
    private static readonly Regex PhoneRegex = new(@"^\+?[0-9][0-9\s\-()]{5,23}$", RegexOptions.Compiled);

    private readonly AppDbContext _db;
    private readonly INotificationService _notifications;

    public ClaimService(AppDbContext db, INotificationService notifications)
    {
        _db = db;
        _notifications = notifications;
    }

    public async Task<ClaimSubmittedResponseDto> SubmitClaimAsync(int userId, CreateClaimRequest request)
    {
        var proof = request.ProofDescription?.Trim();
        if (string.IsNullOrWhiteSpace(proof) || proof.Length < 15)
            throw new AppException("Proof description must be at least 15 characters.", StatusCodes.Status400BadRequest);
        if (proof.Length > 1000)
            throw new AppException("Proof description cannot exceed 1000 characters.", StatusCodes.Status400BadRequest);

        var phone = request.ContactPhone?.Trim();
        if (string.IsNullOrWhiteSpace(phone))
            throw new AppException("Contact phone is required.", StatusCodes.Status400BadRequest);
        if (phone.Length > 25)
            throw new AppException("Contact phone cannot exceed 25 characters.", StatusCodes.Status400BadRequest);
        if (!PhoneRegex.IsMatch(phone))
            throw new AppException("Contact phone must be 7 to 25 valid characters.", StatusCodes.Status400BadRequest);

        var foundItem = await _db.FoundItems
            .AsNoTracking()
            .Where(fi => fi.FoundItemId == request.FoundItemId)
            .Select(fi => new
            {
                fi.FoundItemId,
                fi.Status,
                fi.FoundByUserId,
                MatchedLostReportReporterId = fi.Match == null
                    ? (int?)null
                    : fi.Match.LostReport.ReporterUserId
            })
            .FirstOrDefaultAsync();

        if (foundItem is null)
            throw new AppException("Found item not found.", StatusCodes.Status404NotFound);

        if (foundItem.Status != "Available")
            throw new AppException("Claims can only be submitted for available items.", StatusCodes.Status409Conflict);

        if (foundItem.FoundByUserId == userId)
            throw new AppException("You cannot claim a found item that you reported.", StatusCodes.Status409Conflict);

        if (foundItem.MatchedLostReportReporterId.HasValue &&
            foundItem.MatchedLostReportReporterId.Value != userId)
            throw new AppException(
                "This found item is reserved for the reporter of its matched lost report.",
                StatusCodes.Status409Conflict);

        var hasActiveClaim = await _db.Claims.AnyAsync(c =>
            c.FoundItemId == request.FoundItemId &&
            c.ClaimantUserId == userId &&
            (c.Status == "Pending" || c.Status == "Approved"));

        if (hasActiveClaim)
            throw new AppException("You already have an active claim for this item.", StatusCodes.Status409Conflict);

        var claim = new Claim
        {
            FoundItemId = request.FoundItemId,
            ClaimantUserId = userId,
            ProofDescription = proof,
            ContactPhone = phone,
            Status = "Pending",
            SubmittedAt = DateTime.UtcNow
        };

        _db.Claims.Add(claim);
        try
        {
            await _db.SaveChangesAsync();
        }
        catch (DbUpdateException ex) when (ex.IsUniqueConstraintViolation())
        {
            throw new AppException("You already have an active claim for this item.", StatusCodes.Status409Conflict);
        }

        await _notifications.CreateAsync(
            userId,
            "Claim submitted",
            $"Your claim for found item {request.FoundItemId} has been submitted and is pending review.",
            "ClaimSubmitted",
            "Claim",
            claim.ClaimId);

        return new ClaimSubmittedResponseDto
        {
            ClaimId = claim.ClaimId,
            FoundItemId = claim.FoundItemId,
            Status = claim.Status,
            SubmittedAt = claim.SubmittedAt
        };
    }

    public async Task<WithdrawnClaimResponseDto> WithdrawClaimAsync(int claimId, int userId)
    {
        var claim = await _db.Claims.FirstOrDefaultAsync(c => c.ClaimId == claimId);
        if (claim is null)
            throw new AppException("Claim not found.", StatusCodes.Status404NotFound);

        if (claim.ClaimantUserId != userId)
            throw new AppException("You can only withdraw your own claims.", StatusCodes.Status403Forbidden);

        if (claim.Status != "Pending")
            throw new AppException("Only pending claims can be withdrawn.", StatusCodes.Status409Conflict);

        _db.Claims.Remove(claim);
        await _db.SaveChangesAsync();

        return new WithdrawnClaimResponseDto
        {
            ClaimId = claim.ClaimId,
            FoundItemId = claim.FoundItemId
        };
    }
}
