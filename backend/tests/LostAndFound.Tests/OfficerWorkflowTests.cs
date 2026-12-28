using System.Net;
using Xunit;

namespace LostAndFound.Tests;

public class OfficerWorkflowTests : IClassFixture<ApiFactory>
{
    private readonly HttpClient _client;

    public OfficerWorkflowTests(ApiFactory factory) => _client = factory.CreateClient();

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

        var (secondClaimStatus, _) = await _client.PostJsonAsync("/api/claims", new
        {
            foundItemId = foundId,
            proofDescription = "I also own this laptop, please check my documents.",
            contactPhone = "+251900111222"
        }, chaltu);
        Assert.Equal(HttpStatusCode.Created, secondClaimStatus);

        // US-10: approve first claim -> item Claimed, competing claim auto-rejected
        var (approveStatus, approveJson) = await _client.PatchJsonAsync(
            $"/api/officer/claims/{claimId}/approve", null, officer);
        Assert.Equal(HttpStatusCode.OK, approveStatus);
        var approveData = approveJson.GetProperty("data");
        Assert.Equal("Claimed", approveData.GetProperty("itemStatus").GetString());
        Assert.Equal(1, approveData.GetProperty("autoRejectedCount").GetInt32());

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

        var (dupHandoverStatus, _) = await _client.PostJsonAsync("/api/officer/handovers", new
        {
            claimId,
            idDocumentType = "Campus ID",
            idDocumentNumber = "HU/1063/15"
        }, officer);
        Assert.Equal(HttpStatusCode.Conflict, dupHandoverStatus);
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
