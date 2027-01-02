using System.Text;
using Microsoft.EntityFrameworkCore;
using Site_Api_V2.Application.Interfaces;
using Site_Api_V2.Infrastructure.Persistence;

namespace Site_Api_V2.Infrastructure.Storage;

/// <summary>
/// Modular Development-only initializer that materializes tiny valid PDF/PNG placeholder files
/// under <c>Storage:RootPath</c> for SQL-seeded deterministic storage keys (e.g. <c>worker-docs/seed-*</c>).
/// </summary>
public sealed class DevSampleStorageInitializer(
    AppDbContext dbContext,
    IFileStorageService fileStorageService,
    IConfiguration configuration,
    ILogger<DevSampleStorageInitializer> logger)
{
    private const string WorkerSeedPrefix = "worker-docs/seed-";
    private const string MachinerySeedPrefix = "machinery-photos/seed-";
    private const string MachineryLogSeedPrefix = "machinery-logs/seed-";

    // Valid 1x1 transparent PNG (67 bytes)
    private static readonly byte[] MinimalValidPngBytes = Convert.FromBase64String(
        "iVBORw0KGgoAAAANSUhEUgAAAAEAAAABCAYAAAAfFcSJAAAADUlEQVR42mNk+M9QDwADhgGAWjR9awAAAABJRU5ErkJggg==");

    /// <summary>
    /// Ensures valid sample files exist on disk for seeded database rows.
    /// Safe and idempotent; skips non-relational providers or unconfigured connections during startup.
    /// </summary>
    public async Task<int> EnsureSeedFilesAsync(
        bool skipWhenNonRelational = false,
        CancellationToken cancellationToken = default)
    {
        if (skipWhenNonRelational)
        {
            if (!dbContext.Database.IsRelational())
            {
                return 0;
            }

            var connStr = configuration.GetConnectionString("DefaultConnection");
            if (string.IsNullOrWhiteSpace(connStr))
            {
                return 0;
            }
        }

        List<SeedStorageItem> seedItems;
        try
        {
            seedItems = await CollectSeedStorageItemsAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            logger.LogWarning(
                ex,
                "Skipping DevSampleStorageInitializer because seeded tables could not be queried yet.");
            return 0;
        }

        var createdCount = 0;
        foreach (var item in seedItems)
        {
            var safePath = fileStorageService.ResolveSafePath(item.StorageKey);
            if (File.Exists(safePath))
            {
                continue;
            }

            var dir = Path.GetDirectoryName(safePath);
            if (!string.IsNullOrEmpty(dir))
            {
                Directory.CreateDirectory(dir);
            }

            var payload = BuildPlaceholderBytes(item.StorageKey, item.ContentType, item.DisplayLabel);
            await File.WriteAllBytesAsync(safePath, payload, cancellationToken).ConfigureAwait(false);
            createdCount++;
        }

        if (createdCount > 0)
        {
            logger.LogInformation("DevSampleStorageInitializer created {Count} sample placeholder file(s).", createdCount);
        }

        return createdCount;
    }

    private async Task<List<SeedStorageItem>> CollectSeedStorageItemsAsync(CancellationToken cancellationToken)
    {
        var items = new List<SeedStorageItem>();

        // WorkerDocuments (CP2.4) — additional modules (Expenses, SalarySlips, Machinery) plug in here.
        var workerDocs = await dbContext.WorkerDocuments
            .AsNoTracking()
            .Where(d => d.StorageKey.StartsWith(WorkerSeedPrefix))
            .Select(d => new SeedStorageItem(d.StorageKey, d.ContentType, d.FileName))
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        items.AddRange(workerDocs);

        // Machinery catalog photos (CP3.1)
        var machineryPhotos = await dbContext.Machinery
            .AsNoTracking()
            .Where(m => m.PhotoStorageKey != null && m.PhotoStorageKey.StartsWith(MachinerySeedPrefix))
            .Select(m => new SeedStorageItem(
                m.PhotoStorageKey!,
                m.PhotoContentType ?? "image/png",
                m.MachineryNumber))
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        items.AddRange(machineryPhotos);

        // Machinery log start/end photos (CP3.3)
        var machineryLogRows = await dbContext.MachineryLogSessions
            .AsNoTracking()
            .Where(s =>
                (s.PhotoStorageKey != null && s.PhotoStorageKey.StartsWith(MachineryLogSeedPrefix)) ||
                (s.EndPhotoStorageKey != null && s.EndPhotoStorageKey.StartsWith(MachineryLogSeedPrefix)))
            .Select(s => new
            {
                s.SessionId,
                s.PhotoStorageKey,
                s.PhotoContentType,
                s.EndPhotoStorageKey,
                s.EndPhotoContentType
            })
            .ToListAsync(cancellationToken)
            .ConfigureAwait(false);

        foreach (var log in machineryLogRows)
        {
            if (!string.IsNullOrWhiteSpace(log.PhotoStorageKey) &&
                log.PhotoStorageKey.StartsWith(MachineryLogSeedPrefix, StringComparison.Ordinal))
            {
                items.Add(new SeedStorageItem(
                    log.PhotoStorageKey,
                    log.PhotoContentType ?? "image/png",
                    $"Log-{log.SessionId}-Start"));
            }

            if (!string.IsNullOrWhiteSpace(log.EndPhotoStorageKey) &&
                log.EndPhotoStorageKey.StartsWith(MachineryLogSeedPrefix, StringComparison.Ordinal))
            {
                items.Add(new SeedStorageItem(
                    log.EndPhotoStorageKey,
                    log.EndPhotoContentType ?? "image/png",
                    $"Log-{log.SessionId}-End"));
            }
        }

        return items;
    }

    private static byte[] BuildPlaceholderBytes(string storageKey, string contentType, string displayLabel)
    {
        if (string.Equals(contentType, "image/png", StringComparison.OrdinalIgnoreCase) ||
            storageKey.EndsWith(".png", StringComparison.OrdinalIgnoreCase))
        {
            return MinimalValidPngBytes;
        }

        var safeLabel = displayLabel
            .Replace("(", string.Empty)
            .Replace(")", string.Empty)
            .Replace("\\", string.Empty);

        var pdf = "%PDF-1.4\n" +
                  "1 0 obj<< /Type /Catalog /Pages 2 0 R >>endobj\n" +
                  "2 0 obj<< /Type /Pages /Kids [3 0 R] /Count 1 >>endobj\n" +
                  "3 0 obj<< /Type /Page /Parent 2 0 R /MediaBox [0 0 300 120] /Contents 4 0 R >>endobj\n" +
                  $"4 0 obj<< /Length 44 >>stream\nBT /F1 12 Tf 20 60 Td ({safeLabel}) Tj ET\nendstream\nendobj\n" +
                  "trailer<< /Root 1 0 R >>\n%%EOF\n";

        return Encoding.ASCII.GetBytes(pdf);
    }

    private sealed record SeedStorageItem(string StorageKey, string ContentType, string DisplayLabel);
}
