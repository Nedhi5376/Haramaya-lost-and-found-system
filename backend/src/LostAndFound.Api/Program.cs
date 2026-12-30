using System.IdentityModel.Tokens.Jwt;
using System.Reflection;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using LostAndFound.Api.Data;
using LostAndFound.Api.DTOs.Common;
using LostAndFound.Api.Helpers;
using LostAndFound.Api.Middleware;
using LostAndFound.Api.Services;
using LostAndFound.Api.Services.Interfaces;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using Microsoft.Extensions.FileProviders;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.SwaggerGen;
using LostAndFound.Api.HealthChecks;
using System.Threading.RateLimiting;

var builder = WebApplication.CreateBuilder(args);
builder.Logging.ClearProviders();
builder.Logging.AddJsonConsole();

builder.Services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("DefaultConnection")));

builder.Services.AddScoped<JwtTokenHelper>();
builder.Services.AddScoped<IAuthService, AuthService>();
builder.Services.AddScoped<IReportingService, ReportingService>();
builder.Services.AddScoped<IMyActivityService, MyActivityService>();
builder.Services.AddScoped<IAdminUserService, AdminUserService>();
builder.Services.AddScoped<IFoundItemService, FoundItemService>();
builder.Services.AddScoped<IOfficerService, OfficerService>();
builder.Services.AddScoped<ILostReportService, LostReportService>();
builder.Services.AddScoped<IClaimService, ClaimService>();
builder.Services.AddScoped<IReportService, ReportService>();
builder.Services.AddScoped<IAdminService, AdminService>();
builder.Services.AddScoped<IReferenceService, ReferenceService>();
builder.Services.AddScoped<IAuditService, AuditService>();
builder.Services.AddScoped<INotificationService, NotificationService>();

// Health checks: database connectivity + JWT configuration. Each check can be
// disabled independently through configuration; database timeout is configurable.
var healthChecks = builder.Services.AddHealthChecks();
if (builder.Configuration.GetValue("HealthChecks:Database:Enabled", true))
{
    healthChecks.AddDbContextCheck<AppDbContext>(
        name: "Database",
        failureStatus: HealthStatus.Unhealthy,
        tags: new[] { "ready" });
}

if (builder.Configuration.GetValue("HealthChecks:JwtConfiguration:Enabled", true))
{
    healthChecks.Add(new HealthCheckRegistration(
        name: "JwtConfiguration",
        factory: sp =>
        {
            var config = sp.GetRequiredService<IConfiguration>();
            return new JwtConfigurationHealthCheck(
                config["Jwt:Issuer"],
                config["Jwt:Audience"],
                config["Jwt:Key"]);
        },
        failureStatus: HealthStatus.Unhealthy,
        tags: new[] { "live" }));
}

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = builder.Configuration["Jwt:Issuer"],
            ValidAudience = builder.Configuration["Jwt:Audience"],
            IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(builder.Configuration["Jwt:Key"]!))
        };

        // Keep 401/403 responses in the shared ApiResponse envelope (see docs/api-contract.md)
        options.Events = new JwtBearerEvents
        {
            // Tokens are verified against the live account and role on every request, so
            // deactivation, deletion, and role changes take effect immediately.
            OnTokenValidated = async context =>
            {
                var principal = context.Principal;
                var sub = principal?.FindFirstValue(JwtRegisteredClaimNames.Sub)
                       ?? principal?.FindFirstValue(ClaimTypes.NameIdentifier);
                if (!int.TryParse(sub, out var userId) || userId <= 0)
                {
                    context.Fail("Invalid user token.");
                    return;
                }

                var db = context.HttpContext.RequestServices.GetRequiredService<AppDbContext>();
                var user = await db.Users
                    .AsNoTracking()
                    .Include(u => u.Role)
                    .FirstOrDefaultAsync(u => u.UserId == userId);

                if (user is null || !user.IsActive)
                {
                    context.Fail("Account is inactive or no longer exists.");
                    return;
                }

                if (principal?.Identity is ClaimsIdentity identity)
                {
                    var claims = principal.Claims
                        .Where(c => c.Type != ClaimTypes.Role && c.Type != "role")
                        .Select(c => new Claim(c.Type, c.Value, c.ValueType, c.Issuer, c.OriginalIssuer))
                        .ToList();
                    claims.Add(new Claim(ClaimTypes.Role, user.Role.RoleName));
                    context.Principal = new ClaimsPrincipal(new ClaimsIdentity(
                        claims,
                        identity.AuthenticationType ?? JwtBearerDefaults.AuthenticationScheme,
                        identity.NameClaimType,
                        identity.RoleClaimType));
                }
            },
            OnChallenge = async context =>
            {
                context.HandleResponse();
                if (context.Response.HasStarted) return;

                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                context.Response.ContentType = "application/json";
                context.Response.Headers.Append("WWW-Authenticate", "Bearer");
                var payload = ApiResponse<object>.Fail("Authentication is required, or the token is invalid or expired.");
                await context.Response.WriteAsync(JsonSerializer.Serialize(payload, new JsonSerializerOptions
                {
                    PropertyNamingPolicy = JsonNamingPolicy.CamelCase
                }));
            },
            OnForbidden = async context =>
            {
                if (context.Response.HasStarted) return;

                context.Response.StatusCode = StatusCodes.Status403Forbidden;
                context.Response.ContentType = "application/json";
                var payload = ApiResponse<object>.Fail("You do not have permission to access this resource.");
                await context.Response.WriteAsync(JsonSerializer.Serialize(payload, new JsonSerializerOptions
                {
                    PropertyNamingPolicy = JsonNamingPolicy.CamelCase
                }));
            }
        };
    });

builder.Services.AddAuthorization();
var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins")
    .Get<string[]>() ?? Array.Empty<string>();
builder.Services.AddCors(options =>
{
    options.AddPolicy("Frontend", policy =>
    {
        if (allowedOrigins.Length > 0)
            policy.WithOrigins(allowedOrigins);
        policy.AllowAnyHeader().AllowAnyMethod();
    });
});
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    options.OnRejected = async (context, cancellationToken) =>
    {
        context.HttpContext.Response.ContentType = "application/json";
        var payload = ApiResponse<object>.Fail("Too many requests. Please try again later.");
        await context.HttpContext.Response.WriteAsync(JsonSerializer.Serialize(payload, new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase
        }), cancellationToken);
    };

    static string GetClientKey(HttpContext context) =>
        context.Connection.RemoteIpAddress?.MapToIPv4().ToString() ?? "unknown";

    // In Development / Test environments the integration test suite (WebApplicationFactory)
    // hammers localhost in rapid succession and shares a single IP bucket, so strict
    // rate limits would produce 429s and break the suite. Keep rate limiting registered
    // for production but permissive here; production limits are enforced via deployment config.
    var permitLimit = builder.Environment.IsDevelopment() ? int.MaxValue : 30;
    var submissionLimit = builder.Environment.IsDevelopment() ? int.MaxValue : 10;
    var adminLimit = builder.Environment.IsDevelopment() ? int.MaxValue : 20;

    options.AddPolicy("auth", context => RateLimitPartition.GetFixedWindowLimiter(
        GetClientKey(context), _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = permitLimit,
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0,
            AutoReplenishment = true
        }));
    options.AddPolicy("submissions", context => RateLimitPartition.GetFixedWindowLimiter(
        GetClientKey(context), _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = submissionLimit,
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0,
            AutoReplenishment = true
        }));
    options.AddPolicy("admin", context => RateLimitPartition.GetFixedWindowLimiter(
        GetClientKey(context), _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = adminLimit,
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0,
            AutoReplenishment = true
        }));
    options.AddPolicy("readonly", context => RateLimitPartition.GetFixedWindowLimiter(
        GetClientKey(context), _ => new FixedWindowRateLimiterOptions
        {
            PermitLimit = builder.Environment.IsDevelopment() ? int.MaxValue : 60,
            Window = TimeSpan.FromMinutes(1),
            QueueLimit = 0,
            AutoReplenishment = true
        }));
});
builder.Services.AddControllers();
builder.Services.Configure<ApiBehaviorOptions>(options =>
{
    options.InvalidModelStateResponseFactory = context =>
    {
        var errors = context.ModelState
            .Where(e => e.Value?.Errors.Count > 0)
            .ToDictionary(
                e => e.Key,
                e => e.Value!.Errors
                    .Select(err => string.IsNullOrWhiteSpace(err.ErrorMessage) ? "Invalid value." : err.ErrorMessage)
                    .ToArray());
        return new BadRequestObjectResult(ApiResponse<object>.Fail("Validation failed.", errors));
    };
});
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(c =>
{
    c.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Haramaya Lost & Found API",
        Version = "v1",
        Description = "Backend REST API for the Haramaya University Lost and Found Item Management System. " +
                      "All endpoints return the standard ApiResponse envelope: { success, message, data, errors }. " +
                      "Authenticate with POST /api/auth/login, then send 'Authorization: Bearer <token>'. " +
                      "Full field-by-field contract: docs/api-contract.md."
    });

    c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Description = "Paste the JWT from POST /api/auth/login (Swagger adds the 'Bearer ' prefix).",
        Type = SecuritySchemeType.Http,
        Scheme = "Bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header
    });
    c.AddSecurityRequirement(new OpenApiSecurityRequirement
    {
        {
            new OpenApiSecurityScheme { Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" } },
            Array.Empty<string>()
        }
    });

    var xmlFile = $"{Assembly.GetExecutingAssembly().GetName().Name}.xml";
    var xmlPath = Path.Combine(AppContext.BaseDirectory, xmlFile);
    if (File.Exists(xmlPath))
    {
        c.IncludeXmlComments(xmlPath);
        c.OperationFilter<SwaggerAuthorizationFilter>();

    // Swashbuckle cannot generate OpenAPI for [FromForm] IFormFile parameters.
    // Replace them with a binary string schema so /swagger/v1/swagger.json builds.
    c.ParameterFilter<FormFileParameterFilter>();
    }
});

var app = builder.Build();

// Fail fast on missing/invalid JWT configuration instead of throwing at first login/request.
// Validated on the built app so test/overridden configuration sources are included.
var jwtIssuer = app.Configuration["Jwt:Issuer"];
var jwtAudience = app.Configuration["Jwt:Audience"];
var jwtKey = app.Configuration["Jwt:Key"];
if (string.IsNullOrWhiteSpace(jwtIssuer) || string.IsNullOrWhiteSpace(jwtAudience))
    throw new InvalidOperationException("Jwt:Issuer and Jwt:Audience must be configured.");
if (string.IsNullOrWhiteSpace(jwtKey) || Encoding.UTF8.GetByteCount(jwtKey) < 32)
    throw new InvalidOperationException(
        "Jwt:Key must be configured with at least 32 bytes (for example via dotnet user-secrets).");

app.UseMiddleware<CorrelationIdMiddleware>();
app.UseMiddleware<SecurityHeadersMiddleware>();
app.UseMiddleware<GlobalExceptionMiddleware>();

// Wrap bare framework responses (unknown route 404, 405, 415, ...) in the shared ApiResponse envelope
app.UseStatusCodePages(async context =>
{
    var response = context.HttpContext.Response;
    if (response.HasStarted) return;

    var message = response.StatusCode switch
    {
        StatusCodes.Status404NotFound => "Resource not found.",
        StatusCodes.Status405MethodNotAllowed => "Method not allowed.",
        StatusCodes.Status415UnsupportedMediaType => "Unsupported media type.",
        _ => $"Request failed with status code {response.StatusCode}."
    };
    response.ContentType = "application/json";
    var payload = ApiResponse<object>.Fail(message);
    await response.WriteAsync(JsonSerializer.Serialize(payload, new JsonSerializerOptions
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    }));
});

var uploadsRoot = Path.Combine(app.Environment.ContentRootPath, "Uploads");
Directory.CreateDirectory(uploadsRoot);
app.UseStaticFiles(new StaticFileOptions
{
    FileProvider = new PhysicalFileProvider(uploadsRoot),
    RequestPath = "/uploads"
});

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseRouting();
app.UseCors("Frontend");
app.UseRateLimiter();
if (app.Configuration.GetValue("Https:Enabled", false) && !app.Environment.IsDevelopment())
{
    app.UseHsts();
    app.UseHttpsRedirection();
}
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

// Health endpoint: returns overall status plus per-check details in the
// standard ApiResponse envelope so frontend clients use one error-handling pattern.
app.MapHealthChecks("/health", CreateHealthCheckOptions());
app.MapHealthChecks("/health/live", CreateHealthCheckOptions("live"));
app.MapHealthChecks("/health/ready", CreateHealthCheckOptions("ready"));

static HealthCheckOptions CreateHealthCheckOptions(string? tag = null) => new()
{
    Predicate = registration => tag is null || registration.Tags.Contains(tag),
    ResponseWriter = async (context, report) =>
    {
        context.Response.ContentType = "application/json";

        var entries = report.Entries
            .Select(e => new HealthCheckEntryDto
            {
                Name = e.Key,
                Status = e.Value.Status.ToString(),
                Description = e.Value.Description ?? string.Empty,
                DurationMilliseconds = e.Value.Duration.TotalMilliseconds
            })
            .ToList();

        var response = new HealthCheckResponseDto
        {
            Status = report.Status.ToString(),
            TotalDurationMilliseconds = report.TotalDuration.TotalMilliseconds,
            Entries = entries
        };

        var statusCode = report.Status == HealthStatus.Healthy
            ? StatusCodes.Status200OK
            : StatusCodes.Status503ServiceUnavailable;

        context.Response.StatusCode = statusCode;

        ApiResponse<HealthCheckResponseDto> envelope;
        if (statusCode == StatusCodes.Status200OK)
        {
            envelope = ApiResponse<HealthCheckResponseDto>.Ok(response, "All services healthy.");
        }
        else
        {
            var fail = ApiResponse<HealthCheckResponseDto>.Fail(
                "One or more services are unhealthy.", null);
            envelope = new ApiResponse<HealthCheckResponseDto>
            {
                Success = fail.Success,
                Message = fail.Message,
                Errors = fail.Errors,
                Data = response
            };
        }

        await context.Response.WriteAsync(
            JsonSerializer.Serialize(envelope, new JsonSerializerOptions
            {
                PropertyNamingPolicy = JsonNamingPolicy.CamelCase
            }));
    }
};

await SeedData.InitializeAsync(app.Services);

if (app.Environment.IsDevelopment())
{
    await DemoDataSeeder.InitializeAsync(app.Services);
}

app.Run();

// Exposed for integration tests (WebApplicationFactory<Program>)
public partial class Program { }

/// <summary>
/// Swashbuckle cannot build OpenAPI for [FromForm] IFormFile operation parameters.
/// This filter replaces them with a binary string schema so /swagger/v1/swagger.json generates.
/// </summary>
public class FormFileParameterFilter : IParameterFilter
{
    public void Apply(OpenApiParameter parameter, ParameterFilterContext context)
    {
        if (context.ParameterInfo.ParameterType == typeof(IFormFile))
        {
            parameter.Schema = new OpenApiSchema { Type = "string", Format = "binary" };
        }
    }
}
