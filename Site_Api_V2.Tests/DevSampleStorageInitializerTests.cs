using System.Text;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Site_Api_V2.Application.Interfaces;
using Site_Api_V2.Domain.Entities;
using Site_Api_V2.Domain.Enums;
using Site_Api_V2.Infrastructure.Persistence;
using Site_Api_V2.Infrastructure.Storage;
using Site_Api_V2.Tests.TestInfrastructure;

namespace Site_Api_V2.Tests;

public sealed class DevSampleStorageInitializerTests
{
    [Fact]
    public async Task EnsureSeedFilesAsync_CreatesValidPdfAndPngFiles_AndIsIdempotent()
    {
        using var factory = new SiteApiWebApplicationFactory();

        await factory.SeedAsync(db =>
        {
            db.Workers.Add(new Worker
            {
                WorkerId = 1,
                Name = "Seed Worker",
                DateOfBirth = new DateOnly(1990, 1, 1),
                PhoneNumber = "9700000001",
                WorkerCategory = WorkerCategory.Skilled,
                IsActive = true
            });
            db.WorkerDocuments.AddRange(
                new WorkerDocument
                {
                    WorkerId = 1,
                    DocumentType = "Aadhar",
                    FileName = "[WRK-01_Seed Worker]_Aadhar.pdf",
                    StorageKey = "worker-docs/seed-wrk-01-aadhar.pdf",
                    ContentType = "application/pdf",
                    SizeBytes = 256
                },
                new WorkerDocument
                {
                    WorkerId = 1,
                    DocumentType = "PhotoID",
                    FileName = "[WRK-01_Seed Worker]_PhotoID.png",
                    StorageKey = "worker-docs/seed-wrk-01-photoid.png",
                    ContentType = "image/png",
                    SizeBytes = 68
                },
                // Non-seed upload key must not be synthesized
                new WorkerDocument
                {
                    WorkerId = 1,
                    DocumentType = "PAN",
                    FileName = "manual-upload.pdf",
                    StorageKey = "worker-docs/manual-upload.pdf",
                    ContentType = "application/pdf",
                    SizeBytes = 123
                }
            );
        });

        using var scope = factory.Services.CreateScope();
        var initializer = scope.ServiceProvider.GetRequiredService<DevSampleStorageInitializer>();
        var fileStorage = scope.ServiceProvider.GetRequiredService<IFileStorageService>();

        var firstCreated = await initializer.EnsureSeedFilesAsync(skipWhenNonRelational: false);
        Assert.Equal(2, firstCreated);

        var pdfPath = fileStorage.ResolveSafePath("worker-docs/seed-wrk-01-aadhar.pdf");
        var pngPath = fileStorage.ResolveSafePath("worker-docs/seed-wrk-01-photoid.png");
        var manualPath = fileStorage.ResolveSafePath("worker-docs/manual-upload.pdf");

        Assert.True(File.Exists(pdfPath));
        Assert.True(File.Exists(pngPath));
        Assert.False(File.Exists(manualPath));

        var pdfBytes = await File.ReadAllBytesAsync(pdfPath);
        Assert.StartsWith("%PDF-1.4", Encoding.ASCII.GetString(pdfBytes), StringComparison.Ordinal);

        var pngBytes = await File.ReadAllBytesAsync(pngPath);
        Assert.True(pngBytes.Length >= 8);
        Assert.Equal(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }, pngBytes[..8]);

        // Second invocation must be idempotent (0 newly created files)
        var secondCreated = await initializer.EnsureSeedFilesAsync(skipWhenNonRelational: false);
        Assert.Equal(0, secondCreated);
    }

    [Fact]
    public async Task EnsureSeedFilesAsync_SkipsGracefullyWhenNonRelationalFlagIsSet()
    {
        using var factory = new SiteApiWebApplicationFactory();
        using var scope = factory.Services.CreateScope();
        var initializer = scope.ServiceProvider.GetRequiredService<DevSampleStorageInitializer>();

        var created = await initializer.EnsureSeedFilesAsync(skipWhenNonRelational: true);
        Assert.Equal(0, created);

        var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher>();
        Assert.True(hasher.VerifyPassword("pass1234", "v2.9F5WdTjJ+eF93tdg8fd66K/ezUDPs0NkknoOnTi3YXlQvEJiMOgK6qnRh3LCcqVi"));
        Assert.True(hasher.VerifyPassword("pass1234", "v2.17f861M1JdvbnYXfgRJ8KCLAM+DB8KsJQGI+Ry9qmhTbT/ND393/7lxJS1s8yFFV"));
    }

    [Fact]
    public async Task EnsureSeedFilesAsync_CreatesMachineryAndMachineryLogSeedPngFiles()
    {
        using var factory = new SiteApiWebApplicationFactory();

        await factory.SeedAsync(db =>
        {
            db.UserDetails.Add(new UserDetail
            {
                Id = "sup-seed",
                FullName = "Seed Supervisor",
                ContactNumber = "9000000999",
                Email = "sup-seed@site.local",
                Role = "Supervisor",
                Status = "Active",
                Password = factory.HashV2Password("pass1234")
            });
            db.ConstructionSites.Add(new ConstructionSite
            {
                SiteId = 1,
                SiteName = "Seed Site",
                Location = "Mumbai",
                IsActive = true
            });
            db.MachineryTypes.Add(new MachineryType
            {
                MachineryTypeId = 1,
                TypeName = "Excavator",
                IsActive = true
            });
            db.Machinery.Add(new Machinery
            {
                MachineryId = 1,
                MachineryNumber = "EX-SEED-1",
                MachineryTypeId = 1,
                OwnershipType = OwnershipType.Our,
                UsageType = UsageType.HoursBased,
                BillingMode = BillingMode.Hourly,
                BaseRate = 900m,
                PhotoStorageKey = "machinery-photos/seed-mch-01.png",
                PhotoContentType = "image/png",
                IsActive = true
            });
            db.MachineryLogSessions.Add(new MachineryLogSession
            {
                SessionId = 1,
                MachineryId = 1,
                SiteId = 1,
                LogDate = new DateOnly(2026, 12, 1),
                LogStatus = MachineryLogStatus.Working,
                PhotoStorageKey = "machinery-logs/seed-mlog-01-start.png",
                PhotoContentType = "image/png",
                EndPhotoStorageKey = "machinery-logs/seed-mlog-01-end.png",
                EndPhotoContentType = "image/png",
                CreatedByUserId = "sup-seed"
            });
        });

        using var scope = factory.Services.CreateScope();
        var initializer = scope.ServiceProvider.GetRequiredService<DevSampleStorageInitializer>();
        var fileStorage = scope.ServiceProvider.GetRequiredService<IFileStorageService>();

        var created = await initializer.EnsureSeedFilesAsync(skipWhenNonRelational: false);
        Assert.Equal(3, created);

        Assert.True(File.Exists(fileStorage.ResolveSafePath("machinery-photos/seed-mch-01.png")));
        Assert.True(File.Exists(fileStorage.ResolveSafePath("machinery-logs/seed-mlog-01-start.png")));
        Assert.True(File.Exists(fileStorage.ResolveSafePath("machinery-logs/seed-mlog-01-end.png")));

        var secondCreated = await initializer.EnsureSeedFilesAsync(skipWhenNonRelational: false);
        Assert.Equal(0, secondCreated);
    }
}
