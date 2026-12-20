using System.ComponentModel.DataAnnotations;

namespace Site_Api_V2.Infrastructure.Storage;

/// <summary>Strongly-typed configuration for local file uploads stored outside wwwroot.</summary>
public sealed class StorageOptions
{
    public const string SectionName = "Storage";

    /// <summary>
    /// Root directory for uploaded files. Relative paths resolve under ContentRootPath (never wwwroot).
    /// </summary>
    [Required]
    public string RootPath { get; set; } = "App_Data/Uploads";

    /// <summary>Maximum allowed upload size in bytes (default 10 MB).</summary>
    [Range(1024, 104_857_600)]
    public long MaxFileSizeBytes { get; set; } = 10 * 1024 * 1024;
}
