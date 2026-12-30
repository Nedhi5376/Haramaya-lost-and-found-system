using System.Net;
using System.Text.Json;
using Xunit;

namespace LostAndFound.Tests;

public class AuthTests : IClassFixture<ApiFactory>
{
    private readonly HttpClient _client;

    public AuthTests(ApiFactory factory) => _client = factory.CreateClient();

    [Fact]
    public async Task US01_AC1_ValidRegistrationCreatesCampusAccountAndKeepsPasswordOutOfResponse()
    {
        var email = $"new.{Guid.NewGuid():N}@haramaya.edu.et";
        var (status, json) = await _client.PostJsonAsync("/api/auth/register", new
        {
            fullName = "New Campus User",
            email,
            phoneNumber = "+251900111222",
            password = "Password123!"
        });

        Assert.Equal(HttpStatusCode.Created, status);
        Assert.True(json.GetProperty("success").GetBoolean());
        var data = json.GetProperty("data");
        Assert.Equal(email, data.GetProperty("email").GetString());
        Assert.Equal("Campus User", data.GetProperty("roleName").GetString());
        Assert.False(data.TryGetProperty("passwordHash", out _));
        Assert.DoesNotContain("Password123!", json.GetRawText());
    }

    [Fact]
    public async Task US01_AC2_RegisteredEmailIsRejectedWithSpecifiedMessage()
    {
        var email = $"dup.{Guid.NewGuid():N}@haramaya.edu.et";
        var body = new
        {
            fullName = "Duplicate User",
            email,
            phoneNumber = "+251900111222",
            password = "Password123!"
        };
        var first = await _client.PostJsonAsync("/api/auth/register", body);
        Assert.Equal(HttpStatusCode.Created, first.Status);

        var second = await _client.PostJsonAsync("/api/auth/register", body);
        Assert.Equal(HttpStatusCode.Conflict, second.Status);
        Assert.False(second.Json.GetProperty("success").GetBoolean());
        Assert.Equal("Email is already registered.", second.Json.GetProperty("message").GetString());
    }

    [Fact]
    public async Task US01_AC3_MissingAndInvalidFieldsReturnFieldSpecificValidationErrors()
    {
        var (status, json) = await _client.PostJsonAsync("/api/auth/register", new
        {
            fullName = "",
            email = "not-an-email",
            phoneNumber = "",
            password = "short"
        });

        Assert.Equal(HttpStatusCode.BadRequest, status);
        Assert.False(json.GetProperty("success").GetBoolean());
        var errors = json.GetProperty("errors");
        Assert.Equal(JsonValueKind.Object, errors.ValueKind);
        var fieldNames = errors.EnumerateObject().Select(property => property.Name.ToLowerInvariant()).ToHashSet();
        Assert.Contains("fullname", fieldNames);
        Assert.Contains("email", fieldNames);
        Assert.Contains("phonenumber", fieldNames);
        Assert.Contains("password", fieldNames);
    }

    [Fact]
    public async Task US02_AC2_WrongPasswordAndInactiveAccountReturnGenericUnauthorizedResponse()
    {
        var (status, json) = await _client.PostJsonAsync("/api/auth/login", new
        {
            email = TestHelpers.AbebeEmail,
            password = "WrongPassword!"
        });

        Assert.Equal(HttpStatusCode.Unauthorized, status);
        Assert.False(json.GetProperty("success").GetBoolean());
        Assert.Equal("Invalid email or password.", json.GetProperty("message").GetString());
        Assert.DoesNotContain("PasswordHash", json.GetRawText());
        Assert.DoesNotContain("stackTrace", json.GetRawText(), StringComparison.OrdinalIgnoreCase);

        var email = $"inactive.{Guid.NewGuid():N}@haramaya.edu.et";
        var (registerStatus, registerJson) = await _client.PostJsonAsync("/api/auth/register", new
        {
            fullName = "Inactive Account",
            email,
            phoneNumber = "+251900111222",
            password = "Password123!"
        });
        Assert.Equal(HttpStatusCode.Created, registerStatus);

        var admin = await _client.LoginAdminAsync();
        var userId = registerJson.GetProperty("data").GetProperty("userId").GetInt32();
        var (deactivateStatus, _) = await _client.PatchJsonAsync(
            $"/api/admin/users/{userId}", new { isActive = false }, admin);
        Assert.Equal(HttpStatusCode.OK, deactivateStatus);

        var (inactiveLoginStatus, inactiveLoginJson) = await _client.PostJsonAsync("/api/auth/login", new
        {
            email,
            password = "Password123!"
        });
        Assert.Equal(HttpStatusCode.Unauthorized, inactiveLoginStatus);
        Assert.Equal("Invalid email or password.", inactiveLoginJson.GetProperty("message").GetString());
        Assert.DoesNotContain("inactive", inactiveLoginJson.GetProperty("message").GetString()!, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task US02_AC1_ActiveUsersLoginAndReceiveTheirCurrentRole()
    {
        var accounts = new[]
        {
            (TestHelpers.AbebeEmail, TestHelpers.DemoPassword, "Campus User"),
            (TestHelpers.OfficerEmail, TestHelpers.DemoPassword, "Lost & Found Officer"),
            (TestHelpers.AdminEmail, TestHelpers.AdminPassword, "System Administrator")
        };

        foreach (var (email, password, expectedRole) in accounts)
        {
            var (status, json) = await _client.PostJsonAsync("/api/auth/login", new { email, password });
            Assert.Equal(HttpStatusCode.OK, status);
            var data = json.GetProperty("data");
            Assert.False(string.IsNullOrWhiteSpace(data.GetProperty("token").GetString()));
            Assert.Equal(expectedRole, data.GetProperty("user").GetProperty("roleName").GetString());
            Assert.DoesNotContain("passwordHash", json.GetRawText());
        }
    }

    [Fact]
    public async Task ProtectedRoute_WithoutToken_Returns401Envelope()
    {
        var (status, json) = await _client.GetJsonAsync("/api/my-activity");

        Assert.Equal(HttpStatusCode.Unauthorized, status);
        Assert.False(json.GetProperty("success").GetBoolean());
        Assert.Equal(
            "Authentication is required, or the token is invalid or expired.",
            json.GetProperty("message").GetString());
    }

    [Fact]
    public async Task US02_AC3_EachRoleIsDeniedOfficerAndAdministratorRoutesOutsideItsRole()
    {
        var campusToken = await _client.LoginAbebeAsync();
        var officerToken = await _client.LoginOfficerAsync();
        var adminToken = await _client.LoginAdminAsync();

        var checks = new[]
        {
            (campusToken, "/api/officer/found-items/pending"),
            (campusToken, "/api/admin/categories"),
            (officerToken, "/api/admin/categories"),
            (adminToken, "/api/officer/found-items/pending")
        };

        foreach (var (token, route) in checks)
        {
            var (status, json) = await _client.GetJsonAsync(route, token);

            Assert.Equal(HttpStatusCode.Forbidden, status);
            Assert.False(json.GetProperty("success").GetBoolean());
            Assert.Equal(
                "You do not have permission to access this resource.",
                json.GetProperty("message").GetString());
        }
    }

    [Fact]
    public async Task UnknownRoute_Returns404Envelope()
    {
        var (status, json) = await _client.GetJsonAsync("/api/does-not-exist");

        Assert.Equal(HttpStatusCode.NotFound, status);
        Assert.False(json.GetProperty("success").GetBoolean());
        Assert.Equal("Resource not found.", json.GetProperty("message").GetString());
    }

    [Fact]
    public async Task WrongHttpMethod_Returns405Envelope()
    {
        var (status, json) = await _client.DeleteJsonAsync("/api/auth/login");

        Assert.Equal(HttpStatusCode.MethodNotAllowed, status);
        Assert.False(json.GetProperty("success").GetBoolean());
        Assert.Equal("Method not allowed.", json.GetProperty("message").GetString());
    }
}
