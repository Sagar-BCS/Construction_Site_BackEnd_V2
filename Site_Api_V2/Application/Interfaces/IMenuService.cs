using Site_Api_V2.Application.DTOs;

namespace Site_Api_V2.Application.Interfaces;

/// <summary>Provides role-filtered, grouped, cached navigation menus.</summary>
public interface IMenuService
{
    Task<IReadOnlyList<MenuGroupResponse>> GetMenuForRoleAsync(string role, CancellationToken cancellationToken = default);
}
