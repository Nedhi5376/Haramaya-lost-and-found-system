using System.Net;
using Xunit;

namespace LostAndFound.Tests;

public class OfficerWorkflowTests : IClassFixture<ApiFactory>
{
    private readonly HttpClient _client;

    public OfficerWorkflowTests(ApiFactory factory) => _client = factory.CreateClient();

    [Fact]
    public async Task US07_AC1_VerificationRecordsOfficerAndTimeThenPublishesItem()
    {
        var admin = await _client.LoginAdminAsync();
        var officer = await _client.LoginOfficerAsync();
        var reporter = await _client.LoginChaltuAsync();
        var campusUser = await _client.LoginAbebeAsync();
        var categoryId = await _client.GetCategoryIdAsync(admin);
        var locationId = await _client.GetLocationIdAsync(admin);
        var (foundId, _) = await _client.CreateFoundItemAsync(reporter, categoryId, locationId, "US07 publish check");
        var (profileStatus, profileJson) = await _client.GetJsonAsync("/api/auth/me", officer);
        Assert.Equal(HttpStatusCode.OK, profileStatus);
        var officerId = profileJson.GetProperty("data").GetProperty("userId").GetInt32();

        var (verifyStatus, verifyJson) = await _client.PatchJsonAsync(
            $"/api/officer/found-items/{foundId}/verify", new { storageBinCode = "BIN-A3" }, officer);
        Assert.Equal(HttpStatusCode.OK, verifyStatus);
        var verified = verifyJson.GetProperty("data");
        Assert.Equal("Available", verified.GetProperty("status").GetString());
        Assert.Equal("BIN-A3", verified.GetProperty("storageBinCode").GetString());
        Assert.Equal(officerId, verified.GetProperty("checkedByUserId").GetInt32());
        Assert.NotEqual(System.Text.Json.JsonValueKind.Null, verified.GetProperty("checkedAt").ValueKind);

        var (searchStatus, searchJson) = await _client.GetJsonAsync("/api/found-items?keyword=US07%20publish%20check", campusUser);
        Assert.Equal(HttpStatusCode.OK, searchStatus);
        Assert.Contains(searchJson.GetProperty("data").GetProperty("items").EnumerateArray(), item =>
            item.GetProperty("foundItemId").GetInt32() == foundId && item.GetProperty("status").GetString() == "Available");
    }

    [Fact]
    public async Task US07_AC2_RejectedFoundItemIsNotInPublicSearchOrDetail()
    {
        var admin = await _client.LoginAdminAsync();
        var officer = await _client.LoginOfficerAsync();
        var reporter = await _client.LoginChaltuAsync();
        var campusUser = await _client.LoginAbebeAsync();
        var categoryId = await _client.GetCategoryIdAsync(admin);
        var locationId = await _client.GetLocationIdAsync(admin);
        var (foundId, _) = await _client.CreateFoundItemAsync(reporter, categoryId, locationId, "US07 reject check");
        var (profileStatus, profileJson) = await _client.GetJsonAsync("/api/auth/me", officer);
        Assert.Equal(HttpStatusCode.OK, profileStatus);
        var officerId = profileJson.GetProperty("data").GetProperty("userId").GetInt32();

        var (rejectStatus, rejectJson) = await _client.PatchJsonAsync(
            $"/api/officer/found-items/{foundId}/reject", new { rejectionNote = "Duplicate or invalid report." }, officer);
        Assert.Equal(HttpStatusCode.OK, rejectStatus);
        Assert.Equal("Rejected", rejectJson.GetProperty("data").GetProperty("status").GetString());
        Assert.Equal("Duplicate or invalid report.", rejectJson.GetProperty("data").GetProperty("rejectionNote").GetString());
        Assert.Equal(officerId, rejectJson.GetProperty("data").GetProperty("checkedByUserId").GetInt32());
        Assert.NotEqual(System.Text.Json.JsonValueKind.Null, rejectJson.GetProperty("data").GetProperty("checkedAt").ValueKind);

        var (searchStatus, searchJson) = await _client.GetJsonAsync("/api/found-items?keyword=US07%20reject%20check", campusUser);
        Assert.Equal(HttpStatusCode.OK, searchStatus);
        Assert.DoesNotContain(searchJson.GetProperty("data").GetProperty("items").EnumerateArray(), item =>
            item.GetProperty("foundItemId").GetInt32() == foundId);
        var (detailStatus, _) = await _client.GetJsonAsync($"/api/found-items/{foundId}", campusUser);
        Assert.Equal(HttpStatusCode.NotFound, detailStatus);
    }

    [Fact]
    public async Task US07_AC3_VerifyingWithoutStorageLocationCodeIsRejected()
    {
        var admin = await _client.LoginAdminAsync();
        var officer = await _client.LoginOfficerAsync();
        var reporter = await _client.LoginChaltuAsync();
        var categoryId = await _client.GetCategoryIdAsync(admin);
        var locationId = await _client.GetLocationIdAsync(admin);
        var (foundId, _) = await _client.CreateFoundItemAsync(reporter, categoryId, locationId, "US07 missing bin code");

        var (status, json) = await _client.PatchJsonAsync(
            $"/api/officer/found-items/{foundId}/verify", new { storageBinCode = "   " }, officer);
        Assert.Equal(HttpStatusCode.BadRequest, status);
        Assert.Equal("Storage location code is required.", json.GetProperty("message").GetString());
        var (pendingStatus, pendingJson) = await _client.GetJsonAsync("/api/officer/found-items/pending", officer);
        Assert.Equal(HttpStatusCode.OK, pendingStatus);
        Assert.Contains(pendingJson.GetProperty("data").EnumerateArray(),
            item => item.GetProperty("foundItemId").GetInt32() == foundId);
    }

    [Fact]
    public async Task FullFlow_VerifyMatchClaimApproveHandover_ResolvesLostReport()
    {
        var admin = await _client.LoginAdminAsync();
        var officer = await _client.LoginOfficerAsync();
        var abebe = await _client.LoginAbebeAsync();
        var chaltu = await _client.LoginChaltuAsync();
        var categoryId = await _client.GetCategoryIdAsync(admin);
        var locationId = await _client.GetLocationIdAsync(admin);

        var (lostId, _) = await _client.CreateLostReportAsync(abebe, categoryId, locationId, "Lost Laptop");
        var (foundId, _) = await _client.CreateFoundItemAsync(chaltu, categoryId, locationId, "Found Laptop",
            "Serial number ends with 42.");

        // US-07: pending queue exposes privateDetails to officer only
        var (pendingStatus, pendingJson) = await _client.GetJsonAsync("/api/officer/found-items/pending", officer);
        Assert.Equal(HttpStatusCode.OK, pendingStatus);
        Assert.Contains(pendingJson.GetProperty("data").EnumerateArray(), item =>
            item.GetProperty("foundItemId").GetInt32() == foundId &&
            item.GetProperty("privateDetails").GetString() == "Serial number ends with 42.");

        await _client.VerifyFoundItemAsync(officer, foundId, "BIN-FLOW");

        // US-08: suggested matches rank the lost report, confirm once
        var (sugStatus, sugJson) = await _client.GetJsonAsync(
            $"/api/officer/found-items/{foundId}/suggested-matches", officer);
        Assert.Equal(HttpStatusCode.OK, sugStatus);
        Assert.Contains(sugJson.GetProperty("data").EnumerateArray(), s =>
            s.GetProperty("lostReportId").GetInt32() == lostId);

        var matchBody = new { lostReportId = lostId, foundItemId = foundId };
        var (matchStatus, matchJson) = await _client.PostJsonAsync("/api/officer/matches", matchBody, officer);
        Assert.Equal(HttpStatusCode.Created, matchStatus);
        Assert.Equal("Matched", matchJson.GetProperty("data").GetProperty("lostReportStatus").GetString());

        var blockedEdit = new
        {
            title = "Cannot edit matched report", categoryId, locationId,
            dateLost = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-1)).ToString("yyyy-MM-dd"),
            description = "This matched report must remain unchanged."
        };
        var (matchedEditStatus, matchedEditJson) = await _client.PutJsonAsync($"/api/lost-reports/{lostId}", blockedEdit, abebe);
        Assert.Equal(HttpStatusCode.Conflict, matchedEditStatus);
        Assert.Equal("Matched or resolved reports cannot be modified.", matchedEditJson.GetProperty("message").GetString());
        var (matchedCancelStatus, matchedCancelJson) = await _client.PatchJsonAsync($"/api/lost-reports/{lostId}/cancel", null, abebe);
        Assert.Equal(HttpStatusCode.Conflict, matchedCancelStatus);
        Assert.Equal("Matched or resolved reports cannot be modified.", matchedCancelJson.GetProperty("message").GetString());

        var (dupMatchStatus, _) = await _client.PostJsonAsync("/api/officer/matches", matchBody, officer);
        Assert.Equal(HttpStatusCode.Conflict, dupMatchStatus);

        // US-09: claims (Campus User only, one active claim per user/item)
        var claimBody = new
        {
            foundItemId = foundId,
            proofDescription = "The serial number ends with 42 and I have the receipt.",
            contactPhone = "+251911223344"
        };
        var (claimStatus, claimJson) = await _client.PostJsonAsync("/api/claims", claimBody, abebe);
        Assert.Equal(HttpStatusCode.Created, claimStatus);
        var claimId = claimJson.GetProperty("data").GetProperty("claimId").GetInt32();

        var (dupClaimStatus, _) = await _client.PostJsonAsync("/api/claims", claimBody, abebe);
        Assert.Equal(HttpStatusCode.Conflict, dupClaimStatus);

        var (officerClaimStatus, _) = await _client.PostJsonAsync("/api/claims", claimBody, officer);
        Assert.Equal(HttpStatusCode.Forbidden, officerClaimStatus);

        // Reporter of the found item cannot claim it; use a separate campus user as the competing claimant.
        var selfClaimStatus = await _client.PostJsonAsync("/api/claims", new
        {
            foundItemId = foundId,
            proofDescription = "I reported this item as found and now try to claim it.",
            contactPhone = "+251911223344"
        }, chaltu);
        Assert.Equal(HttpStatusCode.Conflict, selfClaimStatus.Status);

        // Matched item is reserved for the matched lost-report owner (abebe), so a different user is rejected.
        var (_, _, otherUser) = await _client.RegisterAndLoginCampusAsync("Unrelated Claimant");
        var (reservedClaimStatus, _) = await _client.PostJsonAsync("/api/claims", new
        {
            foundItemId = foundId,
            proofDescription = "I also own this laptop, please check my documents.",
            contactPhone = "+251900111222"
        }, otherUser);
        Assert.Equal(HttpStatusCode.Conflict, reservedClaimStatus);

        // US-10: approve the reserved claim -> item Claimed
        var (approveStatus, approveJson) = await _client.PatchJsonAsync(
            $"/api/officer/claims/{claimId}/approve", null, officer);
        Assert.Equal(HttpStatusCode.OK, approveStatus);
        var approveData = approveJson.GetProperty("data");
        Assert.Equal("Claimed", approveData.GetProperty("itemStatus").GetString());
        Assert.Equal(0, approveData.GetProperty("autoRejectedCount").GetInt32());

        // Approved-claim queue exposes the approved claim ready for handover
        var (approvedStatus, approvedJson) = await _client.GetJsonAsync(
            "/api/officer/claims/approved?readyOnly=true", officer);
        Assert.Equal(HttpStatusCode.OK, approvedStatus);
        Assert.Contains(approvedJson.GetProperty("data").EnumerateArray(), c =>
            c.GetProperty("claimId").GetInt32() == claimId &&
            !c.GetProperty("isHandedOver").GetBoolean());

        // US-11: handover -> item Returned, matched lost report Resolved
        var (handoverStatus, handoverJson) = await _client.PostJsonAsync("/api/officer/handovers", new
        {
            claimId,
            idDocumentType = "Campus ID",
            idDocumentNumber = "HU/1063/15",
            notes = "Collected in person."
        }, officer);
        Assert.Equal(HttpStatusCode.Created, handoverStatus);
        var handoverData = handoverJson.GetProperty("data");
        Assert.Equal("Returned", handoverData.GetProperty("itemStatus").GetString());
        Assert.Equal("Resolved", handoverData.GetProperty("lostReportStatus").GetString());
        var (resolvedEditStatus, resolvedEditJson) = await _client.PutJsonAsync($"/api/lost-reports/{lostId}", blockedEdit, abebe);
        Assert.Equal(HttpStatusCode.Conflict, resolvedEditStatus);
        Assert.Equal("Matched or resolved reports cannot be modified.", resolvedEditJson.GetProperty("message").GetString());
        var (resolvedCancelStatus, resolvedCancelJson) = await _client.PatchJsonAsync($"/api/lost-reports/{lostId}/cancel", null, abebe);
        Assert.Equal(HttpStatusCode.Conflict, resolvedCancelStatus);
        Assert.Equal("Matched or resolved reports cannot be modified.", resolvedCancelJson.GetProperty("message").GetString());
        var handoverId = handoverData.GetProperty("handoverId").GetInt32();
        Assert.Equal("****3/15", handoverData.GetProperty("idDocumentNumberMasked").GetString());
        Assert.Equal("Found Laptop", handoverData.GetProperty("foundItemTitle").GetString());
        Assert.DoesNotContain("HU/1063/15", handoverJson.GetRawText());

        // Handover history + receipt detail are retrievable and fully populated
        var (handoversStatus, handoversJson) = await _client.GetJsonAsync(
            "/api/officer/handovers?page=1&pageSize=10", officer);
        Assert.Equal(HttpStatusCode.OK, handoversStatus);
        Assert.Contains(handoversJson.GetProperty("data").GetProperty("items").EnumerateArray(), h =>
            h.GetProperty("handoverId").GetInt32() == handoverId);
        var (receiptStatus, receiptJson) = await _client.GetJsonAsync(
            $"/api/officer/handovers/{handoverId}", officer);
        Assert.Equal(HttpStatusCode.OK, receiptStatus);
        Assert.Equal("Collected in person.", receiptJson.GetProperty("data").GetProperty("notes").GetString());

        // Claim remains Approved in history, but dashboard hides pickup details and marks it handed over
        var (activityStatus, activityJson) = await _client.GetJsonAsync("/api/my-activity", abebe);
        Assert.Equal(HttpStatusCode.OK, activityStatus);
        var claimRow = activityJson.GetProperty("data").GetProperty("claims").EnumerateArray()
            .First(c => c.GetProperty("claimId").GetInt32() == claimId);
        Assert.True(claimRow.GetProperty("isHandedOver").GetBoolean());
        Assert.Equal(handoverId, claimRow.GetProperty("handoverId").GetInt32());
        Assert.Equal(System.Text.Json.JsonValueKind.Null, claimRow.GetProperty("storageBinCode").ValueKind);
        Assert.Equal(System.Text.Json.JsonValueKind.Null, claimRow.GetProperty("pickupInstructions").ValueKind);

        // Approved claims list indicates the claim has been handed over
        var (allApprovedStatus, allApprovedJson) = await _client.GetJsonAsync(
            "/api/officer/claims/approved", officer);
        Assert.Equal(HttpStatusCode.OK, allApprovedStatus);
        Assert.Contains(allApprovedJson.GetProperty("data").EnumerateArray(), c =>
            c.GetProperty("claimId").GetInt32() == claimId &&
            c.GetProperty("isHandedOver").GetBoolean());

        var (dupHandoverStatus, _) = await _client.PostJsonAsync("/api/officer/handovers", new
        {
            claimId,
            idDocumentType = "Campus ID",
            idDocumentNumber = "HU/1063/15"
        }, officer);
        Assert.Equal(HttpStatusCode.Conflict, dupHandoverStatus);

        // Match records list/detail exposed to officers
        var (matchesStatus, matchesJson) = await _client.GetJsonAsync("/api/officer/matches", officer);
        Assert.Equal(HttpStatusCode.OK, matchesStatus);
        Assert.Contains(matchesJson.GetProperty("data").GetProperty("items").EnumerateArray(), m =>
            m.GetProperty("foundItemId").GetInt32() == foundId &&
            m.GetProperty("lostReportId").GetInt32() == lostId);
    }

    [Fact]
    public async Task ApproveClaim_AutoRejectsOtherPendingClaims()
    {
        var admin = await _client.LoginAdminAsync();
        var officer = await _client.LoginOfficerAsync();
        var chaltu = await _client.LoginChaltuAsync();
        var categoryId = await _client.GetCategoryIdAsync(admin);
        var locationId = await _client.GetLocationIdAsync(admin);

        var (foundId, _) = await _client.CreateFoundItemAsync(
            chaltu, categoryId, locationId, "Competing Claims Item");
        await _client.VerifyFoundItemAsync(officer, foundId, "BIN-COMPETE");

        var (_, _, firstUser) = await _client.RegisterAndLoginCampusAsync("First Claimant");
        var (_, _, secondUser) = await _client.RegisterAndLoginCampusAsync("Second Claimant");

        var (firstStatus, firstJson) = await _client.PostJsonAsync("/api/claims", new
        {
            foundItemId = foundId,
            proofDescription = "First claimant proof details are long enough.",
            contactPhone = "+251911223344"
        }, firstUser);
        Assert.Equal(HttpStatusCode.Created, firstStatus);
        var firstClaimId = firstJson.GetProperty("data").GetProperty("claimId").GetInt32();

        var (secondStatus, _) = await _client.PostJsonAsync("/api/claims", new
        {
            foundItemId = foundId,
            proofDescription = "Second claimant proof details are long enough.",
            contactPhone = "+251900111222"
        }, secondUser);
        Assert.Equal(HttpStatusCode.Created, secondStatus);

        var (approveStatus, approveJson) = await _client.PatchJsonAsync(
            $"/api/officer/claims/{firstClaimId}/approve", null, officer);
        Assert.Equal(HttpStatusCode.OK, approveStatus);
        Assert.Equal(1, approveJson.GetProperty("data").GetProperty("autoRejectedCount").GetInt32());

        var (_, activityJson) = await _client.GetJsonAsync("/api/my-activity", secondUser);
        var rejectedClaim = activityJson.GetProperty("data").GetProperty("claims").EnumerateArray()
            .First(c => c.GetProperty("foundItemId").GetInt32() == foundId);
        Assert.Equal("Rejected", rejectedClaim.GetProperty("status").GetString());
        Assert.Equal("Approved for another verified claimant.",
            rejectedClaim.GetProperty("rejectionReason").GetString());
    }

    [Fact]
    public async Task VerifyAndRejectFoundItem_EnforcesStateRules()
    {
        var admin = await _client.LoginAdminAsync();
        var officer = await _client.LoginOfficerAsync();
        var chaltu = await _client.LoginChaltuAsync();
        var categoryId = await _client.GetCategoryIdAsync(admin);
        var locationId = await _client.GetLocationIdAsync(admin);

        var (item1, _) = await _client.CreateFoundItemAsync(chaltu, categoryId, locationId, "Verify Me");
        var (item2, _) = await _client.CreateFoundItemAsync(chaltu, categoryId, locationId, "Reject Me");

        var (blankBinStatus, blankBinJson) = await _client.PatchJsonAsync(
            $"/api/officer/found-items/{item1}/verify", new { storageBinCode = "  " }, officer);
        Assert.Equal(HttpStatusCode.BadRequest, blankBinStatus);
        Assert.Equal("Storage location code is required.", blankBinJson.GetProperty("message").GetString());

        await _client.VerifyFoundItemAsync(officer, item1);

        var (reVerifyStatus, _) = await _client.PatchJsonAsync(
            $"/api/officer/found-items/{item1}/verify", new { storageBinCode = "BIN-X" }, officer);
        Assert.Equal(HttpStatusCode.Conflict, reVerifyStatus);

        var (blankNoteStatus, _) = await _client.PatchJsonAsync(
            $"/api/officer/found-items/{item2}/reject", new { rejectionNote = "" }, officer);
        Assert.Equal(HttpStatusCode.BadRequest, blankNoteStatus);

        var (rejectStatus, rejectJson) = await _client.PatchJsonAsync(
            $"/api/officer/found-items/{item2}/reject", new { rejectionNote = "Duplicate submission." }, officer);
        Assert.Equal(HttpStatusCode.OK, rejectStatus);
        Assert.Equal("Rejected", rejectJson.GetProperty("data").GetProperty("status").GetString());

        var (reRejectStatus, _) = await _client.PatchJsonAsync(
            $"/api/officer/found-items/{item2}/reject", new { rejectionNote = "Again." }, officer);
        Assert.Equal(HttpStatusCode.Conflict, reRejectStatus);
    }

    [Fact]
    public async Task RejectClaim_RequiresReasonAndPendingStatus()
    {
        var admin = await _client.LoginAdminAsync();
        var officer = await _client.LoginOfficerAsync();
        var abebe = await _client.LoginAbebeAsync();
        var chaltu = await _client.LoginChaltuAsync();
        var categoryId = await _client.GetCategoryIdAsync(admin);
        var locationId = await _client.GetLocationIdAsync(admin);

        var (foundId, _) = await _client.CreateFoundItemAsync(chaltu, categoryId, locationId, "Claim Reject Item");
        await _client.VerifyFoundItemAsync(officer, foundId);

        var (claimStatus, claimJson) = await _client.PostJsonAsync("/api/claims", new
        {
            foundItemId = foundId,
            proofDescription = "This is my item with identifying details.",
            contactPhone = "+251911223344"
        }, abebe);
        Assert.Equal(HttpStatusCode.Created, claimStatus);
        var claimId = claimJson.GetProperty("data").GetProperty("claimId").GetInt32();

        var (blankReasonStatus, blankReasonJson) = await _client.PatchJsonAsync(
            $"/api/officer/claims/{claimId}/reject", new { rejectionReason = "" }, officer);
        Assert.Equal(HttpStatusCode.BadRequest, blankReasonStatus);
        Assert.Equal("Rejection reason is required.", blankReasonJson.GetProperty("message").GetString());

        var (rejectStatus, rejectJson) = await _client.PatchJsonAsync(
            $"/api/officer/claims/{claimId}/reject",
            new { rejectionReason = "Proof details do not match the item." }, officer);
        Assert.Equal(HttpStatusCode.OK, rejectStatus);
        Assert.Equal("Rejected", rejectJson.GetProperty("data").GetProperty("status").GetString());

        var (reRejectStatus, _) = await _client.PatchJsonAsync(
            $"/api/officer/claims/{claimId}/reject",
            new { rejectionReason = "Already rejected." }, officer);
        Assert.Equal(HttpStatusCode.Conflict, reRejectStatus);
    }
}
