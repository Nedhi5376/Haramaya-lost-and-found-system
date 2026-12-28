using System.Net;
using System.Text.Json;
using Xunit;

namespace LostAndFound.Tests;

public class P0FixesTests : IClassFixture<ApiFactory>
{
    private readonly HttpClient _client;

    public P0FixesTests(ApiFactory factory) => _client = factory.CreateClient();

    [Fact]
    public async Task ReferenceData_RequiresAuth_AndReturnsOnlyActiveOptions()
    {
        var (unauthStatus, unauthJson) = await _client.GetJsonAsync("/api/reference/categories");
        Assert.Equal(HttpStatusCode.Unauthorized, unauthStatus);
        Assert.False(unauthJson.GetProperty("success").GetBoolean());

        var admin = await _client.LoginAdminAsync();
        var campus = await _client.LoginAbebeAsync();

        var suffix = Guid.NewGuid().ToString("N")[..8];
        var name = $"Reference Filter {suffix}";
        var (createStatus, createJson) = await _client.PostJsonAsync(
            "/api/admin/categories", new { name }, admin);
        Assert.Equal(HttpStatusCode.Created, createStatus);
        var categoryId = createJson.GetProperty("data").GetProperty("categoryId").GetInt32();

        var (beforeStatus, beforeJson) = await _client.GetJsonAsync("/api/reference/categories", campus);
        Assert.Equal(HttpStatusCode.OK, beforeStatus);
        Assert.Contains(beforeJson.GetProperty("data").EnumerateArray(), c =>
            c.GetProperty("categoryId").GetInt32() == categoryId && c.GetProperty("name").GetString() == name);

        var (deactivateStatus, _) = await _client.PutJsonAsync(
            $"/api/admin/categories/{categoryId}", new { isActive = false }, admin);
        Assert.Equal(HttpStatusCode.OK, deactivateStatus);

        var (afterStatus, afterJson) = await _client.GetJsonAsync("/api/reference/categories", campus);
        Assert.Equal(HttpStatusCode.OK, afterStatus);
        Assert.DoesNotContain(afterJson.GetProperty("data").EnumerateArray(), c =>
            c.GetProperty("categoryId").GetInt32() == categoryId);

        var (locationsStatus, locationsJson) = await _client.GetJsonAsync("/api/reference/locations", campus);
        Assert.Equal(HttpStatusCode.OK, locationsStatus);
        Assert.Contains(locationsJson.GetProperty("data").EnumerateArray(), l =>
            l.GetProperty("name").GetString() == "Main Library");
    }

    [Fact]
    public async Task MissingDatesAndIds_Return400ValidationEnvelope()
    {
        var admin = await _client.LoginAdminAsync();
        var abebe = await _client.LoginAbebeAsync();
        var categoryId = await _client.GetCategoryIdAsync(admin);
        var locationId = await _client.GetLocationIdAsync(admin);

        // Missing dateFound on JSON create
        var (missingFoundDateStatus, missingFoundDateJson) = await _client.PostJsonAsync("/api/found-items", new
        {
            title = "No Date Found Item",
            categoryId,
            locationId,
            publicDescription = "Description without date."
        }, abebe);
        Assert.Equal(HttpStatusCode.BadRequest, missingFoundDateStatus);
        Assert.Equal("Validation failed.", missingFoundDateJson.GetProperty("message").GetString());

        // Missing/zero categoryId and locationId
        var (zeroCategoryStatus, _) = await _client.PostJsonAsync("/api/found-items", new
        {
            title = "Zero Category Item",
            categoryId = 0,
            locationId,
            publicDescription = "Description with invalid category.",
            dateFound = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-1)).ToString("yyyy-MM-dd")
        }, abebe);
        Assert.Equal(HttpStatusCode.BadRequest, zeroCategoryStatus);

        // Missing dateLost on multipart create
        var (missingLostDateStatus, missingLostDateJson) = await _client.PostMultipartAsync(
            "/api/lost-reports",
            new Dictionary<string, string>
            {
                ["title"] = "No Date Lost Report",
                ["categoryId"] = categoryId.ToString(),
                ["locationId"] = locationId.ToString(),
                ["description"] = "Description without date."
            },
            null,
            abebe);
        Assert.Equal(HttpStatusCode.BadRequest, missingLostDateStatus);
        Assert.Equal("Validation failed.", missingLostDateJson.GetProperty("message").GetString());

        // Missing categoryId on multipart create
        var (missingCategoryStatus, _) = await _client.PostMultipartAsync(
            "/api/lost-reports",
            new Dictionary<string, string>
            {
                ["title"] = "No Category Report",
                ["locationId"] = locationId.ToString(),
                ["dateLost"] = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-1)).ToString("yyyy-MM-dd"),
                ["description"] = "Description without category."
            },
            null,
            abebe);
        Assert.Equal(HttpStatusCode.BadRequest, missingCategoryStatus);

        // Missing dateLost on edit must not reset to 0001-01-01
        var (lostId, _) = await _client.CreateLostReportAsync(abebe, categoryId, locationId, "Edit Missing Date");
        var (missingEditDateStatus, _) = await _client.PutJsonAsync($"/api/lost-reports/{lostId}", new
        {
            title = "Edit Missing Date",
            categoryId,
            locationId,
            description = "Edit without dateLost must be rejected."
        }, abebe);
        Assert.Equal(HttpStatusCode.BadRequest, missingEditDateStatus);

        // Missing foundItemId / zero id on claim
        var (zeroClaimStatus, _) = await _client.PostJsonAsync("/api/claims", new
        {
            foundItemId = 0,
            proofDescription = "This proof description is long enough.",
            contactPhone = "+251911223344"
        }, abebe);
        Assert.Equal(HttpStatusCode.BadRequest, zeroClaimStatus);
    }

    [Fact]
    public async Task TokenRevalidation_DeactivationAndRoleChangeTakeEffectImmediately()
    {
        var admin = await _client.LoginAdminAsync();

        // Deactivation: old token stops working immediately
        var (userId, email, token) = await _client.RegisterAndLoginCampusAsync("Revoked User");
        var (beforeStatus, _) = await _client.GetJsonAsync("/api/my-activity", token);
        Assert.Equal(HttpStatusCode.OK, beforeStatus);

        var (deactivateStatus, _) = await _client.PatchJsonAsync(
            $"/api/admin/users/{userId}", new { isActive = false }, admin);
        Assert.Equal(HttpStatusCode.OK, deactivateStatus);

        var (afterStatus, afterJson) = await _client.GetJsonAsync("/api/my-activity", token);
        Assert.Equal(HttpStatusCode.Unauthorized, afterStatus);
        Assert.False(afterJson.GetProperty("success").GetBoolean());

        // Role change: old token loses officer access immediately without re-login
        var (_, rolesJson) = await _client.GetJsonAsync("/api/admin/roles", admin);
        var roles = rolesJson.GetProperty("data").EnumerateArray().ToList();
        var officerRoleId = roles.First(r => r.GetProperty("roleName").GetString() == "Lost & Found Officer")
            .GetProperty("roleId").GetInt32();
        var campusRoleId = roles.First(r => r.GetProperty("roleName").GetString() == "Campus User")
            .GetProperty("roleId").GetInt32();

        var officerEmail = $"demote.{Guid.NewGuid():N}@haramaya.edu.et";
        const string password = "Password123!";
        var (createStatus, createJson) = await _client.PostJsonAsync("/api/admin/users", new
        {
            fullName = "Temporary Officer",
            email = officerEmail,
            phoneNumber = "+251900333444",
            password,
            roleId = officerRoleId
        }, admin);
        Assert.Equal(HttpStatusCode.Created, createStatus);
        var officerUserId = createJson.GetProperty("data").GetProperty("userId").GetInt32();
        var officerToken = await _client.LoginAsync(officerEmail, password);

        var (officerBeforeStatus, _) = await _client.GetJsonAsync(
            "/api/officer/found-items/pending", officerToken);
        Assert.Equal(HttpStatusCode.OK, officerBeforeStatus);

        var (demoteStatus, _) = await _client.PatchJsonAsync(
            $"/api/admin/users/{officerUserId}", new { roleId = campusRoleId }, admin);
        Assert.Equal(HttpStatusCode.OK, demoteStatus);

        var (officerAfterStatus, _) = await _client.GetJsonAsync(
            "/api/officer/found-items/pending", officerToken);
        Assert.Equal(HttpStatusCode.Forbidden, officerAfterStatus);

        // Still an active Campus User, so non-officer endpoints continue to work
        var (activityStatus, _) = await _client.GetJsonAsync("/api/my-activity", officerToken);
        Assert.Equal(HttpStatusCode.OK, activityStatus);

        // Empty admin user PATCH is rejected instead of silently no-op
        var (emptyPatchStatus, _) = await _client.PatchJsonAsync(
            $"/api/admin/users/{officerUserId}", new { }, admin);
        Assert.Equal(HttpStatusCode.BadRequest, emptyPatchStatus);
    }

    [Fact]
    public async Task LostReportListAndDetail_OwnerOnly_WithPagination()
    {
        var admin = await _client.LoginAdminAsync();
        var abebe = await _client.LoginAbebeAsync();
        var chaltu = await _client.LoginChaltuAsync();
        var categoryId = await _client.GetCategoryIdAsync(admin);
        var locationId = await _client.GetLocationIdAsync(admin);

        var (lostId, referenceCode) = await _client.CreateLostReportAsync(
            abebe, categoryId, locationId, "Detail Endpoint Lost Report");

        var (detailStatus, detailJson) = await _client.GetJsonAsync($"/api/lost-reports/{lostId}", abebe);
        Assert.Equal(HttpStatusCode.OK, detailStatus);
        var detail = detailJson.GetProperty("data");
        Assert.Equal(referenceCode, detail.GetProperty("referenceCode").GetString());
        Assert.Equal("Electronics", detail.GetProperty("categoryName").GetString());
        Assert.Equal("Main Library", detail.GetProperty("locationName").GetString());
        Assert.Equal("Public description for the lost item.", detail.GetProperty("description").GetString());

        var (forbiddenStatus, _) = await _client.GetJsonAsync($"/api/lost-reports/{lostId}", chaltu);
        Assert.Equal(HttpStatusCode.Forbidden, forbiddenStatus);

        var (listStatus, listJson) = await _client.GetJsonAsync(
            "/api/lost-reports?status=Open&page=1&pageSize=10", abebe);
        Assert.Equal(HttpStatusCode.OK, listStatus);
        var listData = listJson.GetProperty("data");
        Assert.Contains(listData.GetProperty("items").EnumerateArray(), r =>
            r.GetProperty("lostReportId").GetInt32() == lostId);
        Assert.True(listData.TryGetProperty("totalPages", out _));
        Assert.Equal(10, listData.GetProperty("pageSize").GetInt32());

        var (invalidStatus, _) = await _client.GetJsonAsync("/api/lost-reports?status=Bogus", abebe);
        Assert.Equal(HttpStatusCode.BadRequest, invalidStatus);

        // Huge page number must not overflow or fail
        var (hugePageStatus, hugePageJson) = await _client.GetJsonAsync(
            "/api/lost-reports?page=2147483647&pageSize=100", abebe);
        Assert.Equal(HttpStatusCode.OK, hugePageStatus);
        Assert.Empty(hugePageJson.GetProperty("data").GetProperty("items").EnumerateArray());
    }

    [Fact]
    public async Task FoundItemDetail_UpdateWithdraw_AndOfficerInventory()
    {
        var admin = await _client.LoginAdminAsync();
        var officer = await _client.LoginOfficerAsync();
        var chaltu = await _client.LoginChaltuAsync();
        var categoryId = await _client.GetCategoryIdAsync(admin);
        var locationId = await _client.GetLocationIdAsync(admin);

        var (pendingId, _) = await _client.CreateFoundItemAsync(
            chaltu, categoryId, locationId, "Pending Detail Item", "Secret pending detail.");

        // Pending item is not exposed on the public detail endpoint
        var (pendingPublicStatus, _) = await _client.GetJsonAsync($"/api/found-items/{pendingId}", chaltu);
        Assert.Equal(HttpStatusCode.NotFound, pendingPublicStatus);

        // Reporter can edit pending report; response includes category/location names
        var (updateStatus, updateJson) = await _client.PutJsonAsync($"/api/found-items/{pendingId}", new
        {
            title = "Pending Detail Item Edited",
            categoryId,
            locationId,
            publicDescription = "Updated public description.",
            privateDetails = "Updated private detail.",
            dateFound = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-1)).ToString("yyyy-MM-dd")
        }, chaltu);
        Assert.Equal(HttpStatusCode.OK, updateStatus);
        Assert.Equal("Pending Detail Item Edited", updateJson.GetProperty("data").GetProperty("title").GetString());
        Assert.Equal("Electronics", updateJson.GetProperty("data").GetProperty("categoryName").GetString());
        Assert.False(updateJson.GetProperty("data").TryGetProperty("privateDetails", out _));

        // Officer inventory and detail include officer-only fields
        var (inventoryStatus, inventoryJson) = await _client.GetJsonAsync(
            "/api/officer/found-items?status=Pending%20Verification&page=1&pageSize=5", officer);
        Assert.Equal(HttpStatusCode.OK, inventoryStatus);
        Assert.Contains(inventoryJson.GetProperty("data").GetProperty("items").EnumerateArray(), i =>
            i.GetProperty("foundItemId").GetInt32() == pendingId &&
            i.GetProperty("privateDetails").GetString() == "Updated private detail.");

        var (officerDetailStatus, officerDetailJson) = await _client.GetJsonAsync(
            $"/api/officer/found-items/{pendingId}", officer);
        Assert.Equal(HttpStatusCode.OK, officerDetailStatus);
        Assert.Equal("Updated private detail.",
            officerDetailJson.GetProperty("data").GetProperty("privateDetails").GetString());

        var (badInventoryStatus, _) = await _client.GetJsonAsync(
            "/api/officer/found-items?status=NotAStatus", officer);
        Assert.Equal(HttpStatusCode.BadRequest, badInventoryStatus);

        // Reporter withdraws pending report
        var (withdrawStatus, _) = await _client.DeleteJsonAsync($"/api/found-items/{pendingId}", chaltu);
        Assert.Equal(HttpStatusCode.OK, withdrawStatus);
        var (afterWithdrawStatus, _) = await _client.GetJsonAsync(
            $"/api/officer/found-items/{pendingId}", officer);
        Assert.Equal(HttpStatusCode.NotFound, afterWithdrawStatus);

        // Available item is visible publicly without privateDetails
        var (availableId, _) = await _client.CreateFoundItemAsync(
            chaltu, categoryId, locationId, "Available Detail Item", "Private available detail.");
        await _client.VerifyFoundItemAsync(officer, availableId, "BIN-DETAIL");
        var (publicStatus, publicJson) = await _client.GetJsonAsync(
            $"/api/found-items/{availableId}", chaltu);
        Assert.Equal(HttpStatusCode.OK, publicStatus);
        Assert.Equal("Available Detail Item", publicJson.GetProperty("data").GetProperty("title").GetString());
        Assert.DoesNotContain("privateDetails", publicJson.GetRawText());
    }

    [Fact]
    public async Task MatchedItemClaim_IsReservedForLostReportOwner_AndPhoneIsValidated()
    {
        var admin = await _client.LoginAdminAsync();
        var officer = await _client.LoginOfficerAsync();
        var abebe = await _client.LoginAbebeAsync();
        var chaltu = await _client.LoginChaltuAsync();
        var categoryId = await _client.GetCategoryIdAsync(admin);
        var locationId = await _client.GetLocationIdAsync(admin);

        var (lostId, _) = await _client.CreateLostReportAsync(abebe, categoryId, locationId, "Reserved Lost Item");
        var (foundId, _) = await _client.CreateFoundItemAsync(chaltu, categoryId, locationId, "Reserved Found Item");
        await _client.VerifyFoundItemAsync(officer, foundId, "BIN-RESERVED");

        var (matchStatus, _) = await _client.PostJsonAsync(
            "/api/officer/matches", new { lostReportId = lostId, foundItemId = foundId }, officer);
        Assert.Equal(HttpStatusCode.Created, matchStatus);

        // Another campus user cannot claim the matched item even though it is still Available
        var (_, _, otherUser) = await _client.RegisterAndLoginCampusAsync("Unrelated Claimant");
        var (reservedStatus, reservedJson) = await _client.PostJsonAsync("/api/claims", new
        {
            foundItemId = foundId,
            proofDescription = "I am not the owner of the matched lost report.",
            contactPhone = "+251911223344"
        }, otherUser);
        Assert.Equal(HttpStatusCode.Conflict, reservedStatus);
        Assert.Equal("This found item is reserved for the reporter of its matched lost report.",
            reservedJson.GetProperty("message").GetString());

        // Invalid phone format is rejected
        var (badPhoneStatus, _) = await _client.PostJsonAsync("/api/claims", new
        {
            foundItemId = foundId,
            proofDescription = "Phone number is not a valid phone format.",
            contactPhone = "abc"
        }, abebe);
        Assert.Equal(HttpStatusCode.BadRequest, badPhoneStatus);

        // Lost report owner can claim the reserved item
        var (ownerClaimStatus, _) = await _client.PostJsonAsync("/api/claims", new
        {
            foundItemId = foundId,
            proofDescription = "This is my lost item and I have the original receipt.",
            contactPhone = "+251911223344"
        }, abebe);
        Assert.Equal(HttpStatusCode.Created, ownerClaimStatus);
    }

    [Fact]
    public async Task SuggestedMatches_RequireUnmatchedAvailableItem_AndUploadSignatureIsValidated()
    {
        var admin = await _client.LoginAdminAsync();
        var officer = await _client.LoginOfficerAsync();
        var chaltu = await _client.LoginChaltuAsync();
        var categoryId = await _client.GetCategoryIdAsync(admin);
        var locationId = await _client.GetLocationIdAsync(admin);

        var (pendingId, _) = await _client.CreateFoundItemAsync(
            chaltu, categoryId, locationId, "Pending Suggestion Item");
        var (pendingSuggestStatus, _) = await _client.GetJsonAsync(
            $"/api/officer/found-items/{pendingId}/suggested-matches", officer);
        Assert.Equal(HttpStatusCode.Conflict, pendingSuggestStatus);

        await _client.VerifyFoundItemAsync(officer, pendingId, "BIN-SUGGEST");
        var (availableSuggestStatus, _) = await _client.GetJsonAsync(
            $"/api/officer/found-items/{pendingId}/suggested-matches", officer);
        Assert.Equal(HttpStatusCode.OK, availableSuggestStatus);

        // Spoofed image bytes with an image/png content type are rejected
        var (spoofStatus, spoofJson) = await _client.PostMultipartAsync(
            "/api/lost-reports",
            new Dictionary<string, string>
            {
                ["title"] = "Spoofed Photo Report",
                ["categoryId"] = categoryId.ToString(),
                ["locationId"] = locationId.ToString(),
                ["dateLost"] = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-1)).ToString("yyyy-MM-dd"),
                ["description"] = "Photo bytes are not a real PNG image."
            },
            ("photo", "fake.png", "image/png", "not-a-png-file"u8.ToArray()),
            chaltu);
        Assert.Equal(HttpStatusCode.BadRequest, spoofStatus);
        Assert.Equal("File content does not match a valid JPEG or PNG image.",
            spoofJson.GetProperty("message").GetString());
    }

    [Fact]
    public async Task ProfileAndPassword_EndpointsWorkWithValidation()
    {
        var (userId, email, token) = await _client.RegisterAndLoginCampusAsync("Profile User");

        var (meStatus, meJson) = await _client.GetJsonAsync("/api/auth/me", token);
        Assert.Equal(HttpStatusCode.OK, meStatus);
        var me = meJson.GetProperty("data");
        Assert.Equal(userId, me.GetProperty("userId").GetInt32());
        Assert.Equal(email, me.GetProperty("email").GetString());
        Assert.Equal("Campus User", me.GetProperty("roleName").GetString());
        Assert.DoesNotContain("passwordHash", meJson.GetRawText());

        var (emptyPatchStatus, emptyPatchJson) = await _client.PatchJsonAsync(
            "/api/auth/me", new { }, token);
        Assert.Equal(HttpStatusCode.BadRequest, emptyPatchStatus);
        Assert.Equal("Provide at least one field to update.",
            emptyPatchJson.GetProperty("message").GetString());

        var (patchStatus, patchJson) = await _client.PatchJsonAsync(
            "/api/auth/me", new { fullName = "Profile User Updated", phoneNumber = "+251900123456" }, token);
        Assert.Equal(HttpStatusCode.OK, patchStatus);
        Assert.Equal("Profile User Updated", patchJson.GetProperty("data").GetProperty("fullName").GetString());
        Assert.Equal("+251900123456", patchJson.GetProperty("data").GetProperty("phoneNumber").GetString());

        var (badPhoneStatus, _) = await _client.PatchJsonAsync(
            "/api/auth/me", new { phoneNumber = "abc" }, token);
        Assert.Equal(HttpStatusCode.BadRequest, badPhoneStatus);

        var (wrongCurrentStatus, wrongCurrentJson) = await _client.PostJsonAsync(
            "/api/auth/change-password",
            new { currentPassword = "NotMyPassword1!", newPassword = "NewPassword123!" }, token);
        Assert.Equal(HttpStatusCode.BadRequest, wrongCurrentStatus);
        Assert.Equal("Current password is incorrect.", wrongCurrentJson.GetProperty("message").GetString());

        var (samePasswordStatus, samePasswordJson) = await _client.PostJsonAsync(
            "/api/auth/change-password",
            new { currentPassword = "Password123!", newPassword = "Password123!" }, token);
        Assert.Equal(HttpStatusCode.BadRequest, samePasswordStatus);
        Assert.Equal("New password must be different from the current password.",
            samePasswordJson.GetProperty("message").GetString());

        var (tooLongStatus, _) = await _client.PostJsonAsync(
            "/api/auth/change-password",
            new { currentPassword = "Password123!", newPassword = new string('A', 73) }, token);
        Assert.Equal(HttpStatusCode.BadRequest, tooLongStatus);

        var (changeStatus, _) = await _client.PostJsonAsync(
            "/api/auth/change-password",
            new { currentPassword = "Password123!", newPassword = "NewPassword123!" }, token);
        Assert.Equal(HttpStatusCode.OK, changeStatus);

        var (oldLoginStatus, _) = await _client.PostJsonAsync(
            "/api/auth/login", new { email, password = "Password123!" });
        Assert.Equal(HttpStatusCode.Unauthorized, oldLoginStatus);
        var newToken = await _client.LoginAsync(email, "NewPassword123!");
        Assert.False(string.IsNullOrWhiteSpace(newToken));
    }

    [Fact]
    public async Task AdminUsers_CreateFilterRolesAndResetPassword()
    {
        var admin = await _client.LoginAdminAsync();

        var (rolesStatus, rolesJson) = await _client.GetJsonAsync("/api/admin/roles", admin);
        Assert.Equal(HttpStatusCode.OK, rolesStatus);
        var roles = rolesJson.GetProperty("data").EnumerateArray().ToList();
        Assert.Contains(roles, r => r.GetProperty("roleName").GetString() == "Lost & Found Officer");
        var officerRoleId = roles.First(r => r.GetProperty("roleName").GetString() == "Lost & Found Officer")
            .GetProperty("roleId").GetInt32();

        var email = $"created.officer.{Guid.NewGuid():N}@haramaya.edu.et";
        const string initialPassword = "InitialPass123!";
        var (createStatus, createJson) = await _client.PostJsonAsync("/api/admin/users", new
        {
            fullName = "Created Officer",
            email,
            phoneNumber = "+251900444555",
            password = initialPassword,
            roleId = officerRoleId
        }, admin);
        Assert.Equal(HttpStatusCode.Created, createStatus);
        var created = createJson.GetProperty("data");
        var createdId = created.GetProperty("userId").GetInt32();
        Assert.Equal("Lost & Found Officer", created.GetProperty("roleName").GetString());
        Assert.True(created.GetProperty("isActive").GetBoolean());
        Assert.DoesNotContain("passwordHash", createJson.GetRawText());

        var (duplicateStatus, _) = await _client.PostJsonAsync("/api/admin/users", new
        {
            fullName = "Duplicate Officer",
            email,
            phoneNumber = "+251900444555",
            password = initialPassword,
            roleId = officerRoleId
        }, admin);
        Assert.Equal(HttpStatusCode.Conflict, duplicateStatus);

        var (badRoleStatus, _) = await _client.PostJsonAsync("/api/admin/users", new
        {
            fullName = "Bad Role User",
            email = $"badrole.{Guid.NewGuid():N}@haramaya.edu.et",
            phoneNumber = "+251900444555",
            password = initialPassword,
            roleId = 9999
        }, admin);
        Assert.Equal(HttpStatusCode.BadRequest, badRoleStatus);

        var (filteredStatus, filteredJson) = await _client.GetJsonAsync(
            $"/api/admin/users?search=Created%20Officer&roleId={officerRoleId}&isActive=true", admin);
        Assert.Equal(HttpStatusCode.OK, filteredStatus);
        Assert.Contains(filteredJson.GetProperty("data").EnumerateArray(), u =>
            u.GetProperty("userId").GetInt32() == createdId);

        var token = await _client.LoginAsync(email, initialPassword);
        var (resetStatus, _) = await _client.PostJsonAsync(
            $"/api/admin/users/{createdId}/reset-password",
            new { newPassword = "ResetPass123!" }, admin);
        Assert.Equal(HttpStatusCode.OK, resetStatus);

        var (oldLoginStatus, _) = await _client.PostJsonAsync(
            "/api/auth/login", new { email, password = initialPassword });
        Assert.Equal(HttpStatusCode.Unauthorized, oldLoginStatus);
        Assert.False(string.IsNullOrWhiteSpace(await _client.LoginAsync(email, "ResetPass123!")));
        Assert.False(string.IsNullOrWhiteSpace(token));
    }

    [Fact]
    public async Task ClaimWithdraw_OnlyOwnPendingClaim_AndResubmitAllowed()
    {
        var admin = await _client.LoginAdminAsync();
        var officer = await _client.LoginOfficerAsync();
        var chaltu = await _client.LoginChaltuAsync();
        var categoryId = await _client.GetCategoryIdAsync(admin);
        var locationId = await _client.GetLocationIdAsync(admin);

        var (foundId, _) = await _client.CreateFoundItemAsync(
            chaltu, categoryId, locationId, "Claim Withdraw Item");
        await _client.VerifyFoundItemAsync(officer, foundId, "BIN-WITHDRAW");

        var (_, _, claimant) = await _client.RegisterAndLoginCampusAsync("Claim Withdrawer");
        var (_, _, otherUser) = await _client.RegisterAndLoginCampusAsync("Other Campus User");

        var (claimStatus, claimJson) = await _client.PostJsonAsync("/api/claims", new
        {
            foundItemId = foundId,
            proofDescription = "Proof details for withdraw test are long enough.",
            contactPhone = "+251911223344"
        }, claimant);
        Assert.Equal(HttpStatusCode.Created, claimStatus);
        var claimId = claimJson.GetProperty("data").GetProperty("claimId").GetInt32();

        var (forbiddenStatus, _) = await _client.DeleteJsonAsync($"/api/claims/{claimId}", otherUser);
        Assert.Equal(HttpStatusCode.Forbidden, forbiddenStatus);

        var (withdrawStatus, withdrawJson) = await _client.DeleteJsonAsync($"/api/claims/{claimId}", claimant);
        Assert.Equal(HttpStatusCode.OK, withdrawStatus);
        Assert.Equal("Claim withdrawn successfully.", withdrawJson.GetProperty("message").GetString());
        Assert.Equal(claimId, withdrawJson.GetProperty("data").GetProperty("claimId").GetInt32());

        var (_, activityJson) = await _client.GetJsonAsync("/api/my-activity", claimant);
        Assert.DoesNotContain(activityJson.GetProperty("data").GetProperty("claims").EnumerateArray(),
            c => c.GetProperty("claimId").GetInt32() == claimId);

        // Claimant can submit again after withdrawing because no active claim remains
        var (resubmitStatus, resubmitJson) = await _client.PostJsonAsync("/api/claims", new
        {
            foundItemId = foundId,
            proofDescription = "Resubmitted proof details are long enough.",
            contactPhone = "+251911223344"
        }, claimant);
        Assert.Equal(HttpStatusCode.Created, resubmitStatus);

        // Approved claim cannot be withdrawn
        var resubmittedId = resubmitJson.GetProperty("data").GetProperty("claimId").GetInt32();
        var (approveStatus, _) = await _client.PatchJsonAsync(
            $"/api/officer/claims/{resubmittedId}/approve", null, officer);
        Assert.Equal(HttpStatusCode.OK, approveStatus);
        var (approvedWithdrawStatus, approvedWithdrawJson) = await _client.DeleteJsonAsync(
            $"/api/claims/{resubmittedId}", claimant);
        Assert.Equal(HttpStatusCode.Conflict, approvedWithdrawStatus);
        Assert.Equal("Only pending claims can be withdrawn.",
            approvedWithdrawJson.GetProperty("message").GetString());
    }

    [Fact]
    public async Task Swagger_ExposesNewEndpointsAndAccessDescriptions()
    {
        var (status, json) = await _client.GetJsonAsync("/swagger/v1/swagger.json");
        Assert.Equal(HttpStatusCode.OK, status);

        var paths = json.GetProperty("paths");
        foreach (var path in new[]
        {
            "/api/reference/categories",
            "/api/reference/locations",
            "/api/lost-reports",
            "/api/lost-reports/{id}",
            "/api/found-items/{id}",
            "/api/officer/found-items",
            "/api/officer/found-items/{id}",
            "/api/officer/matches",
            "/api/officer/matches/{id}",
            "/api/officer/claims/approved",
            "/api/officer/handovers",
            "/api/officer/handovers/{id}",
            "/api/auth/me",
            "/api/auth/change-password",
            "/api/claims/{id}",
            "/api/admin/roles",
            "/api/admin/users/{id}/reset-password"
        })
        {
            Assert.True(paths.TryGetProperty(path, out _), $"Swagger is missing path {path}");
        }

        var referenceGet = paths.GetProperty("/api/reference/categories").GetProperty("get");
        Assert.Contains("**Access:**", referenceGet.GetProperty("description").GetString());
        Assert.True(referenceGet.GetProperty("responses").TryGetProperty("200", out _));
    }
}
