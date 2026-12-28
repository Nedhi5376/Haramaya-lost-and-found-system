using System.Net;
using System.Text.Json;
using Xunit;

namespace LostAndFound.Tests;

public class AuthTests : IClassFixture<ApiFactory>
{
    private readonly HttpClient _client;

    public AuthTests(ApiFactory factory) => _client = factory.CreateClient();

    [Fact]
    public async Task Register_NewUser_Returns201WithCampusUserRole()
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
    }

    [Fact]
    public async Task Register_DuplicateEmail_Returns409()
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
    public async Task Register_InvalidPayload_Returns400EnvelopeWithErrors()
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
        Assert.Equal(JsonValueKind.Object, json.GetProperty("errors").ValueKind);
    }

    [Fact]
    public async Task Login_WrongPassword_Returns401Envelope()
    {
        var (status, json) = await _client.PostJsonAsync("/api/auth/login", new
        {
            email = TestHelpers.AbebeEmail,
            password = "WrongPassword!"
        });

        Assert.Equal(HttpStatusCode.Unauthorized, status);
        Assert.False(json.GetProperty("success").GetBoolean());
        Assert.Equal("Invalid email or password.", json.GetProperty("message").GetString());
    }

    [Fact]
    public async Task Login_DemoAccounts_ReturnTokensForEachRole()
    {
        var admin = await _client.LoginAdminAsync();
        var officer = await _client.LoginOfficerAsync();
        var campus = await _client.LoginAbebeAsync();

        Assert.False(string.IsNullOrWhiteSpace(admin));
        Assert.False(string.IsNullOrWhiteSpace(officer));
        Assert.False(string.IsNullOrWhiteSpace(campus));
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
    public async Task ProtectedRoute_WrongRole_Returns403Envelope()
    {
        var campusToken = await _client.LoginAbebeAsync();
        var (status, json) = await _client.GetJsonAsync("/api/officer/found-items/pending", campusToken);

        Assert.Equal(HttpStatusCode.Forbidden, status);
        Assert.False(json.GetProperty("success").GetBoolean());
        Assert.Equal(
            "You do not have permission to access this resource.",
            json.GetProperty("message").GetString());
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
