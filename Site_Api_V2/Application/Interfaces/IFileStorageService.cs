using Microsoft.AspNetCore.Http;

namespace Site_Api_V2.Application.Interfaces;

/// <summary>Metadata for a stored file outside wwwroot.</summary>
public sealed record StoredFileResult(
    string StorageKey,
    string OriginalFileName,
    string ContentType,
    long SizeBytes);

/// <summary>Safe local file storage service enforcing outside-wwwroot containment, MIME/magic-byte validation, and size limits.</summary>
public interface IFileStorageService
{
    /// <summary>Validates and saves an uploaded file under a category folder, returning its relative storage key.</summary>
    Task<StoredFileResult> SaveAsync(IFormFile file, string categoryFolder, CancellationToken cancellationToken = default);

    /// <summary>Resolves a relative storage key to a verified full physical path inside the storage root.</summary>
    string ResolveSafePath(string storageKey);

    /// <summary>Deletes a stored file if it exists within the verified storage root.</summary>
    void DeleteIfExists(string? storageKey);
}
