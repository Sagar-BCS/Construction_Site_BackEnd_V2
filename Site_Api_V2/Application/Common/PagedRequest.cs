using System.ComponentModel.DataAnnotations;

namespace Site_Api_V2.Application.Common;

/// <summary>Standard pagination request parameters.</summary>
public sealed record PagedRequest
{
    private const int MaxPageSize = 100;

    /// <summary>1-based page number.</summary>
    [Range(1, int.MaxValue)]
    public int Page { get; init; } = 1;

    private readonly int _pageSize = 20;

    /// <summary>Number of items per page (1 to 100).</summary>
    [Range(1, MaxPageSize)]
    public int PageSize
    {
        get => _pageSize;
        init => _pageSize = value > MaxPageSize ? MaxPageSize : value < 1 ? 1 : value;
    }

    /// <summary>Optional search term.</summary>
    public string? Search { get; init; }
}
