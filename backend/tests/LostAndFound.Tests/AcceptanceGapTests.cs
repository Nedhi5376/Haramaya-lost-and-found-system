using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using Xunit;

namespace LostAndFound.Tests;

public class AcceptanceGapTests : IClassFixture<ApiFactory>
{
    private static readonly byte[] ValidPng = new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x20, 0x20 };

    private readonly HttpClient _client;

    public AcceptanceGapTests(ApiFactory factory) => _client = factory.CreateClient();

    [Fact]
    public async Task Notifications_AccessControlScopingAndMarkReadFlow()
    {
        var (unauthStatus, unauthJson) = await _client.GetJsonAsync("/api/notifications");
        Assert.Equal(HttpStatusCode.Unauthorized, unauthStatus);
        Assert.False(unauthJson.GetProperty("success").GetBoolean());

        var admin = await _client.LoginAdminAsync();
        var officer = await _client.LoginOfficerAsync();
        var finder = await _client.LoginChaltuAsync();
        var categoryId = await _client.GetCategoryIdAsync(admin);
        var locationId = await _client.GetLocationIdAsync(admin);

        var (_, _, claimant) = await _client.RegisterAndLoginCampusAsync("Notify Claimant");
        var (_, _, otherUser) = await _client.RegisterAndLoginCampusAsync("Notify Bystander");

        var (foundId, _) = await _client.CreateFoundItemAsync(finder, categoryId, locationId, "Notify Found Item");
        await _client.VerifyFoundItemAsync(officer, foundId, "BIN-NOTIFY");

        var (claimStatus, claimJson) = await _client.PostJsonAsync("/api/claims", new
        {
            foundItemId = foundId,
            proofDescription = "Notification test proof description with enough detail.",
            contactPhone = "+251911223344"
        }, claimant);
        Assert.Equal(HttpStatusCode.Created, claimStatus);
        var claimId = claimJson.GetProperty("data").GetProperty("claimId").GetInt32();

        var (listStatus, listJson) = await _client.GetJsonAsync("/api/notifications?isRead=false&page=1&pageSize=12", claimant);
        Assert.Equal(HttpStatusCode.OK, listStatus);
        var notificationsData = listJson.GetProperty("data");
        Assert.True(notificationsData.TryGetProperty("totalPages", out _));
        var notification = Assert.Single(notificationsData.GetProperty("items").EnumerateArray()
            .Where(n => n.GetProperty("relatedEntityId").ValueKind == JsonValueKind.Number &&
                        n.GetProperty("relatedEntityId").GetInt32() == claimId));
        var notificationId = notification.GetProperty("notificationId").GetInt32();
        Assert.False(notification.GetProperty("isRead").GetBoolean());

        var (unreadBeforeStatus, unreadBeforeJson) = await _client.GetJsonAsync("/api/notifications/unread-count", claimant);
        Assert.Equal(HttpStatusCode.OK, unreadBeforeStatus);
        Assert.True(unreadBeforeJson.GetProperty("data").GetInt32() >= 1);

        // Other users cannot mark someone else's notification read
        var (crossUserStatus, crossUserJson) = await _client.PatchJsonAsync(
            $"/api/notifications/{notificationId}/read", null, otherUser);
        Assert.Equal(HttpStatusCode.NotFound, crossUserStatus);
        Assert.Equal("Notification not found.", crossUserJson.GetProperty("message").GetString());

        var (markReadStatus, _) = await _client.PatchJsonAsync($"/api/notifications/{notificationId}/read", null, claimant);
        Assert.Equal(HttpStatusCode.OK, markReadStatus);

        var (approveStatus, _) = await _client.PatchJsonAsync($"/api/officer/claims/{claimId}/approve", null, officer);
        Assert.Equal(HttpStatusCode.OK, approveStatus);

        var (readAllStatus, _) = await _client.PatchJsonAsync("/api/notifications/read-all", null, claimant);
        Assert.Equal(HttpStatusCode.OK, readAllStatus);

        var (unreadAfterStatus, unreadAfterJson) = await _client.GetJsonAsync("/api/notifications/unread-count", claimant);
        Assert.Equal(HttpStatusCode.OK, unreadAfterStatus);
        Assert.Equal(0, unreadAfterJson.GetProperty("data").GetInt32());
    }

    [Fact]
    public async Task Audit_AccessControlAndFiltering()
    {
        var (unauthStatus, _) = await _client.GetJsonAsync("/api/audit");
        Assert.Equal(HttpStatusCode.Unauthorized, unauthStatus);

        var campus = await _client.LoginAbebeAsync();
        var officer = await _client.LoginOfficerAsync();
        var admin = await _client.LoginAdminAsync();

        var (campusStatus, _) = await _client.GetJsonAsync("/api/audit", campus);
        Assert.Equal(HttpStatusCode.Forbidden, campusStatus);

        var (officerStatus, _) = await _client.GetJsonAsync("/api/audit", officer);
        Assert.Equal(HttpStatusCode.Forbidden, officerStatus);

        var (meStatus, meJson) = await _client.GetJsonAsync("/api/auth/me", admin);
        Assert.Equal(HttpStatusCode.OK, meStatus);
        var adminUserId = meJson.GetProperty("data").GetProperty("userId").GetInt32();

        var from = Uri.EscapeDataString(DateTime.UtcNow.AddMinutes(-5).ToString("O"));
        var name = $"AuditFilter-{Guid.NewGuid():N}";
        var (createStatus, createJson) = await _client.PostJsonAsync(
            "/api/admin/categories", new { name }, admin);
        Assert.Equal(HttpStatusCode.Created, createStatus);
        var createdId = createJson.GetProperty("data").GetProperty("categoryId").GetInt32();
        var to = Uri.EscapeDataString(DateTime.UtcNow.AddMinutes(5).ToString("O"));

        var (auditStatus, auditJson) = await _client.GetJsonAsync(
            $"/api/audit?action=Create&entityType=Category&userId={adminUserId}&from={from}&to={to}&page=1&pageSize=20",
            admin);
        Assert.Equal(HttpStatusCode.OK, auditStatus);
        var data = auditJson.GetProperty("data");
        Assert.True(data.TryGetProperty("totalPages", out _));
        Assert.Equal(20, data.GetProperty("pageSize").GetInt32());
        Assert.NotEmpty(data.GetProperty("items").EnumerateArray());
        Assert.All(data.GetProperty("items").EnumerateArray(), item =>
        {
            Assert.Equal("Category", item.GetProperty("entityType").GetString());
            Assert.Equal(adminUserId, item.GetProperty("userId").GetInt32());
        });

        var (deleteStatus, _) = await _client.DeleteJsonAsync($"/api/admin/categories/{createdId}", admin);
        Assert.Equal(HttpStatusCode.OK, deleteStatus);
    }

    [Fact]
    public async Task LostReportPhoto_ReplaceRemoveEnforcesOwnershipValidationAndOpenStatus()
    {
        var admin = await _client.LoginAdminAsync();
        var owner = await _client.LoginAbebeAsync();
        var other = await _client.LoginChaltuAsync();
        var categoryId = await _client.GetCategoryIdAsync(admin);
        var locationId = await _client.GetLocationIdAsync(admin);

        var (lostId, _) = await _client.CreateLostReportAsync(owner, categoryId, locationId, "Photo Replace Test");

        var (nonOwnerStatus, nonOwnerJson) = await PutPhotoAsync(
            $"/api/lost-reports/{lostId}/photo", "photo.png", "image/png", ValidPng, other);
        Assert.Equal(HttpStatusCode.Forbidden, nonOwnerStatus);
        Assert.Equal("You can only modify your own lost reports.", nonOwnerJson.GetProperty("message").GetString());

        var (spoofStatus, spoofJson) = await PutPhotoAsync(
            $"/api/lost-reports/{lostId}/photo", "fake.png", "image/png", "not-a-valid-png"u8.ToArray(), owner);
        Assert.Equal(HttpStatusCode.BadRequest, spoofStatus);
        Assert.Equal("File content does not match a valid JPEG or PNG image.", spoofJson.GetProperty("message").GetString());

        var (replaceStatus, replaceJson) = await PutPhotoAsync(
            $"/api/lost-reports/{lostId}/photo", "real.png", "image/png", ValidPng, owner);
        Assert.Equal(HttpStatusCode.OK, replaceStatus);
        Assert.StartsWith("/uploads/lost-photos/", replaceJson.GetProperty("data").GetProperty("photoUrl").GetString());

        var (removeStatus, removeJson) = await _client.DeleteJsonAsync($"/api/lost-reports/{lostId}/photo", owner);
        Assert.Equal(HttpStatusCode.OK, removeStatus);
        Assert.Equal(JsonValueKind.Null, removeJson.GetProperty("data").GetProperty("photoUrl").ValueKind);

        var (cancelStatus, _) = await _client.PatchJsonAsync($"/api/lost-reports/{lostId}/cancel", null, owner);
        Assert.Equal(HttpStatusCode.OK, cancelStatus);

        var (cancelledReplaceStatus, cancelledReplaceJson) = await PutPhotoAsync(
            $"/api/lost-reports/{lostId}/photo", "real.png", "image/png", ValidPng, owner);
        Assert.Equal(HttpStatusCode.Conflict, cancelledReplaceStatus);
        Assert.Equal("Matched or resolved reports cannot be modified.", cancelledReplaceJson.GetProperty("message").GetString());
    }

    [Fact]
    public async Task US06_SearchSupportsSortOptionsAndRejectsInvalidSortOrOversizedKeyword()
    {
        var admin = await _client.LoginAdminAsync();
        var officer = await _client.LoginOfficerAsync();
        var reporter = await _client.LoginChaltuAsync();
        var user = await _client.LoginAbebeAsync();
        var categoryId = await _client.GetCategoryIdAsync(admin);
        var locationId = await _client.GetLocationIdAsync(admin);
        var prefix = $"US06Sort-{Guid.NewGuid():N}";

        async Task<int> CreateAndVerify(string title, int daysAgo)
        {
            var (status, json) = await _client.PostJsonAsync("/api/found-items", new
            {
                title,
                categoryId,
                locationId,
                dateFound = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-daysAgo)).ToString("yyyy-MM-dd"),
                publicDescription = "Sort option verification item.",
                privateDetails = "Hidden private note."
            }, reporter);
            Assert.Equal(HttpStatusCode.Created, status);
            var id = json.GetProperty("data").GetProperty("foundItemId").GetInt32();
            await _client.VerifyFoundItemAsync(officer, id, $"BIN-S-{id}");
            return id;
        }

        var alphaOldId = await CreateAndVerify($"{prefix} Alpha", 10);
        var betaNewId = await CreateAndVerify($"{prefix} Beta", 1);

        var (newestStatus, newestJson) = await _client.GetJsonAsync(
            $"/api/found-items?keyword={prefix}&sort=newest", user);
        Assert.Equal(HttpStatusCode.OK, newestStatus);
        var newestIds = newestJson.GetProperty("data").GetProperty("items").EnumerateArray()
            .Select(i => i.GetProperty("foundItemId").GetInt32()).ToArray();
        Assert.Equal(new[] { betaNewId, alphaOldId }, newestIds);

        var (oldestStatus, oldestJson) = await _client.GetJsonAsync(
            $"/api/found-items?keyword={prefix}&sort=oldest", user);
        Assert.Equal(HttpStatusCode.OK, oldestStatus);
        var oldestIds = oldestJson.GetProperty("data").GetProperty("items").EnumerateArray()
            .Select(i => i.GetProperty("foundItemId").GetInt32()).ToArray();
        Assert.Equal(new[] { alphaOldId, betaNewId }, oldestIds);

        var (titleStatus, titleJson) = await _client.GetJsonAsync(
            $"/api/found-items?keyword={prefix}&sort=title", user);
        Assert.Equal(HttpStatusCode.OK, titleStatus);
        var titleIds = titleJson.GetProperty("data").GetProperty("items").EnumerateArray()
            .Select(i => i.GetProperty("foundItemId").GetInt32()).ToArray();
        Assert.Equal(new[] { alphaOldId, betaNewId }, titleIds);

        var (refStatus, refJson) = await _client.GetJsonAsync(
            $"/api/found-items?keyword={prefix}&sort=reference", user);
        Assert.Equal(HttpStatusCode.OK, refStatus);
        Assert.Equal(2, refJson.GetProperty("data").GetProperty("items").GetArrayLength());

        var (badSortStatus, badSortJson) = await _client.GetJsonAsync(
            "/api/found-items?sort=invalid", user);
        Assert.Equal(HttpStatusCode.BadRequest, badSortStatus);
        Assert.Equal("Invalid sort option. Use newest, oldest, title, or reference.",
            badSortJson.GetProperty("message").GetString());

        var (longKeywordStatus, _) = await _client.GetJsonAsync(
            $"/api/found-items?keyword={new string('x', 101)}", user);
        Assert.Equal(HttpStatusCode.BadRequest, longKeywordStatus);
    }

    [Fact]
    public async Task US09_SubmitClaimRejectsShortProofAndMissingPhone()
    {
        var admin = await _client.LoginAdminAsync();
        var officer = await _client.LoginOfficerAsync();
        var finder = await _client.LoginChaltuAsync();
        var claimant = await _client.LoginAbebeAsync();
        var categoryId = await _client.GetCategoryIdAsync(admin);
        var locationId = await _client.GetLocationIdAsync(admin);

        var (foundId, _) = await _client.CreateFoundItemAsync(finder, categoryId, locationId, "US09 Validation Item");
        await _client.VerifyFoundItemAsync(officer, foundId, "BIN-US09-VAL");

        var (shortProofStatus, shortProofJson) = await _client.PostJsonAsync("/api/claims", new
        {
            foundItemId = foundId,
            proofDescription = "Too short",
            contactPhone = "+251911223344"
        }, claimant);
        Assert.Equal(HttpStatusCode.BadRequest, shortProofStatus);
        Assert.Equal("Proof description must be at least 15 characters.",
            shortProofJson.GetProperty("message").GetString());

        var (missingPhoneStatus, missingPhoneJson) = await _client.PostJsonAsync("/api/claims", new
        {
            foundItemId = foundId,
            proofDescription = "This proof description has more than fifteen characters.",
            contactPhone = "   "
        }, claimant);
        Assert.Equal(HttpStatusCode.BadRequest, missingPhoneStatus);
        Assert.Equal("Contact phone is required.",
            missingPhoneJson.GetProperty("message").GetString());
    }

    [Fact]
    public async Task US12_MyActivityIncludesRejectionNoteForRejectedFoundReport()
    {
        var admin = await _client.LoginAdminAsync();
        var officer = await _client.LoginOfficerAsync();
        var finder = await _client.LoginChaltuAsync();
        var categoryId = await _client.GetCategoryIdAsync(admin);
        var locationId = await _client.GetLocationIdAsync(admin);

        var (foundId, _) = await _client.CreateFoundItemAsync(
            finder, categoryId, locationId, "Rejected Activity Item", "Must stay hidden.");
        var (rejectStatus, _) = await _client.PatchJsonAsync(
            $"/api/officer/found-items/{foundId}/reject",
            new { rejectionNote = "Duplicate entry submitted earlier." },
            officer);
        Assert.Equal(HttpStatusCode.OK, rejectStatus);

        var (activityStatus, activityJson) = await _client.GetJsonAsync("/api/my-activity", finder);
        Assert.Equal(HttpStatusCode.OK, activityStatus);
        var foundRow = activityJson.GetProperty("data").GetProperty("foundReports").EnumerateArray()
            .First(f => f.GetProperty("foundItemId").GetInt32() == foundId);
        Assert.Equal("Rejected", foundRow.GetProperty("status").GetString());
        Assert.Equal("Duplicate entry submitted earlier.", foundRow.GetProperty("rejectionNote").GetString());
        Assert.DoesNotContain("privateDetails", activityJson.GetRawText());
        Assert.DoesNotContain("Must stay hidden.", activityJson.GetRawText());
    }

    [Fact]
    public async Task US14_ZeroVerifiedItemsReturnsZeroRecoveryRateAndCountsPendingSeparately()
    {
        var admin = await _client.LoginAdminAsync();
        var finder = await _client.LoginChaltuAsync();
        var categoryId = await _client.GetCategoryIdAsync(admin);
        var locationId = await _client.GetLocationIdAsync(admin);
        var reportDate = new DateOnly(2002, 5, 6);

        var (createStatus, _) = await _client.PostJsonAsync("/api/found-items", new
        {
            title = "Pending Only Report Item",
            categoryId,
            locationId,
            dateFound = reportDate.ToString("yyyy-MM-dd"),
            publicDescription = "Unverified item should not count as verified.",
            privateDetails = "Hidden marker."
        }, finder);
        Assert.Equal(HttpStatusCode.Created, createStatus);

        var (status, json) = await _client.GetJsonAsync(
            $"/api/reports/summary?startDate={reportDate:yyyy-MM-dd}&endDate={reportDate:yyyy-MM-dd}", admin);
        Assert.Equal(HttpStatusCode.OK, status);
        var data = json.GetProperty("data");
        Assert.Equal(0, data.GetProperty("totalVerifiedFoundItems").GetInt32());
        Assert.Equal(1, data.GetProperty("totalPendingItems").GetInt32());
        Assert.Equal(0, data.GetProperty("totalReturnedItems").GetInt32());
        Assert.Equal(0, data.GetProperty("recoveryRatePercent").GetDouble());
    }

    [Fact]
    public async Task OfficerEndpoints_Return404EnvelopeForMissingIds()
    {
        var officer = await _client.LoginOfficerAsync();
        const int missingId = 999999;

        var checks = new List<(HttpStatusCode Status, JsonElement Json)>
        {
            await _client.PatchJsonAsync($"/api/officer/found-items/{missingId}/verify", new { storageBinCode = "BIN-Z9" }, officer),
            await _client.PatchJsonAsync($"/api/officer/found-items/{missingId}/reject", new { rejectionNote = "Missing item." }, officer),
            await _client.GetJsonAsync($"/api/officer/found-items/{missingId}/suggested-matches", officer),
            await _client.PostJsonAsync("/api/officer/matches", new { lostReportId = missingId, foundItemId = missingId }, officer),
            await _client.GetJsonAsync($"/api/officer/matches/{missingId}", officer),
            await _client.PatchJsonAsync($"/api/officer/claims/{missingId}/approve", null, officer),
            await _client.PatchJsonAsync($"/api/officer/claims/{missingId}/reject", new { rejectionReason = "Missing claim." }, officer),
            await _client.PostJsonAsync("/api/officer/handovers", new
            {
                claimId = missingId,
                idDocumentType = "Campus ID",
                idDocumentNumber = "HU/9999/99"
            }, officer),
            await _client.GetJsonAsync($"/api/officer/handovers/{missingId}", officer)
        };

        foreach (var (status, json) in checks)
        {
            Assert.Equal(HttpStatusCode.NotFound, status);
            Assert.False(json.GetProperty("success").GetBoolean());
            Assert.Equal(JsonValueKind.Null, json.GetProperty("data").ValueKind);
        }
    }

    private async Task<(HttpStatusCode Status, JsonElement Json)> PutPhotoAsync(
        string url, string fileName, string contentType, byte[] bytes, string token)
    {
        using var content = new MultipartFormDataContent();
        var fileContent = new ByteArrayContent(bytes);
        fileContent.Headers.ContentType = new MediaTypeHeaderValue(contentType);
        content.Add(fileContent, "photo", fileName);

        using var request = new HttpRequestMessage(HttpMethod.Put, url) { Content = content };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        using var response = await _client.SendAsync(request);
        var raw = await response.Content.ReadAsStringAsync();
        if (string.IsNullOrWhiteSpace(raw))
            return (response.StatusCode, default);
        using var doc = JsonDocument.Parse(raw);
        return (response.StatusCode, doc.RootElement.Clone());
    }
}
