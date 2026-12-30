using System.Net;
using Xunit;

namespace LostAndFound.Tests;

public class ReportingTests : IClassFixture<ApiFactory>
{
    private readonly HttpClient _client;

    public ReportingTests(ApiFactory factory) => _client = factory.CreateClient();

    [Fact]
    public async Task US03_AC1_ValidLostReportIsOpenAndReturnsReferenceCode()
    {
        var abebe = await _client.LoginAbebeAsync();
        var admin = await _client.LoginAdminAsync();
        var categoryId = await _client.GetCategoryIdAsync(admin);
        var locationId = await _client.GetLocationIdAsync(admin);

        var png = new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x20, 0x20 };
        var (status, json) = await _client.PostMultipartAsync(
            "/api/lost-reports",
            new Dictionary<string, string>
            {
                ["title"] = "Black Phone",
                ["categoryId"] = categoryId.ToString(),
                ["locationId"] = locationId.ToString(),
                ["dateLost"] = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-1)).ToString("yyyy-MM-dd"),
                ["description"] = "Phone lost near the library entrance."
            },
            ("photo", "phone.png", "image/png", png),
            abebe);

        Assert.Equal(HttpStatusCode.Created, status);
        var data = json.GetProperty("data");
        Assert.StartsWith("LR-", data.GetProperty("referenceCode").GetString());
        Assert.StartsWith("/uploads/lost-photos/", data.GetProperty("photoUrl").GetString());
        Assert.Equal("Open", data.GetProperty("status").GetString());
    }

    [Fact]
    public async Task US03_AC2_FutureLostDateIsRejectedWithSpecifiedMessage()
    {
        var abebe = await _client.LoginAbebeAsync();
        var admin = await _client.LoginAdminAsync();
        var categoryId = await _client.GetCategoryIdAsync(admin);
        var locationId = await _client.GetLocationIdAsync(admin);

        var (status, json) = await _client.PostMultipartAsync(
            "/api/lost-reports",
            new Dictionary<string, string>
            {
                ["title"] = "Future Item",
                ["categoryId"] = categoryId.ToString(),
                ["locationId"] = locationId.ToString(),
                ["dateLost"] = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(2)).ToString("yyyy-MM-dd"),
                ["description"] = "This date is in the future."
            },
            null,
            abebe);

        Assert.Equal(HttpStatusCode.BadRequest, status);
        Assert.Equal("Date lost cannot be in the future.", json.GetProperty("message").GetString());
    }

    [Fact]
    public async Task US03_AC3_InvalidOrOversizedPhotoIsRejectedWithFileMessage()
    {
        var abebe = await _client.LoginAbebeAsync();
        var admin = await _client.LoginAdminAsync();
        var categoryId = await _client.GetCategoryIdAsync(admin);
        var locationId = await _client.GetLocationIdAsync(admin);
        var fields = new Dictionary<string, string>
        {
            ["title"] = "Lost Camera", ["categoryId"] = categoryId.ToString(),
            ["locationId"] = locationId.ToString(),
            ["dateLost"] = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-1)).ToString("yyyy-MM-dd"),
            ["description"] = "Camera lost near the cafeteria."
        };

        var (typeStatus, typeJson) = await _client.PostMultipartAsync("/api/lost-reports", fields,
            ("photo", "camera.gif", "image/gif", new byte[] { 0x47, 0x49, 0x46, 0x38 }), abebe);
        Assert.Equal(HttpStatusCode.BadRequest, typeStatus);
        Assert.Equal("Only JPG and PNG images are allowed.", typeJson.GetProperty("message").GetString());

        var (sizeStatus, sizeJson) = await _client.PostMultipartAsync("/api/lost-reports", fields,
            ("photo", "camera.png", "image/png", new byte[2 * 1024 * 1024 + 1]), abebe);
        Assert.Equal(HttpStatusCode.BadRequest, sizeStatus);
        Assert.Equal("Photo size must be 2 MB or less.", sizeJson.GetProperty("message").GetString());
    }

    [Fact]
    public async Task US04_AC1_ValidFoundReportIsPendingAndPrivateDetailsAreOfficerOnly()
    {
        var chaltu = await _client.LoginChaltuAsync();
        var admin = await _client.LoginAdminAsync();
        var categoryId = await _client.GetCategoryIdAsync(admin);
        var locationId = await _client.GetLocationIdAsync(admin);

        var (status, json) = await _client.PostJsonAsync("/api/found-items", new
        {
            title = "Found Backpack",
            categoryId,
            locationId,
            dateFound = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-1)).ToString("yyyy-MM-dd"),
            publicDescription = "Blue backpack found in the library.",
            privateDetails = "Red notebook inside the front pocket."
        }, chaltu);

        Assert.Equal(HttpStatusCode.Created, status);
        var data = json.GetProperty("data");
        Assert.Equal("Pending Verification", data.GetProperty("status").GetString());
        Assert.False(data.TryGetProperty("privateDetails", out _));

        var foundId = data.GetProperty("foundItemId").GetInt32();
        var officer = await _client.LoginOfficerAsync();
        var (pendingStatus, pendingJson) = await _client.GetJsonAsync("/api/officer/found-items/pending", officer);
        Assert.Equal(HttpStatusCode.OK, pendingStatus);
        Assert.Contains(pendingJson.GetProperty("data").EnumerateArray(), item =>
            item.GetProperty("foundItemId").GetInt32() == foundId &&
            item.GetProperty("privateDetails").GetString() == "Red notebook inside the front pocket.");
    }

    [Fact]
    public async Task US04_AC2_PendingFoundItemIsHiddenUntilOfficerVerifiesIt()
    {
        var reporter = await _client.LoginChaltuAsync();
        var user = await _client.LoginAbebeAsync();
        var officer = await _client.LoginOfficerAsync();
        var admin = await _client.LoginAdminAsync();
        var categoryId = await _client.GetCategoryIdAsync(admin);
        var locationId = await _client.GetLocationIdAsync(admin);
        var (foundId, _) = await _client.CreateFoundItemAsync(reporter, categoryId, locationId, "US04 visibility item");

        var (beforeStatus, beforeJson) = await _client.GetJsonAsync("/api/found-items?keyword=US04%20visibility%20item", user);
        Assert.Equal(HttpStatusCode.OK, beforeStatus);
        Assert.DoesNotContain(beforeJson.GetProperty("data").GetProperty("items").EnumerateArray(), item =>
            item.GetProperty("foundItemId").GetInt32() == foundId);

        await _client.VerifyFoundItemAsync(officer, foundId, "BIN-US04");
        var (afterStatus, afterJson) = await _client.GetJsonAsync("/api/found-items?keyword=US04%20visibility%20item", user);
        Assert.Equal(HttpStatusCode.OK, afterStatus);
        Assert.Contains(afterJson.GetProperty("data").GetProperty("items").EnumerateArray(), item =>
            item.GetProperty("foundItemId").GetInt32() == foundId && item.GetProperty("status").GetString() == "Available");
    }

    [Fact]
    public async Task US04_AC3_FutureFoundDateIsRejectedWithSpecifiedMessage()
    {
        var chaltu = await _client.LoginChaltuAsync();
        var admin = await _client.LoginAdminAsync();
        var categoryId = await _client.GetCategoryIdAsync(admin);
        var locationId = await _client.GetLocationIdAsync(admin);
        var (status, json) = await _client.PostJsonAsync("/api/found-items", new
        {
            title = "Future found item", categoryId, locationId,
            dateFound = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(1)).ToString("yyyy-MM-dd"),
            publicDescription = "This item date is in the future."
        }, chaltu);
        Assert.Equal(HttpStatusCode.BadRequest, status);
        Assert.Equal("Date found cannot be in the future.", json.GetProperty("message").GetString());
    }

    [Fact]
    public async Task US05_AC1_OwnerCanEditAndCancelOpenReport()
    {
        var abebe = await _client.LoginAbebeAsync();
        var chaltu = await _client.LoginChaltuAsync();
        var admin = await _client.LoginAdminAsync();
        var categoryId = await _client.GetCategoryIdAsync(admin);
        var locationId = await _client.GetLocationIdAsync(admin);

        var (lostId, _) = await _client.CreateLostReportAsync(abebe, categoryId, locationId, "Editable Report");

        var (nonOwnerStatus, _) = await _client.PutJsonAsync($"/api/lost-reports/{lostId}", new
        {
            title = "Hijacked",
            categoryId,
            locationId,
            dateLost = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-1)).ToString("yyyy-MM-dd"),
            description = "Hijacked description with enough text."
        }, chaltu);
        Assert.Equal(HttpStatusCode.Forbidden, nonOwnerStatus);
        var (nonOwnerCancelStatus, _) = await _client.PatchJsonAsync($"/api/lost-reports/{lostId}/cancel", null, chaltu);
        Assert.Equal(HttpStatusCode.Forbidden, nonOwnerCancelStatus);

        var (editStatus, editJson) = await _client.PutJsonAsync($"/api/lost-reports/{lostId}", new
        {
            title = "Editable Report Updated",
            categoryId,
            locationId,
            dateLost = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-2)).ToString("yyyy-MM-dd"),
            description = "Updated description with more details."
        }, abebe);
        Assert.Equal(HttpStatusCode.OK, editStatus);
        Assert.Equal("Editable Report Updated", editJson.GetProperty("data").GetProperty("title").GetString());
        Assert.True(editJson.GetProperty("data").TryGetProperty("updatedAt", out _));

        var (cancelStatus, cancelJson) = await _client.PatchJsonAsync($"/api/lost-reports/{lostId}/cancel", null, abebe);
        Assert.Equal(HttpStatusCode.OK, cancelStatus);
        Assert.Equal("Cancelled", cancelJson.GetProperty("data").GetProperty("status").GetString());

        var (editCancelledStatus, _) = await _client.PutJsonAsync($"/api/lost-reports/{lostId}", new
        {
            title = "Should Fail",
            categoryId,
            locationId,
            dateLost = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-2)).ToString("yyyy-MM-dd"),
            description = "Editing a cancelled report must conflict."
        }, abebe);
        Assert.Equal(HttpStatusCode.Conflict, editCancelledStatus);
    }

    [Fact]
    public async Task SearchFoundItems_ReturnsOnlyAvailableAndClampsPageSize()
    {
        var abebe = await _client.LoginAbebeAsync();

        var (status, json) = await _client.GetJsonAsync("/api/found-items?keyword=keys&pageSize=5000", abebe);
        Assert.Equal(HttpStatusCode.OK, status);
        var data = json.GetProperty("data");
        Assert.True(data.GetProperty("totalCount").GetInt32() >= 1);
        Assert.Equal(100, data.GetProperty("pageSize").GetInt32());
        Assert.All(data.GetProperty("items").EnumerateArray(), item =>
            Assert.Equal("Available", item.GetProperty("status").GetString()));
        Assert.DoesNotContain("privateDetails", json.GetRawText());

        var (badRangeStatus, badRangeJson) = await _client.GetJsonAsync(
            "/api/found-items?fromDate=2026-12-30&toDate=2026-12-01", abebe);
        Assert.Equal(HttpStatusCode.BadRequest, badRangeStatus);
        Assert.Equal("Start date must be on or before end date.", badRangeJson.GetProperty("message").GetString());
    }

    [Fact]
    public async Task US06_AC1_SearchRequiresKeywordCategoryLocationAndDateFiltersToMatch()
    {
        var admin = await _client.LoginAdminAsync();
        var officer = await _client.LoginOfficerAsync();
        var reporter = await _client.LoginChaltuAsync();
        var user = await _client.LoginAbebeAsync();
        var electronics = await _client.GetCategoryIdAsync(admin, "Electronics");
        var books = await _client.GetCategoryIdAsync(admin, "Books & Notebooks");
        var library = await _client.GetLocationIdAsync(admin, "Main Library");
        var cafeteria = await _client.GetLocationIdAsync(admin, "Central Cafeteria");
        var inRange = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-3));
        var outOfRange = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-10));

        async Task<int> CreateItem(string title, int categoryId, int locationId, DateOnly dateFound)
        {
            var (createStatus, createJson) = await _client.PostJsonAsync("/api/found-items", new
            {
                title,
                categoryId,
                locationId,
                dateFound = dateFound.ToString("yyyy-MM-dd"),
                publicDescription = "US06 shared keyword in public description.",
                privateDetails = "US06 private proof marker."
            }, reporter);
            Assert.Equal(HttpStatusCode.Created, createStatus);
            return createJson.GetProperty("data").GetProperty("foundItemId").GetInt32();
        }

        var expectedId = await CreateItem("US06 shared match", electronics, library, inRange);
        var wrongCategoryId = await CreateItem("US06 shared wrong category", books, library, inRange);
        var wrongLocationId = await CreateItem("US06 shared wrong location", electronics, cafeteria, inRange);
        var wrongDateId = await CreateItem("US06 shared old date", electronics, library, outOfRange);
        var pendingId = await CreateItem("US06 shared still pending", electronics, library, inRange);

        foreach (var itemId in new[] { expectedId, wrongCategoryId, wrongLocationId, wrongDateId })
            await _client.VerifyFoundItemAsync(officer, itemId, $"BIN-US06-{itemId}");

        var query = $"/api/found-items?keyword=US06%20shared&categoryId={electronics}&locationId={library}" +
                    $"&fromDate={inRange.AddDays(-2):yyyy-MM-dd}&toDate={inRange.AddDays(2):yyyy-MM-dd}";
        var (searchStatus, searchJson) = await _client.GetJsonAsync(query, user);
        Assert.Equal(HttpStatusCode.OK, searchStatus);
        var results = searchJson.GetProperty("data").GetProperty("items").EnumerateArray().ToArray();
        Assert.Collection(results, item =>
        {
            Assert.Equal(expectedId, item.GetProperty("foundItemId").GetInt32());
            Assert.Equal("Available", item.GetProperty("status").GetString());
        });
        Assert.DoesNotContain(results, item => item.GetProperty("foundItemId").GetInt32() == pendingId);
    }

    [Fact]
    public async Task US06_AC2_PublicSearchAndDetailNeverExposePrivateIdentifyingDetails()
    {
        var admin = await _client.LoginAdminAsync();
        var officer = await _client.LoginOfficerAsync();
        var reporter = await _client.LoginChaltuAsync();
        var user = await _client.LoginAbebeAsync();
        var categoryId = await _client.GetCategoryIdAsync(admin);
        var locationId = await _client.GetLocationIdAsync(admin);
        var (foundId, _) = await _client.CreateFoundItemAsync(
            reporter, categoryId, locationId, "US06 private detail check", "UNIQUE-PRIVATE-PROOF-7319");
        await _client.VerifyFoundItemAsync(officer, foundId, "BIN-US06-PRIVATE");

        var (searchStatus, searchJson) = await _client.GetJsonAsync("/api/found-items?keyword=US06%20private%20detail%20check", user);
        Assert.Equal(HttpStatusCode.OK, searchStatus);
        Assert.Contains(searchJson.GetProperty("data").GetProperty("items").EnumerateArray(),
            item => item.GetProperty("foundItemId").GetInt32() == foundId);
        Assert.DoesNotContain("UNIQUE-PRIVATE-PROOF-7319", searchJson.GetRawText());
        Assert.DoesNotContain("privateDetails", searchJson.GetRawText());

        var (detailStatus, detailJson) = await _client.GetJsonAsync($"/api/found-items/{foundId}", user);
        Assert.Equal(HttpStatusCode.OK, detailStatus);
        Assert.DoesNotContain("UNIQUE-PRIVATE-PROOF-7319", detailJson.GetRawText());
        Assert.DoesNotContain("privateDetails", detailJson.GetRawText());
    }

    [Fact]
    public async Task US06_AC3_NoMatchesReturnAnEmptyPageForTheFrontendEmptyState()
    {
        var user = await _client.LoginAbebeAsync();
        var uniqueKeyword = $"US06-no-match-{Guid.NewGuid():N}";
        var (status, json) = await _client.GetJsonAsync($"/api/found-items?keyword={uniqueKeyword}", user);
        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Equal(0, json.GetProperty("data").GetProperty("totalCount").GetInt32());
        Assert.Empty(json.GetProperty("data").GetProperty("items").EnumerateArray());
    }

    [Fact]
    public async Task ReportManagement_IsCampusUserOnly_WhileSearchIsAvailableToOfficer()
    {
        var campusUser = await _client.LoginAbebeAsync();
        var officer = await _client.LoginOfficerAsync();
        var admin = await _client.LoginAdminAsync();
        var categoryId = await _client.GetCategoryIdAsync(admin);
        var locationId = await _client.GetLocationIdAsync(admin);
        var (foundItemId, _) = await _client.CreateFoundItemAsync(campusUser, categoryId, locationId);

        var (personalReportsStatus, _) = await _client.GetJsonAsync("/api/lost-reports", officer);
        Assert.Equal(HttpStatusCode.Forbidden, personalReportsStatus);

        var (reportLostStatus, _) = await _client.PostMultipartAsync("/api/lost-reports", new Dictionary<string, string>
        {
            ["title"] = "Officer submitted lost report",
            ["categoryId"] = categoryId.ToString(),
            ["locationId"] = locationId.ToString(),
            ["dateLost"] = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-1)).ToString("yyyy-MM-dd"),
            ["description"] = "An officer must not submit a campus report."
        }, null, officer);
        Assert.Equal(HttpStatusCode.Forbidden, reportLostStatus);

        var (reportFoundStatus, _) = await _client.PostJsonAsync("/api/found-items", new
        {
            title = "Officer submitted item",
            categoryId,
            locationId,
            dateFound = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-1)).ToString("yyyy-MM-dd"),
            publicDescription = "An officer must not submit a campus report."
        }, officer);
        Assert.Equal(HttpStatusCode.Forbidden, reportFoundStatus);

        var (editStatus, _) = await _client.PutJsonAsync($"/api/found-items/{foundItemId}", new
        {
            title = "Officer edit",
            categoryId,
            locationId,
            dateFound = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-1)).ToString("yyyy-MM-dd"),
            publicDescription = "An officer must not edit the reporter's submission."
        }, officer);
        Assert.Equal(HttpStatusCode.Forbidden, editStatus);

        var (withdrawStatus, _) = await _client.DeleteJsonAsync($"/api/found-items/{foundItemId}", officer);
        Assert.Equal(HttpStatusCode.Forbidden, withdrawStatus);

        var (searchStatus, _) = await _client.GetJsonAsync("/api/found-items", officer);
        Assert.Equal(HttpStatusCode.OK, searchStatus);
    }
}
