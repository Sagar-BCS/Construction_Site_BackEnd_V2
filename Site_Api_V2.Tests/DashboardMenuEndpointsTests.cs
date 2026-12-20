using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Site_Api_V2.Application.DTOs;
using Site_Api_V2.Domain.Entities;
using Site_Api_V2.Tests.TestInfrastructure;

namespace Site_Api_V2.Tests;

public sealed class DashboardMenuEndpointsTests
{
    [Fact]
    public async Task GetMenu_Unauthenticated_Returns401()
    {
        using var factory = new SiteApiWebApplicationFactory();
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/api/v2/dashboard/menu");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Theory]
    [InlineData("SuperAdmin", new[] { "/dashboard", "/attendance", "/sites", "/users", "/workers", "/contractors", "/stocks", "/machinery", "/reports", "/expenses", "/salary-slips", "/settings", "/superadmin-audit" })]
    [InlineData("Admin", new[] { "/dashboard", "/attendance", "/sites", "/users", "/workers", "/contractors", "/stocks", "/machinery", "/reports", "/expenses", "/salary-slips", "/settings" })]
    [InlineData("Manager", new[] { "/dashboard", "/attendance", "/sites", "/workers", "/contractors", "/stocks", "/machinery", "/reports", "/expenses", "/salary-slips", "/settings" })]
    [InlineData("Supervisor", new[] { "/dashboard", "/attendance", "/workers", "/contractors", "/stocks", "/machinery", "/expenses", "/salary-slips", "/settings" })]
    [InlineData("Employee", new[] { "/dashboard", "/attendance", "/expenses", "/salary-slips", "/settings" })]
    public async Task GetMenu_FiltersExactCsvRolesOrdersByDisplayOrderAndGroupsByGroupName(
        string role,
        string[] expectedRoutes)
    {
        using var factory = new SiteApiWebApplicationFactory();
        var passwordHash = factory.HashV2Password("MenuPass1");

        await factory.SeedAsync(db =>
        {
            db.UserDetails.Add(new UserDetail
            {
                Id = $"usr-{role.ToLowerInvariant()}",
                FullName = $"{role} User",
                ContactNumber = "9000000010",
                Email = $"{role.ToLowerInvariant()}@site.local",
                Role = role,
                Status = "Active",
                Password = passwordHash
            });

            db.MenuItems.AddRange(
                new MenuItem { Title = "Settings", Route = "/settings", Icon = "settings", Roles = "SuperAdmin,Admin,Manager,Supervisor,Employee", DisplayOrder = 12, GroupName = "System", IsActive = true },
                new MenuItem { Title = "Dashboard", Route = "/dashboard", Icon = "layout-dashboard", Roles = "SuperAdmin,Admin,Manager,Supervisor,Employee", DisplayOrder = 1, GroupName = "Daily Ops", IsActive = true },
                new MenuItem { Title = "Attendance", Route = "/attendance", Icon = "calendar-check", Roles = "SuperAdmin,Admin,Manager,Supervisor,Employee", DisplayOrder = 2, GroupName = "Daily Ops", IsActive = true },
                new MenuItem { Title = "Sites", Route = "/sites", Icon = "building-2", Roles = "SuperAdmin,Admin,Manager", DisplayOrder = 3, GroupName = "Management", IsActive = true },
                new MenuItem { Title = "Users", Route = "/users", Icon = "users", Roles = "SuperAdmin,Admin", DisplayOrder = 4, GroupName = "Management", IsActive = true },
                new MenuItem { Title = "Workers", Route = "/workers", Icon = "hard-hat", Roles = "SuperAdmin,Admin,Manager,Supervisor", DisplayOrder = 5, GroupName = "Management", IsActive = true },
                new MenuItem { Title = "Contractors", Route = "/contractors", Icon = "briefcase", Roles = "SuperAdmin,Admin,Manager,Supervisor", DisplayOrder = 6, GroupName = "Management", IsActive = true },
                new MenuItem { Title = "Stocks", Route = "/stocks", Icon = "package", Roles = "SuperAdmin,Admin,Manager,Supervisor", DisplayOrder = 7, GroupName = "Management", IsActive = true },
                new MenuItem { Title = "Machinery", Route = "/machinery", Icon = "tractor", Roles = "SuperAdmin,Admin,Manager,Supervisor", DisplayOrder = 8, GroupName = "Equipment", IsActive = true },
                new MenuItem { Title = "Machinery Reports", Route = "/reports", Icon = "bar-chart-3", Roles = "SuperAdmin,Admin,Manager", DisplayOrder = 9, GroupName = "Finance & Reports", IsActive = true },
                new MenuItem { Title = "Expenses", Route = "/expenses", Icon = "receipt", Roles = "SuperAdmin,Admin,Manager,Supervisor,Employee", DisplayOrder = 10, GroupName = "Finance & Reports", IsActive = true },
                new MenuItem { Title = "Salary Slips", Route = "/salary-slips", Icon = "file-text", Roles = "SuperAdmin,Admin,Manager,Supervisor,Employee", DisplayOrder = 11, GroupName = "Finance & Reports", IsActive = true },
                // Verifies exact CSV matching: "Admin" must NOT match "SuperAdmin"
                new MenuItem { Title = "SuperAdmin Audit", Route = "/superadmin-audit", Icon = "shield", Roles = "SuperAdmin", DisplayOrder = 13, GroupName = "System", IsActive = true },
                // Inactive items must never be returned
                new MenuItem { Title = "Leave", Route = "/leave", Icon = "calendar-off", Roles = "SuperAdmin,Admin,Manager,Supervisor,Employee", DisplayOrder = 99, GroupName = "System", IsActive = false }
            );
        });

        using var client = factory.CreateClient();
        var loginResp = await client.PostAsJsonAsync("/api/v2/auth/login", new LoginRequest
        {
            Email = $"{role.ToLowerInvariant()}@site.local",
            Password = "MenuPass1"
        });
        var loginBody = await loginResp.Content.ReadFromJsonAsync<LoginResponse>();
        Assert.NotNull(loginBody);

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", loginBody.Token);
        var menuResp = await client.GetAsync("/api/v2/dashboard/menu");

        Assert.Equal(HttpStatusCode.OK, menuResp.StatusCode);

        var groups = await menuResp.Content.ReadFromJsonAsync<List<MenuGroupResponse>>();
        Assert.NotNull(groups);

        var actualRoutes = groups.SelectMany(g => g.Items).Select(i => i.Route).ToArray();
        Assert.Equal(expectedRoutes, actualRoutes);
        Assert.DoesNotContain("/leave", actualRoutes);

        // Verify groups themselves are ordered by DisplayOrder
        var groupOrders = groups.Select(g => g.DisplayOrder).ToArray();
        Assert.Equal(groupOrders.OrderBy(x => x).ToArray(), groupOrders);
    }
}
