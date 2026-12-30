using LostAndFound.Api.Data;
using LostAndFound.Api.DTOs.Admin;
using LostAndFound.Api.DTOs.Audit;
using LostAndFound.Api.DTOs.Auth;
using LostAndFound.Api.DTOs.Claims;
using LostAndFound.Api.DTOs.FoundItems;
using LostAndFound.Api.DTOs.Officer;
using LostAndFound.Api.DTOs.Reporting;
using LostAndFound.Api.Helpers;
using LostAndFound.Api.Models;
using LostAndFound.Api.Services;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.FileProviders;
using Microsoft.AspNetCore.Hosting;
using Xunit;

namespace LostAndFound.Tests;

/// <summary>
/// Focused service-layer tests. Each test gets a fresh SQLite in-memory database and
/// invokes the module service directly, without booting HTTP middleware or the host.
/// </summary>
public class ServiceModuleTests
{
    [Fact]
    public async Task AuthService_RegistersAndLogsIn()
    {
        await using var test = await ServiceTestContext.CreateAsync();
        var service = new AuthService(test.Db, new JwtTokenHelper(test.Configuration));

        var user = await service.RegisterAsync(new RegisterRequest
        {
            FullName = "New Person",
            Email = "new.person@example.test",
            PhoneNumber = "+251900123456",
            Password = "Password123!"
        });
        var login = await service.LoginAsync(new LoginRequest
        {
            Email = "new.person@example.test",
            Password = "Password123!"
        });
        var storedUser = await test.Db.Users.SingleAsync(candidate => candidate.UserId == user.UserId);

        Assert.Equal("Campus User", user.RoleName);
        Assert.False(string.IsNullOrWhiteSpace(login.Token));
        Assert.NotEqual("Password123!", storedUser.PasswordHash);
        Assert.True(BCrypt.Net.BCrypt.Verify("Password123!", storedUser.PasswordHash));
    }

    [Fact]
    public async Task ReferenceService_OnlyReturnsActiveOptions()
    {
        await using var test = await ServiceTestContext.CreateAsync();
        test.Db.ItemCategories.Add(new ItemCategory { CategoryName = "Inactive", IsActive = false });
        await test.Db.SaveChangesAsync();

        var categories = await new ReferenceService(test.Db).GetActiveCategoriesAsync();
        var locations = await new ReferenceService(test.Db).GetActiveLocationsAsync();

        Assert.Single(categories);
        Assert.Equal("Active Category", categories[0].Name);
        Assert.Single(locations);
    }

    [Fact]
    public async Task AdminService_CreatesAndUpdatesCategory()
    {
        await using var test = await ServiceTestContext.CreateAsync();
        var service = new AdminService(test.Db);

        var created = await service.CreateCategoryAsync(new CreateCategoryRequest { Name = "Books" });
        var updated = await service.UpdateCategoryAsync(created.CategoryId,
            new UpdateCategoryRequest { IsActive = false });

        Assert.Equal("Books", updated.Name);
        Assert.False(updated.IsActive);
    }

    [Fact]
    public async Task AdminUserService_CreatesAndSearchesUsers()
    {
        await using var test = await ServiceTestContext.CreateAsync();
        var service = new AdminUserService(test.Db);

        var created = await service.CreateUserAsync(new CreateAdminUserRequest
        {
            FullName = "Officer One",
            Email = "officer.one@example.test",
            PhoneNumber = "+251900123400",
            Password = "Password123!",
            RoleId = test.OfficerRoleId
        });
        var matches = await service.GetAllUsersAsync(search: "officer.one");

        Assert.Equal("Lost & Found Officer", created.RoleName);
        Assert.Contains(matches, user => user.UserId == created.UserId);
    }

    [Fact]
    public async Task ReportingService_CreatesFoundItemWithPrivateDetailsStored()
    {
        await using var test = await ServiceTestContext.CreateAsync();
        var service = new ReportingService(test.Db, test.Environment);

        var result = await service.CreateFoundItemAsync(test.ReporterId, new CreateFoundItemRequest
        {
            CategoryId = test.CategoryId,
            LocationId = test.LocationId,
            Title = "Found keys",
            PublicDescription = "Keys found near the library.",
            PrivateDetails = "Blue tag attached.",
            DateFound = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-1))
        });

        Assert.Equal("Pending Verification", result.Status);
        Assert.False(test.Db.FoundItems.Any(item => item.FoundItemId == result.FoundItemId && item.PrivateDetails == null));
    }

    [Fact]
    public async Task FoundItemService_PublicDetailOnlyReturnsAvailableItems()
    {
        await using var test = await ServiceTestContext.CreateAsync();
        var availableId = await test.AddFoundItemAsync("Available", "Secret detail");
        var pendingId = await test.AddFoundItemAsync("Pending Verification", "Other secret");
        var service = new FoundItemService(test.Db);

        var detail = await service.GetAvailableByIdAsync(availableId);
        var error = await Assert.ThrowsAsync<AppException>(() => service.GetAvailableByIdAsync(pendingId));

        Assert.Equal("Available", detail.Status);
        Assert.Equal(404, error.StatusCode);
        Assert.DoesNotContain("Secret detail", string.Join("|", detail.Title, detail.PublicDescription));
    }

    [Fact]
    public async Task LostReportService_CancelsOwnersOpenReport()
    {
        await using var test = await ServiceTestContext.CreateAsync();
        var report = await test.AddLostReportAsync();
        var service = new LostReportService(test.Db, test.Environment);

        var cancelled = await service.CancelLostReportAsync(report.LostReportId, test.ReporterId);

        Assert.Equal("Cancelled", cancelled.Status);
        Assert.Equal("Cancelled", (await test.Db.LostReports.FindAsync(report.LostReportId))!.Status);
    }

    [Fact]
    public async Task ClaimService_SubmitsClaimAndCreatesNotification()
    {
        await using var test = await ServiceTestContext.CreateAsync();
        var foundId = await test.AddFoundItemAsync("Available", null);
        var notifications = new NotificationService(test.Db);
        var service = new ClaimService(test.Db, notifications);

        var claim = await service.SubmitClaimAsync(test.ClaimantId, new CreateClaimRequest
        {
            FoundItemId = foundId,
            ProofDescription = "There is a distinctive blue tag on the key ring.",
            ContactPhone = "+251900654321"
        });

        Assert.Equal("Pending", claim.Status);
        Assert.Equal(1, await notifications.GetUnreadCountAsync(test.ClaimantId));
    }

    [Fact]
    public async Task OfficerService_VerifiesPendingFoundItem()
    {
        await using var test = await ServiceTestContext.CreateAsync();
        var foundId = await test.AddFoundItemAsync("Pending Verification", "Secret detail");
        var service = new OfficerService(test.Db, new NotificationService(test.Db));

        var verified = await service.VerifyFoundItemAsync(foundId, test.OfficerId,
            new VerifyFoundItemRequest { StorageBinCode = "BIN-UNIT-01" });

        Assert.Equal("Available", verified.Status);
        Assert.Equal("BIN-UNIT-01", verified.StorageBinCode);
    }

    [Fact]
    public async Task ReportService_RejectsReversedDateRange()
    {
        await using var test = await ServiceTestContext.CreateAsync();
        var service = new ReportService(test.Db);

        var error = await Assert.ThrowsAsync<AppException>(() => service.GetSummaryReportAsync(
            new DateOnly(2026, 2, 2), new DateOnly(2026, 2, 1)));

        Assert.Equal(400, error.StatusCode);
    }

    [Fact]
    public async Task MyActivityService_ReturnsCallerCollections()
    {
        await using var test = await ServiceTestContext.CreateAsync();
        await test.AddLostReportAsync();

        var activity = await new MyActivityService(test.Db).GetMyActivityAsync(test.ReporterId);

        Assert.Single(activity.LostReports);
        Assert.Empty(activity.Claims);
    }

    [Fact]
    public async Task AuditService_WritesAndFiltersEvents()
    {
        await using var test = await ServiceTestContext.CreateAsync();
        var service = new AuditService(test.Db);
        await service.LogAsync(test.AdminId, "Update", "Category", test.CategoryId,
            null, null, "127.0.0.1");

        var result = await service.GetAuditEventsAsync(new AuditQueryDto
        {
            Action = "Update",
            EntityType = "Category"
        });

        var item = Assert.Single(result.Items);
        Assert.Equal(test.AdminId, item.UserId);
        Assert.Equal("Category", item.EntityType);
    }

    [Fact]
    public async Task NotificationService_CreatesListsAndMarksRead()
    {
        await using var test = await ServiceTestContext.CreateAsync();
        var service = new NotificationService(test.Db);
        await service.CreateAsync(test.ReporterId, "Claim received", "Your claim is pending.", "ClaimSubmitted");

        Assert.Equal(1, await service.GetUnreadCountAsync(test.ReporterId));
        var notifications = await service.GetNotificationsAsync(test.ReporterId, false, 1, 10);
        var item = Assert.Single(notifications.Items);
        await service.MarkReadAsync(item.NotificationId, test.ReporterId);

        Assert.Equal(0, await service.GetUnreadCountAsync(test.ReporterId));
    }
}

internal sealed class ServiceTestContext : IAsyncDisposable
{
    private readonly SqliteConnection _connection;

    private ServiceTestContext(SqliteConnection connection, AppDbContext db)
    {
        _connection = connection;
        Db = db;
        Environment = new TestWebHostEnvironment();
        Configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Jwt:Issuer"] = "TestIssuer",
            ["Jwt:Audience"] = "TestAudience",
            ["Jwt:Key"] = "unit-test-signing-key-at-least-32-characters-long",
            ["Jwt:ExpiryHours"] = "1"
        }).Build();
    }

    public AppDbContext Db { get; }
    public TestWebHostEnvironment Environment { get; }
    public IConfiguration Configuration { get; }
    public int ReporterId { get; private set; }
    public int ClaimantId { get; private set; }
    public int OfficerId { get; private set; }
    public int AdminId { get; private set; }
    public int CategoryId { get; private set; }
    public int LocationId { get; private set; }
    public int OfficerRoleId { get; private set; }

    public static async Task<ServiceTestContext> CreateAsync()
    {
        var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var db = new AppDbContext(new DbContextOptionsBuilder<AppDbContext>().UseSqlite(connection).Options);
        await db.Database.EnsureCreatedAsync();

        var campus = new Role { RoleName = "Campus User" };
        var officer = new Role { RoleName = "Lost & Found Officer" };
        var admin = new Role { RoleName = "System Administrator" };
        db.Roles.AddRange(campus, officer, admin);
        await db.SaveChangesAsync();

        var reporter = MakeUser(campus.RoleId, "reporter@example.test", "Reporter");
        var claimant = MakeUser(campus.RoleId, "claimant@example.test", "Claimant");
        var officerUser = MakeUser(officer.RoleId, "officer@example.test", "Officer");
        var adminUser = MakeUser(admin.RoleId, "admin@example.test", "Admin");
        db.Users.AddRange(reporter, claimant, officerUser, adminUser);
        var category = new ItemCategory { CategoryName = "Active Category", IsActive = true };
        var location = new CampusLocation { LocationName = "Active Location", IsActive = true };
        db.ItemCategories.Add(category);
        db.CampusLocations.Add(location);
        await db.SaveChangesAsync();

        var context = new ServiceTestContext(connection, db)
        {
            ReporterId = reporter.UserId,
            ClaimantId = claimant.UserId,
            OfficerId = officerUser.UserId,
            AdminId = adminUser.UserId,
            CategoryId = category.CategoryId,
            LocationId = location.LocationId,
            OfficerRoleId = officer.RoleId
        };
        return context;
    }

    public async Task<int> AddFoundItemAsync(string status, string? privateDetails)
    {
        var item = new FoundItem
        {
            ReferenceCode = $"FI-UNIT-{Guid.NewGuid():N}"[..18],
            FoundByUserId = ReporterId,
            CategoryId = CategoryId,
            LocationId = LocationId,
            Title = "Test item",
            PublicDescription = "Public description",
            PrivateDetails = privateDetails,
            DateFound = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-1)),
            Status = status,
            StorageBinCode = status == "Available" ? "BIN-AVAILABLE" : null,
            CheckedByUserId = status == "Available" ? OfficerId : null,
            CheckedAt = status == "Available" ? DateTime.UtcNow : null,
            CreatedAt = DateTime.UtcNow
        };
        Db.FoundItems.Add(item);
        await Db.SaveChangesAsync();
        return item.FoundItemId;
    }

    public async Task<LostReport> AddLostReportAsync()
    {
        var report = new LostReport
        {
            ReferenceCode = $"LR-UNIT-{Guid.NewGuid():N}"[..18],
            ReporterUserId = ReporterId,
            CategoryId = CategoryId,
            LocationId = LocationId,
            Title = "Lost item",
            Description = "Lost item description",
            DateLost = DateOnly.FromDateTime(DateTime.UtcNow.AddDays(-1)),
            Status = "Open",
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };
        Db.LostReports.Add(report);
        await Db.SaveChangesAsync();
        return report;
    }

    private static User MakeUser(int roleId, string email, string name) => new()
    {
        RoleId = roleId,
        FullName = name,
        Email = email,
        PhoneNumber = "+251900000000",
        PasswordHash = BCrypt.Net.BCrypt.HashPassword("Password123!"),
        IsActive = true,
        CreatedAt = DateTime.UtcNow
    };

    public async ValueTask DisposeAsync()
    {
        await Db.DisposeAsync();
        await _connection.DisposeAsync();
    }
}

internal sealed class TestWebHostEnvironment : IWebHostEnvironment
{
    public string ApplicationName { get; set; } = "LostAndFound.Tests";
    public IFileProvider WebRootFileProvider { get; set; } = new NullFileProvider();
    public string WebRootPath { get; set; } = Path.GetTempPath();
    public string EnvironmentName { get; set; } = "Testing";
    public string ContentRootPath { get; set; } = Path.Combine(Path.GetTempPath(), "haramaya-service-tests");
    public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
}
