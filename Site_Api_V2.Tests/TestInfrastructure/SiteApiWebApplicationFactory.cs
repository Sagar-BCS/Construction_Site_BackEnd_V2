using System.Security.Cryptography;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Site_Api_V2.Application.Interfaces;
using Site_Api_V2.Domain.Entities;
using Site_Api_V2.Infrastructure.Persistence;

namespace Site_Api_V2.Tests.TestInfrastructure;

public sealed class SiteApiWebApplicationFactory : WebApplicationFactory<Program>
{
    private readonly string _databaseName = $"SiteApiV2TestDb_{Guid.NewGuid():N}";
    private readonly string _storageTempDir = Path.Combine(Path.GetTempPath(), $"SiteApiV2TestStorage_{Guid.NewGuid():N}");

    public const string TestJwtKey = "TestSuperSecretSigningKey_AtLeast32BytesLong_123456!";
    public const string TestIssuer = "SiteApiV2";
    public const string TestAudience = "SiteV3Client";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");

        builder.ConfigureAppConfiguration((_, configBuilder) =>
        {
            configBuilder.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:DefaultConnection"] = string.Empty,
                ["Jwt:Issuer"] = TestIssuer,
                ["Jwt:Audience"] = TestAudience,
                ["Jwt:Key"] = TestJwtKey,
                ["Jwt:ExpirationHours"] = "8",
                ["Storage:RootPath"] = _storageTempDir
            });
        });

        builder.ConfigureServices(services =>
        {
            services.RemoveAll<DbContextOptions<AppDbContext>>();
            services.RemoveAll<DbContextOptions>();
            services.RemoveAll<IDbContextOptionsConfiguration<AppDbContext>>();

            services.AddDbContext<AppDbContext>(options =>
                options.UseInMemoryDatabase(_databaseName));
        });
    }

    public async Task SeedAsync(Action<AppDbContext> seedAction)
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        await db.Database.EnsureCreatedAsync();
        seedAction(db);
        await db.SaveChangesAsync();
    }

    public async Task<UserDetail?> FindUserAsync(string userId)
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        return await db.UserDetails.AsNoTracking().FirstOrDefaultAsync(u => u.Id == userId);
    }

    public string HashV2Password(string password)
    {
        using var scope = Services.CreateScope();
        var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher>();
        return hasher.HashPassword(password);
    }

    public static string CreateLegacyV1Hash(string password)
    {
        Span<byte> salt = stackalloc byte[16];
        RandomNumberGenerator.Fill(salt);
        var hash = Rfc2898DeriveBytes.Pbkdf2(password, salt, 10_000, HashAlgorithmName.SHA256, 20);
        var combined = new byte[36];
        salt.CopyTo(combined);
        Buffer.BlockCopy(hash, 0, combined, 16, 20);
        return Convert.ToBase64String(combined);
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (disposing && Directory.Exists(_storageTempDir))
        {
            try { Directory.Delete(_storageTempDir, recursive: true); } catch { /* best-effort cleanup */ }
        }
    }
}
