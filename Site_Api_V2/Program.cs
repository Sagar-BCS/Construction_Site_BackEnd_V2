using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Serialization;
using System.Threading.RateLimiting;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Scalar.AspNetCore;
using Serilog;
using Site_Api_V2.Application.Interfaces;
using Site_Api_V2.Application.Services;
using Site_Api_V2.Infrastructure.Auth;
using Site_Api_V2.Infrastructure.Errors;
using Site_Api_V2.Infrastructure.Logging;
using Site_Api_V2.Infrastructure.OpenApi;
using Site_Api_V2.Infrastructure.Persistence;
using Site_Api_V2.Infrastructure.Storage;

if (Log.Logger is Serilog.Core.Logger == false)
{
    Log.Logger = new LoggerConfiguration()
        .WriteTo.Console()
        .CreateLogger();
}

try
{
    var builder = WebApplication.CreateBuilder(args);

    builder.Host.ConfigureSiteSerilog();

    // Strongly-typed options
    builder.Services.AddOptions<JwtOptions>()
        .BindConfiguration(JwtOptions.SectionName)
        .ValidateDataAnnotations()
        .ValidateOnStart();

    builder.Services.AddOptions<StorageOptions>()
        .BindConfiguration(StorageOptions.SectionName)
        .ValidateDataAnnotations()
        .ValidateOnStart();

    // Database (EF Core 10 targeting MS SQL Server 2012 / CompatibilityLevel 110)
    var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
    if (string.IsNullOrWhiteSpace(connectionString))
    {
        if (!builder.Environment.IsDevelopment())
        {
            throw new InvalidOperationException(
                "ConnectionStrings:DefaultConnection must be configured via environment variables or secret store.");
        }

        Log.Warning(
            "ConnectionStrings:DefaultConnection is not configured. Run 'dotnet user-secrets set \"ConnectionStrings:DefaultConnection\" \"...\"' before executing DB queries.");
        connectionString = "Server=localhost;Database=Site_V2_Unconfigured;Trusted_Connection=False;Encrypt=False;";
    }

    builder.Services.AddDbContext<AppDbContext>(options =>
        options.UseSqlServer(
            connectionString,
            sqlOptions => sqlOptions.UseCompatibilityLevel(110)));

    // JWT Bearer Authentication
    var jwtSection = builder.Configuration.GetSection(JwtOptions.SectionName);
    var jwtIssuer = jwtSection["Issuer"] ?? "SiteApiV2";
    var jwtAudience = jwtSection["Audience"] ?? "SiteV3Client";
    var jwtKey = jwtSection["Key"];

    byte[] signingKeyBytes;
    if (string.IsNullOrWhiteSpace(jwtKey) || Encoding.UTF8.GetByteCount(jwtKey) < 32)
    {
        if (!builder.Environment.IsDevelopment())
        {
            throw new InvalidOperationException(
                "Jwt:Key (minimum 32 UTF-8 bytes) must be configured via environment variables or secret store.");
        }

        Log.Warning(
            "Jwt:Key is missing or shorter than 32 bytes; using an ephemeral Development signing key. Configure with 'dotnet user-secrets set \"Jwt:Key\" \"<32+ char key>\"'.");
        signingKeyBytes = RandomNumberGenerator.GetBytes(32);
    }
    else
    {
        signingKeyBytes = Encoding.UTF8.GetBytes(jwtKey);
    }

    var signingKeyProvider = new JwtSigningKeyProvider(new SymmetricSecurityKey(signingKeyBytes));
    builder.Services.AddSingleton(signingKeyProvider);

    builder.Services
        .AddAuthentication(options =>
        {
            options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
            options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
        })
        .AddJwtBearer(options =>
        {
            options.TokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidateAudience = true,
                ValidateLifetime = true,
                ValidateIssuerSigningKey = true,
                ValidIssuer = jwtIssuer,
                ValidAudience = jwtAudience,
                IssuerSigningKey = signingKeyProvider.SigningKey,
                ClockSkew = TimeSpan.FromMinutes(1)
            };
        });

    builder.Services.AddAuthorization();

    // Config-driven CORS allowlist
    var allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? [];
    builder.Services.AddCors(options =>
    {
        options.AddPolicy("ConfiguredOrigins", policy =>
        {
            if (allowedOrigins.Length > 0)
            {
                policy.WithOrigins(allowedOrigins)
                    .AllowAnyHeader()
                    .AllowAnyMethod();
            }
        });
    });

    // Global ProblemDetails & Exception Handling
    builder.Services.AddProblemDetails();
    builder.Services.AddExceptionHandler<GlobalExceptionHandler>();

    // Rate limiting (used on authentication endpoints)
    builder.Services.AddRateLimiter(options =>
    {
        options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
        options.AddFixedWindowLimiter("auth-login", limiterOptions =>
        {
            limiterOptions.PermitLimit = 10;
            limiterOptions.Window = TimeSpan.FromMinutes(1);
            limiterOptions.QueueProcessingOrder = QueueProcessingOrder.OldestFirst;
            limiterOptions.QueueLimit = 0;
        });
    });

    // Controllers & JSON enum string serialization
    builder.Services.AddControllers()
        .AddJsonOptions(options =>
            options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()));

    // .NET 10 OpenAPI with Bearer JWT security scheme
    builder.Services.AddOpenApi(options =>
        options.AddDocumentTransformer<BearerSecuritySchemeTransformer>());

    // Core Infrastructure & Application Services
    builder.Services.AddHttpContextAccessor();
    builder.Services.AddMemoryCache();
    builder.Services.AddScoped<ICurrentUserService, CurrentUserService>();
    builder.Services.AddSingleton<IPasswordHasher, PasswordHasher>();
    builder.Services.AddSingleton<IJwtTokenService, JwtTokenService>();
    builder.Services.AddSingleton<IFileStorageService, LocalFileStorageService>();
    builder.Services.AddScoped<DevSampleStorageInitializer>();
    builder.Services.AddScoped<IAuthService, AuthService>();
    builder.Services.AddScoped<IMenuService, MenuService>();
    builder.Services.AddScoped<ISitesService, SitesService>();
    builder.Services.AddScoped<IDashboardService, DashboardService>();
    builder.Services.AddScoped<IAttendanceService, AttendanceService>();
    builder.Services.AddScoped<IWorkforceService, WorkforceService>();
    builder.Services.AddScoped<IMachineryService, MachineryService>();

    var app = builder.Build();

    app.UseExceptionHandler();
    app.UseStatusCodePages();

    if (app.Environment.IsDevelopment())
    {
        app.MapOpenApi();
        app.MapScalarApiReference("/scalar", options =>
        {
            options.WithTitle("Site API V2");
            options.WithOpenApiRoutePattern("/openapi/{documentName}.json");
        });
        app.UseSwaggerUI(options =>
        {
            options.SwaggerEndpoint("/openapi/v1.json", "Site API V2");
            options.RoutePrefix = "swagger";
        });
    }
    else
    {
        app.UseHttpsRedirection();
    }

    app.UseCors("ConfiguredOrigins");
    app.UseRateLimiter();

    // Explicit authentication before authorization
    app.UseAuthentication();
    app.UseAuthorization();

    if (app.Environment.IsDevelopment())
    {
        using var seedScope = app.Services.CreateScope();
        var sampleInitializer = seedScope.ServiceProvider.GetRequiredService<DevSampleStorageInitializer>();
        await sampleInitializer.EnsureSeedFilesAsync(skipWhenNonRelational: true);
    }

    app.MapControllers();

    app.Run();
}
catch (Exception ex)
{
    Log.Fatal(ex, "Site_Api_V2 terminated unexpectedly during startup.");
    throw;
}
finally
{
    Log.CloseAndFlush();
}

/// <summary>Exposes the entry-point assembly type for WebApplicationFactory integration tests.</summary>
public partial class Program;
