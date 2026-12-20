namespace Site_Api_V2.Application.Common;

/// <summary>Standard paginated list envelope returned by V2 list endpoints.</summary>
/// <typeparam name="T">Item DTO type.</typeparam>
public sealed record PagedResult<T>(
    IReadOnlyList<T> Items,
    int TotalCount,
    int Page,
    int PageSize)
{
    /// <summary>Total number of pages based on <see cref="TotalCount"/> and <see cref="PageSize"/>.</summary>
    public int TotalPages => PageSize <= 0 ? 0 : (int)Math.Ceiling((double)TotalCount / PageSize);
}
