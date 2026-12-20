using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Site_Api_V2.Application.DTOs;
using Site_Api_V2.Application.Interfaces;
using Site_Api_V2.Infrastructure.Persistence;

namespace Site_Api_V2.Application.Services;

/// <summary>Loads active navigation items from dbo.MenuItems with exact CSV role filtering and IMemoryCache caching.</summary>
public sealed class MenuService(
    AppDbContext dbContext,
    IMemoryCache cache) : IMenuService
{
    private static readonly TimeSpan CacheDuration = TimeSpan.FromMinutes(10);

    public async Task<IReadOnlyList<MenuGroupResponse>> GetMenuForRoleAsync(
        string role,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(role))
        {
            return [];
        }

        var normalizedRole = role.Trim();
        var cacheKey = $"dashboard:menu:v2:{normalizedRole.ToUpperInvariant()}";

        var cached = await cache.GetOrCreateAsync(cacheKey, async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = CacheDuration;

            var activeItems = await dbContext.MenuItems
                .AsNoTracking()
                .Where(m => m.IsActive)
                .OrderBy(m => m.DisplayOrder)
                .ThenBy(m => m.Id)
                .Select(m => new
                {
                    m.Id,
                    m.Title,
                    m.Route,
                    m.Icon,
                    m.Roles,
                    m.DisplayOrder,
                    m.GroupName
                })
                .ToListAsync(cancellationToken)
                .ConfigureAwait(false);

            var roleItems = activeItems
                .Where(m => HasExactRole(m.Roles, normalizedRole))
                .Select(m => new MenuItemResponse(
                    m.Id,
                    m.Title,
                    m.Route,
                    m.Icon,
                    m.DisplayOrder,
                    string.IsNullOrWhiteSpace(m.GroupName) ? "General" : m.GroupName.Trim()))
                .ToList();

            return (IReadOnlyList<MenuGroupResponse>)roleItems
                .GroupBy(i => i.GroupName, StringComparer.OrdinalIgnoreCase)
                .Select(g => new MenuGroupResponse(
                    g.Key,
                    g.Min(i => i.DisplayOrder),
                    g.OrderBy(i => i.DisplayOrder).ThenBy(i => i.Id).ToList()))
                .OrderBy(g => g.DisplayOrder)
                .ToList();
        }).ConfigureAwait(false);

        return cached ?? [];
    }

    private static bool HasExactRole(string rolesCsv, string targetRole)
    {
        if (string.IsNullOrWhiteSpace(rolesCsv))
        {
            return false;
        }

        var allowedRoles = rolesCsv.Split(
            ',',
            StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);

        return allowedRoles.Contains(targetRole, StringComparer.OrdinalIgnoreCase);
    }
}
