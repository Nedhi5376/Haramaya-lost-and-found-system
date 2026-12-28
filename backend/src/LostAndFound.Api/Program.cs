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
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);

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
builder.Services.AddCors(options =>
{
    options.AddPolicy("Frontend", policy =>
        policy.AllowAnyOrigin().AllowAnyHeader().AllowAnyMethod());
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

app.UseCors("Frontend");
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

await SeedData.InitializeAsync(app.Services);

if (app.Environment.IsDevelopment())
{
    await DemoDataSeeder.InitializeAsync(app.Services);
}

app.Run();

// Exposed for integration tests (WebApplicationFactory<Program>)
public partial class Program { }
