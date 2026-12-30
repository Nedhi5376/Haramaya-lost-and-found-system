using System.Net;
using Xunit;

namespace LostAndFound.Tests;

public class AdminAndReportsTests : IClassFixture<ApiFactory>
{
    private readonly HttpClient _client;

    public AdminAndReportsTests(ApiFactory factory) => _client = factory.CreateClient();

    [Fact]
    public async Task AdminUsers_ListHidesHashes_AndDeactivationBlocksLogin()
    {
        var admin = await _client.LoginAdminAsync();

        var (listStatus, listJson) = await _client.GetJsonAsync("/api/admin/users", admin);
        Assert.Equal(HttpStatusCode.OK, listStatus);
        Assert.DoesNotContain("passwordHash", listJson.GetRawText());

        var email = $"toggle.{Guid.NewGuid():N}@haramaya.edu.et";
        var (regStatus, _) = await _client.PostJsonAsync("/api/auth/register", new
        {
            fullName = "Toggle User",
            email,
            phoneNumber = "+251900555666",
            password = "Password123!"
        });
        Assert.Equal(HttpStatusCode.Created, regStatus);

        var users = (await _client.GetJsonAsync("/api/admin/users", admin)).Json.GetProperty("data");
        var userId = users.EnumerateArray().First(u => u.GetProperty("email").GetString() == email)
            .GetProperty("userId").GetInt32();

        var (deactivateStatus, deactivateJson) = await _client.PatchJsonAsync(
            $"/api/admin/users/{userId}", new { isActive = false }, admin);
        Assert.Equal(HttpStatusCode.OK, deactivateStatus);
        Assert.False(deactivateJson.GetProperty("data").GetProperty("isActive").GetBoolean());

        var (loginStatus, _) = await _client.PostJsonAsync("/api/auth/login", new { email, password = "Password123!" });
        Assert.Equal(HttpStatusCode.Unauthorized, loginStatus);

        var (reactivateStatus, _) = await _client.PatchJsonAsync(
            $"/api/admin/users/{userId}", new { isActive = true }, admin);
        Assert.Equal(HttpStatusCode.OK, reactivateStatus);
    }

    [Fact]
    public async Task Admin_CannotDeactivateOrDemoteLastActiveAdministrator()
    {
        var admin = await _client.LoginAdminAsync();
        var users = (await _client.GetJsonAsync("/api/admin/users", admin)).Json.GetProperty("data");
        var adminUser = users.EnumerateArray().First(u =>
            u.GetProperty("email").GetString() == TestHelpers.AdminEmail);
        var adminId = adminUser.GetProperty("userId").GetInt32();
        var campusRoleId = users.EnumerateArray().First(u =>
            u.GetProperty("email").GetString() == TestHelpers.AbebeEmail).GetProperty("roleId").GetInt32();

        var (deactivateStatus, deactivateJson) = await _client.PatchJsonAsync(
            $"/api/admin/users/{adminId}", new { isActive = false }, admin);
        Assert.Equal(HttpStatusCode.Conflict, deactivateStatus);
        Assert.Equal(
            "At least one active System Administrator account must remain.",
            deactivateJson.GetProperty("message").GetString());

        var (demoteStatus, _) = await _client.PatchJsonAsync(
            $"/api/admin/users/{adminId}", new { roleId = campusRoleId }, admin);
        Assert.Equal(HttpStatusCode.Conflict, demoteStatus);
    }

    [Fact]
    public async Task US13_AC2_AC3_DuplicateNamesAndInUseDeletionAreRejected()
    {
        var admin = await _client.LoginAdminAsync();
        var suffix = Guid.NewGuid().ToString("N")[..8];

        var catName = $"Smoke Category {suffix}";
        var (catCreateStatus, catCreateJson) = await _client.PostJsonAsync(
            "/api/admin/categories", new { name = catName }, admin);
        Assert.Equal(HttpStatusCode.Created, catCreateStatus);
        var catId = catCreateJson.GetProperty("data").GetProperty("categoryId").GetInt32();

        var (catDupStatus, catDupJson) = await _client.PostJsonAsync(
            "/api/admin/categories", new { name = catName.ToLowerInvariant() }, admin);
        Assert.Equal(HttpStatusCode.Conflict, catDupStatus);
        Assert.Equal("Name already exists.", catDupJson.GetProperty("message").GetString());

        var (catUpdateStatus, catUpdateJson) = await _client.PutJsonAsync(
            $"/api/admin/categories/{catId}", new { name = catName + " Updated", isActive = false }, admin);
        Assert.Equal(HttpStatusCode.OK, catUpdateStatus);
        Assert.False(catUpdateJson.GetProperty("data").GetProperty("isActive").GetBoolean());

        var (catDeleteStatus, _) = await _client.DeleteJsonAsync($"/api/admin/categories/{catId}", admin);
        Assert.Equal(HttpStatusCode.OK, catDeleteStatus);

        var adminCategoryId = await _client.GetCategoryIdAsync(admin, "Electronics");
        var (catInUseStatus, catInUseJson) = await _client.DeleteJsonAsync($"/api/admin/categories/{adminCategoryId}", admin);
        Assert.Equal(HttpStatusCode.Conflict, catInUseStatus);
        Assert.Equal(
            "Category is in use and cannot be deleted. Deactivate it instead.",
            catInUseJson.GetProperty("message").GetString());

        var locName = $"Smoke Location {suffix}";
        var (locCreateStatus, locCreateJson) = await _client.PostJsonAsync(
            "/api/admin/locations", new { name = locName }, admin);
        Assert.Equal(HttpStatusCode.Created, locCreateStatus);
        var locId = locCreateJson.GetProperty("data").GetProperty("locationId").GetInt32();
        var (locDupStatus, locDupJson) = await _client.PostJsonAsync(
            "/api/admin/locations", new { name = locName.ToUpperInvariant() }, admin);
        Assert.Equal(HttpStatusCode.Conflict, locDupStatus);
        Assert.Equal("Name already exists.", locDupJson.GetProperty("message").GetString());

        var (locUpdateStatus, _) = await _client.PutJsonAsync(
            $"/api/admin/locations/{locId}", new { name = locName + " Updated" }, admin);
        Assert.Equal(HttpStatusCode.OK, locUpdateStatus);

        var (locDeleteStatus, _) = await _client.DeleteJsonAsync($"/api/admin/locations/{locId}", admin);
        Assert.Equal(HttpStatusCode.OK, locDeleteStatus);

        var adminLocationId = await _client.GetLocationIdAsync(admin, "Main Library");
        var (locInUseStatus, locInUseJson) = await _client.DeleteJsonAsync($"/api/admin/locations/{adminLocationId}", admin);
        Assert.Equal(HttpStatusCode.Conflict, locInUseStatus);
        Assert.Equal("Location is in use and cannot be deleted. Deactivate it instead.",
            locInUseJson.GetProperty("message").GetString());

        var campus = await _client.LoginAbebeAsync();
        var (forbiddenStatus, _) = await _client.GetJsonAsync("/api/admin/categories", campus);
        Assert.Equal(HttpStatusCode.Forbidden, forbiddenStatus);
    }

    [Fact]
    public async Task SuccessfulAdminMutation_IsRecordedInAuditLog()
    {
        var admin = await _client.LoginAdminAsync();
        var name = $"Audited Category {Guid.NewGuid():N}";

        var (createStatus, _) = await _client.PostJsonAsync(
            "/api/admin/categories", new { name }, admin);
        Assert.Equal(HttpStatusCode.Created, createStatus);

        var (auditStatus, auditJson) = await _client.GetJsonAsync(
            "/api/audit?action=Create&entityType=Category&page=1&pageSize=20", admin);
        Assert.Equal(HttpStatusCode.OK, auditStatus);
        Assert.Contains(auditJson.GetProperty("data").GetProperty("items").EnumerateArray(), item =>
            item.GetProperty("action").GetString() == "Create" &&
            item.GetProperty("entityType").GetString() == "Category" &&
            item.GetProperty("userEmail").GetString() == TestHelpers.AdminEmail);
    }

    [Fact]
    public async Task US14_AC3_ReportRejectsStartDateAfterEndDate()
    {
        var officer = await _client.LoginOfficerAsync();
        var admin = await _client.LoginAdminAsync();
        var campus = await _client.LoginAbebeAsync();

        var (status, json) = await _client.GetJsonAsync("/api/reports/summary", officer);
        Assert.Equal(HttpStatusCode.OK, status);
        var data = json.GetProperty("data");
        foreach (var field in new[]
        {
            "totalLostReports", "totalVerifiedFoundItems", "totalReturnedItems",
            "totalPendingItems", "recoveryRatePercent", "byCategory", "byLocation", "agingUnclaimedItems"
        })
        {
            Assert.True(data.TryGetProperty(field, out _), $"Missing field {field}");
        }

        // Seeded FI-DEMO-0003 is Available and 45 days old -> must appear in aging
        Assert.Contains(data.GetProperty("agingUnclaimedItems").EnumerateArray(), item =>
            item.GetProperty("daysSinceFound").GetInt32() > 30);

        // Aging is a snapshot independent of the date range filter
        var (rangeStatus, rangeJson) = await _client.GetJsonAsync(
            "/api/reports/summary?startDate=2030-01-01&endDate=2030-01-02", officer);
        Assert.Equal(HttpStatusCode.OK, rangeStatus);
        Assert.Equal(0, rangeJson.GetProperty("data").GetProperty("totalLostReports").GetInt32());
        Assert.NotEmpty(rangeJson.GetProperty("data").GetProperty("agingUnclaimedItems").EnumerateArray());

        var (adminStatus, _) = await _client.GetJsonAsync("/api/reports/summary", admin);
        Assert.Equal(HttpStatusCode.OK, adminStatus);

        var (campusStatus, _) = await _client.GetJsonAsync("/api/reports/summary", campus);
        Assert.Equal(HttpStatusCode.Forbidden, campusStatus);

        var (badRangeStatus, badRangeJson) = await _client.GetJsonAsync(
            "/api/reports/summary?startDate=2026-12-31&endDate=2026-01-01", officer);
        Assert.Equal(HttpStatusCode.BadRequest, badRangeStatus);
        Assert.Equal("Start date must be on or before end date.", badRangeJson.GetProperty("message").GetString());
    }

    [Fact]
    public async Task US14_AC1_DateFilteredReportComputesTotalsRecoveryAndGroupedCounts()
    {
        var admin = await _client.LoginAdminAsync();
        var officer = await _client.LoginOfficerAsync();
        var owner = await _client.LoginAbebeAsync();
        var finder = await _client.LoginChaltuAsync();
        var categoryId = await _client.GetCategoryIdAsync(admin, "Electronics");
        var locationId = await _client.GetLocationIdAsync(admin, "Main Library");
        var reportDate = new DateOnly(2001, 2, 3);

        var (lostId, _) = await _client.CreateLostReportAsync(owner, categoryId, locationId,
            "US14 historical lost item", reportDate.ToString("yyyy-MM-dd"));
        var (foundStatus, foundJson) = await _client.PostJsonAsync("/api/found-items", new
        {
            title = "US14 historical returned item",
            categoryId,
            locationId,
            dateFound = reportDate.ToString("yyyy-MM-dd"),
            publicDescription = "Item used to check exact report totals.",
            privateDetails = "Unique ownership mark."
        }, finder);
        Assert.Equal(HttpStatusCode.Created, foundStatus);
        var foundId = foundJson.GetProperty("data").GetProperty("foundItemId").GetInt32();
        await _client.VerifyFoundItemAsync(officer, foundId, "BIN-US14-RETURNED");
        var (matchStatus, _) = await _client.PostJsonAsync("/api/officer/matches",
            new { lostReportId = lostId, foundItemId = foundId }, officer);
        Assert.Equal(HttpStatusCode.Created, matchStatus);
        var (claimStatus, claimJson) = await _client.PostJsonAsync("/api/claims", new
        {
            foundItemId = foundId,
            proofDescription = "This serial and ownership mark are mine.",
            contactPhone = "+251911223344"
        }, owner);
        Assert.Equal(HttpStatusCode.Created, claimStatus);
        var claimId = claimJson.GetProperty("data").GetProperty("claimId").GetInt32();
        var (approveStatus, _) = await _client.PatchJsonAsync($"/api/officer/claims/{claimId}/approve", null, officer);
        Assert.Equal(HttpStatusCode.OK, approveStatus);
        var (handoverStatus, _) = await _client.PostJsonAsync("/api/officer/handovers", new
        {
            claimId,
            idDocumentType = "Campus ID",
            idDocumentNumber = "HU/2001/0042"
        }, officer);
        Assert.Equal(HttpStatusCode.Created, handoverStatus);

        var (reportStatus, reportJson) = await _client.GetJsonAsync(
            $"/api/reports/summary?startDate={reportDate:yyyy-MM-dd}&endDate={reportDate:yyyy-MM-dd}", admin);
        Assert.Equal(HttpStatusCode.OK, reportStatus);
        var data = reportJson.GetProperty("data");
        Assert.Equal(1, data.GetProperty("totalLostReports").GetInt32());
        Assert.Equal(1, data.GetProperty("totalVerifiedFoundItems").GetInt32());
        Assert.Equal(1, data.GetProperty("totalReturnedItems").GetInt32());
        Assert.Equal(100, data.GetProperty("recoveryRatePercent").GetDouble());
        var (officerReportStatus, officerReportJson) = await _client.GetJsonAsync(
            $"/api/reports/summary?startDate={reportDate:yyyy-MM-dd}&endDate={reportDate:yyyy-MM-dd}", officer);
        Assert.Equal(HttpStatusCode.OK, officerReportStatus);
        Assert.Equal(1, officerReportJson.GetProperty("data").GetProperty("totalReturnedItems").GetInt32());
        var categoryRow = Assert.Single(data.GetProperty("byCategory").EnumerateArray());
        Assert.Equal("Electronics", categoryRow.GetProperty("categoryName").GetString());
        Assert.Equal(1, categoryRow.GetProperty("lostCount").GetInt32());
        Assert.Equal(1, categoryRow.GetProperty("foundCount").GetInt32());
        Assert.Equal(1, categoryRow.GetProperty("returnedCount").GetInt32());
        var locationRow = Assert.Single(data.GetProperty("byLocation").EnumerateArray());
        Assert.Equal("Main Library", locationRow.GetProperty("locationName").GetString());
        Assert.Equal(1, locationRow.GetProperty("lostCount").GetInt32());
        Assert.Equal(1, locationRow.GetProperty("foundCount").GetInt32());
        Assert.Equal(1, locationRow.GetProperty("returnedCount").GetInt32());
    }

    [Fact]
    public async Task US14_AC2_AgingListShowsExactDaysAndStorageBinForAvailableItem()
    {
        var admin = await _client.LoginAdminAsync();
        var officer = await _client.LoginOfficerAsync();
        var finder = await _client.LoginChaltuAsync();
        var categoryId = await _client.GetCategoryIdAsync(admin);
        var locationId = await _client.GetLocationIdAsync(admin);
        var dateFound = DateOnly.FromDateTime(DateTime.UtcNow).AddDays(-45);
        var (status, json) = await _client.PostJsonAsync("/api/found-items", new
        {
            title = "US14 exact aging check",
            categoryId,
            locationId,
            dateFound = dateFound.ToString("yyyy-MM-dd"),
            publicDescription = "Available unclaimed item with exact age.",
            privateDetails = "Private marker for aging check."
        }, finder);
        Assert.Equal(HttpStatusCode.Created, status);
        var foundId = json.GetProperty("data").GetProperty("foundItemId").GetInt32();
        await _client.VerifyFoundItemAsync(officer, foundId, "BIN-US14-45DAYS");

        var (reportStatus, reportJson) = await _client.GetJsonAsync("/api/reports/summary", admin);
        Assert.Equal(HttpStatusCode.OK, reportStatus);
        var agingItem = Assert.Single(reportJson.GetProperty("data").GetProperty("agingUnclaimedItems")
            .EnumerateArray().Where(item => item.GetProperty("foundItemId").GetInt32() == foundId));
        Assert.Equal("BIN-US14-45DAYS", agingItem.GetProperty("storageBinCode").GetString());
        Assert.Equal(dateFound.ToString("yyyy-MM-dd"), agingItem.GetProperty("dateFound").GetString());
        Assert.Equal(DateOnly.FromDateTime(DateTime.UtcNow).DayNumber - dateFound.DayNumber,
            agingItem.GetProperty("daysSinceFound").GetInt32());
    }

    [Fact]
    public async Task US12_AC1_MyActivityReturnsThreeCollectionsWithCurrentStatuses()
    {
        var abebe = await _client.LoginAbebeAsync();
        var chaltu = await _client.LoginChaltuAsync();
        var officer = await _client.LoginOfficerAsync();
        var admin = await _client.LoginAdminAsync();
        var categoryId = await _client.GetCategoryIdAsync(admin);
        var locationId = await _client.GetLocationIdAsync(admin);

        var (foundId, _) = await _client.CreateFoundItemAsync(abebe, categoryId, locationId,
            "My Activity Found Item", "Secret detail that must stay private.");
        var (lostId, _) = await _client.CreateLostReportAsync(abebe, categoryId, locationId, "My Activity Lost Item");
        var (claimableFoundId, _) = await _client.CreateFoundItemAsync(chaltu, categoryId, locationId,
            "My Activity Claim Item", "Claim item's private details.");
        await _client.VerifyFoundItemAsync(officer, claimableFoundId, "BIN-MY-ACTIVITY");
        var (claimStatus, claimJson) = await _client.PostJsonAsync("/api/claims", new
        {
            foundItemId = claimableFoundId,
            proofDescription = "I can identify the label and exact contents.",
            contactPhone = "+251911223344"
        }, abebe);
        Assert.Equal(HttpStatusCode.Created, claimStatus);
        var claimId = claimJson.GetProperty("data").GetProperty("claimId").GetInt32();

        var (status, json) = await _client.GetJsonAsync("/api/my-activity", abebe);
        Assert.Equal(HttpStatusCode.OK, status);
        var data = json.GetProperty("data");
        Assert.True(data.TryGetProperty("lostReports", out _));
        Assert.True(data.TryGetProperty("foundReports", out _));
        Assert.True(data.TryGetProperty("claims", out _));
        Assert.Contains(data.GetProperty("foundReports").EnumerateArray(), f =>
            f.GetProperty("foundItemId").GetInt32() == foundId &&
            f.GetProperty("status").GetString() == "Pending Verification");
        Assert.Contains(data.GetProperty("lostReports").EnumerateArray(), report =>
            report.GetProperty("lostReportId").GetInt32() == lostId && report.GetProperty("status").GetString() == "Open");
        Assert.Contains(data.GetProperty("claims").EnumerateArray(), claim =>
            claim.GetProperty("claimId").GetInt32() == claimId && claim.GetProperty("status").GetString() == "Pending");
        Assert.DoesNotContain("privateDetails", json.GetRawText());
    }
}
