using System.Net;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Xunit;

namespace LostAndFound.Tests;

internal static class TestHelpers
{
    public const string AdminEmail = "admin@haramaya.edu.et";
    public const string AdminPassword = "ChangeMe@123";
    public const string OfficerEmail = "officer@haramaya.edu.et";
    public const string DemoPassword = "Demo@123";
    public const string AbebeEmail = "abebe.demo@haramaya.edu.et";
    public const string ChaltuEmail = "chaltu.demo@haramaya.edu.et";

    public static async Task<string> LoginAsync(this HttpClient client, string email, string password)
    {
        var (status, json) = await client.PostJsonAsync("/api/auth/login", new { email, password });
        Assert.Equal(HttpStatusCode.OK, status);
        return json.GetProperty("data").GetProperty("token").GetString()!;
    }

    public static Task<string> LoginAdminAsync(this HttpClient client)
        => client.LoginAsync(AdminEmail, AdminPassword);

    public static Task<string> LoginOfficerAsync(this HttpClient client)
        => client.LoginAsync(OfficerEmail, DemoPassword);

    public static Task<string> LoginAbebeAsync(this HttpClient client)
        => client.LoginAsync(AbebeEmail, DemoPassword);

    public static Task<string> LoginChaltuAsync(this HttpClient client)
        => client.LoginAsync(ChaltuEmail, DemoPassword);

    public static async Task<(int UserId, string Email, string Token)> RegisterAndLoginCampusAsync(
        this HttpClient client, string fullName = "Extra Campus User")
    {
        var email = $"extra.{Guid.NewGuid():N}@haramaya.edu.et";
        const string password = "Password123!";
        var (status, json) = await client.PostJsonAsync("/api/auth/register", new
        {
            fullName,
            email,
            phoneNumber = "+251900777888",
            password
        });
        Assert.Equal(HttpStatusCode.Created, status);
        var userId = json.GetProperty("data").GetProperty("userId").GetInt32();
        var token = await client.LoginAsync(email, password);
        return (userId, email, token);
    }

    public static Task<(HttpStatusCode Status, JsonElement Json)> GetJsonAsync(
        this HttpClient client, string url, string? token = null)
        => client.SendJsonAsync(HttpMethod.Get, url, null, token);

    public static Task<(HttpStatusCode Status, JsonElement Json)> PostJsonAsync(
        this HttpClient client, string url, object? body, string? token = null)
        => client.SendJsonAsync(HttpMethod.Post, url, body, token);

    public static Task<(HttpStatusCode Status, JsonElement Json)> PutJsonAsync(
        this HttpClient client, string url, object? body, string? token = null)
        => client.SendJsonAsync(HttpMethod.Put, url, body, token);

    public static Task<(HttpStatusCode Status, JsonElement Json)> PatchJsonAsync(
        this HttpClient client, string url, object? body = null, string? token = null)
        => client.SendJsonAsync(HttpMethod.Patch, url, body, token);

    public static Task<(HttpStatusCode Status, JsonElement Json)> DeleteJsonAsync(
        this HttpClient client, string url, string? token = null)
        => client.SendJsonAsync(HttpMethod.Delete, url, null, token);

    public static async Task<(HttpStatusCode Status, JsonElement Json)> SendJsonAsync(
        this HttpClient client, HttpMethod method, string url, object? body, string? token)
    {
        using var request = new HttpRequestMessage(method, url);
        if (token is not null)
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        if (body is not null)
            request.Content = new StringContent(JsonSerializer.Serialize(body), Encoding.UTF8, "application/json");

        using var response = await client.SendAsync(request);
        return (response.StatusCode, await ReadJsonAsync(response));
    }

    public static async Task<(HttpStatusCode Status, JsonElement Json)> PostMultipartAsync(
        this HttpClient client,
        string url,
        Dictionary<string, string> fields,
        (string FieldName, string FileName, string ContentType, byte[] Bytes)? file,
        string? token = null)
    {
        using var content = new MultipartFormDataContent();
        foreach (var field in fields)
            content.Add(new StringContent(field.Value), field.Key);
        if (file is not null)
        {
            var fileContent = new ByteArrayContent(file.Value.Bytes);
            fileContent.Headers.ContentType = new MediaTypeHeaderValue(file.Value.ContentType);
            content.Add(fileContent, file.Value.FieldName, file.Value.FileName);
        }

        using var request = new HttpRequestMessage(HttpMethod.Post, url) { Content = content };
        if (token is not null)
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

        using var response = await client.SendAsync(request);
        return (response.StatusCode, await ReadJsonAsync(response));
    }

    private static async Task<JsonElement> ReadJsonAsync(HttpResponseMessage response)
    {
        var raw = await response.Content.ReadAsStringAsync();
        if (string.IsNullOrWhiteSpace(raw))
            return default;
        using var doc = JsonDocument.Parse(raw);
        return doc.RootElement.Clone();
    }

    public static async Task<int> GetCategoryIdAsync(
        this HttpClient client, string adminToken, string name = "Electronics")
    {
        var (status, json) = await client.GetJsonAsync("/api/admin/categories", adminToken);
        Assert.Equal(HttpStatusCode.OK, status);
        return json.GetProperty("data").EnumerateArray()
            .First(c => c.GetProperty("name").GetString() == name)
            .GetProperty("categoryId").GetInt32();
    }

    public static async Task<int> GetLocationIdAsync(
        this HttpClient client, string adminToken, string name = "Main Library")
    {
        var (status, json) = await client.GetJsonAsync("/api/admin/locations", adminToken);
        Assert.Equal(HttpStatusCode.OK, status);
        return json.GetProperty("data").EnumerateArray()
            .First(l => l.GetProperty("name").GetString() == name)
            .GetProperty("locationId").GetInt32();
    }

    public static async Task<(int FoundItemId, string ReferenceCode)> CreateFoundItemAsync(
        this HttpClient client,
        string token,
        int categoryId,
        int locationId,
        string title = "Test Found Item",
        string? privateDetails = "Private identifying detail.")
    {
        var (status, json) = await client.PostJsonAsync("/api/found-items", new
        {
            title,
            categoryId,
            locationId,
            dateFound = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-1)).ToString("yyyy-MM-dd"),
            publicDescription = "Public description for the found item.",
            privateDetails
        }, token);
        Assert.Equal(HttpStatusCode.Created, status);
        return (json.GetProperty("data").GetProperty("foundItemId").GetInt32(),
                json.GetProperty("data").GetProperty("referenceCode").GetString()!);
    }

    public static async Task<int> VerifyFoundItemAsync(
        this HttpClient client, string officerToken, int foundItemId, string binCode = "BIN-T1")
    {
        var (status, json) = await client.PatchJsonAsync(
            $"/api/officer/found-items/{foundItemId}/verify", new { storageBinCode = binCode }, officerToken);
        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Equal("Available", json.GetProperty("data").GetProperty("status").GetString());
        return foundItemId;
    }

    public static async Task<(int LostReportId, string ReferenceCode)> CreateLostReportAsync(
        this HttpClient client,
        string token,
        int categoryId,
        int locationId,
        string title = "Test Lost Item",
        string? dateLost = null)
    {
        var fields = new Dictionary<string, string>
        {
            ["title"] = title,
            ["categoryId"] = categoryId.ToString(),
            ["locationId"] = locationId.ToString(),
            ["dateLost"] = dateLost ?? DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-1)).ToString("yyyy-MM-dd"),
            ["description"] = "Public description for the lost item."
        };
        var (status, json) = await client.PostMultipartAsync("/api/lost-reports", fields, null, token);
        Assert.Equal(HttpStatusCode.Created, status);
        return (json.GetProperty("data").GetProperty("lostReportId").GetInt32(),
                json.GetProperty("data").GetProperty("referenceCode").GetString()!);
    }
}
