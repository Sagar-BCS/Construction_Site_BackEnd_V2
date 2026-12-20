using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;
using Site_Api_V2.Application.Interfaces;

namespace Site_Api_V2.Infrastructure.Storage;

/// <summary>
/// Persists uploaded documents/photos outside <c>wwwroot</c> with extension, MIME,
/// magic-byte signature, file-size, and <see cref="Path.GetFullPath(string)"/> path-traversal guards.
/// </summary>
public sealed partial class LocalFileStorageService : IFileStorageService
{
    private static readonly Dictionary<string, string[]> AllowedContentTypesByExtension = new(StringComparer.OrdinalIgnoreCase)
    {
        [".jpg"] = ["image/jpeg"],
        [".jpeg"] = ["image/jpeg"],
        [".png"] = ["image/png"],
        [".webp"] = ["image/webp"],
        [".pdf"] = ["application/pdf"]
    };

    private readonly string _rootFullPath;
    private readonly long _maxFileSizeBytes;

    public LocalFileStorageService(IOptions<StorageOptions> options, IWebHostEnvironment environment)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentNullException.ThrowIfNull(environment);

        var configuredRoot = options.Value.RootPath;
        if (string.IsNullOrWhiteSpace(configuredRoot))
        {
            throw new InvalidOperationException("Storage:RootPath must be configured.");
        }

        var combinedRoot = Path.IsPathRooted(configuredRoot)
            ? configuredRoot
            : Path.Combine(environment.ContentRootPath, configuredRoot);

        _rootFullPath = NormalizeDirectoryPath(Path.GetFullPath(combinedRoot));
        _maxFileSizeBytes = options.Value.MaxFileSizeBytes;

        // Enforce outside-wwwroot storage boundary.
        var webRoot = string.IsNullOrWhiteSpace(environment.WebRootPath)
            ? Path.Combine(environment.ContentRootPath, "wwwroot")
            : environment.WebRootPath;
        var normalizedWebRoot = NormalizeDirectoryPath(Path.GetFullPath(webRoot));

        if (_rootFullPath.StartsWith(normalizedWebRoot, StringComparison.OrdinalIgnoreCase))
        {
            throw new InvalidOperationException("Storage:RootPath must be located outside wwwroot.");
        }

        Directory.CreateDirectory(_rootFullPath);
    }

    /// <inheritdoc />
    public async Task<StoredFileResult> SaveAsync(
        IFormFile file,
        string categoryFolder,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(file);

        if (file.Length <= 0)
        {
            throw new ArgumentException("Uploaded file is empty.", nameof(file));
        }

        if (file.Length > _maxFileSizeBytes)
        {
            throw new ArgumentException($"File exceeds maximum allowed size of {_maxFileSizeBytes} bytes.", nameof(file));
        }

        var safeCategory = SanitizeCategoryFolder(categoryFolder);
        var originalFileName = Path.GetFileName(file.FileName);
        var extension = Path.GetExtension(originalFileName);

        if (string.IsNullOrWhiteSpace(extension) ||
            !AllowedContentTypesByExtension.TryGetValue(extension, out var allowedMimes))
        {
            throw new ArgumentException($"Unsupported file extension '{extension}'.", nameof(file));
        }

        var contentType = file.ContentType?.Trim() ?? string.Empty;
        if (!allowedMimes.Contains(contentType, StringComparer.OrdinalIgnoreCase))
        {
            throw new ArgumentException($"Content type '{contentType}' does not match extension '{extension}'.", nameof(file));
        }

        await using var uploadStream = file.OpenReadStream();
        if (!await HasValidMagicBytesAsync(uploadStream, extension, cancellationToken).ConfigureAwait(false))
        {
            throw new ArgumentException($"File contents do not match expected '{extension}' signature.", nameof(file));
        }

        uploadStream.Position = 0;

        var now = DateTimeOffset.UtcNow;
        var relativeKey = Path.Combine(safeCategory, now.ToString("yyyy"), now.ToString("MM"), $"{Guid.NewGuid():N}{extension.ToLowerInvariant()}");
        var destinationFullPath = ResolveSafePath(relativeKey);

        var destinationDir = Path.GetDirectoryName(destinationFullPath)
            ?? throw new InvalidOperationException("Unable to determine destination directory.");
        Directory.CreateDirectory(destinationDir);

        await using var targetStream = new FileStream(
            destinationFullPath,
            FileMode.CreateNew,
            FileAccess.Write,
            FileShare.None,
            bufferSize: 81920,
            useAsync: true);

        await uploadStream.CopyToAsync(targetStream, cancellationToken).ConfigureAwait(false);

        return new StoredFileResult(
            relativeKey.Replace('\\', '/'),
            originalFileName,
            contentType,
            file.Length);
    }

    /// <inheritdoc />
    public string ResolveSafePath(string storageKey)
    {
        if (string.IsNullOrWhiteSpace(storageKey))
        {
            throw new ArgumentException("Storage key must not be empty.", nameof(storageKey));
        }

        if (Path.IsPathRooted(storageKey))
        {
            throw new UnauthorizedAccessException("Absolute storage paths are prohibited.");
        }

        var normalizedRelative = storageKey.Replace('/', Path.DirectorySeparatorChar).Replace('\\', Path.DirectorySeparatorChar);
        var fullPath = Path.GetFullPath(Path.Combine(_rootFullPath, normalizedRelative));

        if (!fullPath.StartsWith(_rootFullPath, StringComparison.OrdinalIgnoreCase))
        {
            throw new UnauthorizedAccessException("Path traversal outside the configured storage root is prohibited.");
        }

        return fullPath;
    }

    /// <inheritdoc />
    public void DeleteIfExists(string? storageKey)
    {
        if (string.IsNullOrWhiteSpace(storageKey))
        {
            return;
        }

        var safePath = ResolveSafePath(storageKey);
        if (File.Exists(safePath))
        {
            File.Delete(safePath);
        }
    }

    private static string SanitizeCategoryFolder(string categoryFolder)
    {
        if (string.IsNullOrWhiteSpace(categoryFolder) || !SafeFolderRegex().IsMatch(categoryFolder))
        {
            throw new ArgumentException("Invalid storage category folder.", nameof(categoryFolder));
        }

        return categoryFolder.Trim().ToLowerInvariant();
    }

    private static string NormalizeDirectoryPath(string fullPath) =>
        fullPath.EndsWith(Path.DirectorySeparatorChar)
            ? fullPath
            : fullPath + Path.DirectorySeparatorChar;

    private static async Task<bool> HasValidMagicBytesAsync(
        Stream stream,
        string extension,
        CancellationToken cancellationToken)
    {
        var header = new byte[12];
        var read = await stream.ReadAsync(header.AsMemory(0, header.Length), cancellationToken).ConfigureAwait(false);

        return extension.ToLowerInvariant() switch
        {
            ".jpg" or ".jpeg" => read >= 3 && header[0] == 0xFF && header[1] == 0xD8 && header[2] == 0xFF,
            ".png" => read >= 8 &&
                      header[0] == 0x89 && header[1] == 0x50 && header[2] == 0x4E && header[3] == 0x47 &&
                      header[4] == 0x0D && header[5] == 0x0A && header[6] == 0x1A && header[7] == 0x0A,
            ".webp" => read >= 12 &&
                       header[0] == 0x52 && header[1] == 0x49 && header[2] == 0x46 && header[3] == 0x46 &&
                       header[8] == 0x57 && header[9] == 0x45 && header[10] == 0x42 && header[11] == 0x50,
            ".pdf" => read >= 5 &&
                      header[0] == 0x25 && header[1] == 0x50 && header[2] == 0x44 && header[3] == 0x46 && header[4] == 0x2D,
            _ => false
        };
    }

    [GeneratedRegex("^[a-zA-Z0-9_-]{1,50}$")]
    private static partial Regex SafeFolderRegex();
}
