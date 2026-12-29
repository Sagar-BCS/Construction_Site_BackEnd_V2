using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc;
using Site_Api_V2.Application.Common;
using Site_Api_V2.Application.DTOs;
using Site_Api_V2.Domain.Entities;
using Site_Api_V2.Domain.Enums;
using Site_Api_V2.Tests.TestInfrastructure;

namespace Site_Api_V2.Tests;

public sealed class SitesEndpointsTests
{
    [Fact]
    public async Task SitesCrudAndFilters_RoleGuardsAndPaginationWorkCorrectly()
    {
        using var factory = new SiteApiWebApplicationFactory();
        var pw = factory.HashV2Password("Pass1234!");

        await factory.SeedAsync(db => db.UserDetails.AddRange(
            new UserDetail { Id = "admin-1", FullName = "Admin One", ContactNumber = "9000000011", Email = "admin@site.local", Role = "Admin", Status = "Active", Password = pw },
            new UserDetail { Id = "sup-1", FullName = "Supervisor One", ContactNumber = "9000000012", Email = "sup1@site.local", Role = "Supervisor", Status = "Active", Password = pw },
            new UserDetail { Id = "emp-1", FullName = "Employee One", ContactNumber = "9000000013", Email = "emp1@site.local", Role = "Employee", Status = "Active", Password = pw }
        ));

        using var empClient = await AuthenticatedClientAsync(factory, "emp1@site.local", "Pass1234!");
        var forbiddenCreate = await empClient.PostAsJsonAsync("/api/v2/sites", new CreateSiteRequest
        {
            SiteName = "Blocked Site",
            Location = "Mumbai"
        });
        Assert.Equal(HttpStatusCode.Forbidden, forbiddenCreate.StatusCode);

        using var adminClient = await AuthenticatedClientAsync(factory, "admin@site.local", "Pass1234!");

        // Create two sites (one with Maps coordinates + Supervisor)
        var createResp1 = await adminClient.PostAsJsonAsync("/api/v2/sites", new CreateSiteRequest
        {
            SiteName = "Alpha Tower",
            Location = "Mumbai West",
            GoogleMapsUrl = "https://www.google.com/maps/@19.076000,72.877700,15z",
            SupervisorId = "sup-1"
        });
        Assert.Equal(HttpStatusCode.Created, createResp1.StatusCode);
        Assert.NotNull(createResp1.Headers.Location);
        var site1 = await createResp1.Content.ReadFromJsonAsync<SiteDetailResponse>();
        Assert.NotNull(site1);
        Assert.Equal(19.076000m, site1.Latitude);
        Assert.Equal(72.877700m, site1.Longitude);
        Assert.Equal("sup-1", site1.SupervisorId);
        Assert.Equal("Supervisor One", site1.SupervisorName);

        var createResp2 = await adminClient.PostAsJsonAsync("/api/v2/sites", new CreateSiteRequest
        {
            SiteName = "Beta Bridge",
            Location = "Pune East"
        });
        Assert.Equal(HttpStatusCode.Created, createResp2.StatusCode);
        var site2 = await createResp2.Content.ReadFromJsonAsync<SiteDetailResponse>();
        Assert.NotNull(site2);

        // Deactivate site2
        var statusResp = await adminClient.PatchAsJsonAsync(
            $"/api/v2/sites/{site2.SiteId}/status",
            new UpdateSiteStatusRequest { IsActive = false });
        Assert.Equal(HttpStatusCode.OK, statusResp.StatusCode);
        var updatedSite2 = await statusResp.Content.ReadFromJsonAsync<SiteDetailResponse>();
        Assert.NotNull(updatedSite2);
        Assert.False(updatedSite2.IsActive);

        // Filter isActive=true & search=Alpha
        var filtered = await adminClient.GetFromJsonAsync<PagedResult<SiteListItemResponse>>(
            "/api/v2/sites?page=1&pageSize=10&isActive=true&search=Alpha");
        Assert.NotNull(filtered);
        Assert.Single(filtered.Items);
        Assert.Equal("Alpha Tower", filtered.Items[0].SiteName);

        // Filter isActive=false
        var inactive = await adminClient.GetFromJsonAsync<PagedResult<SiteListItemResponse>>(
            "/api/v2/sites?page=1&pageSize=10&isActive=false");
        Assert.NotNull(inactive);
        Assert.Single(inactive.Items);
        Assert.Equal("Beta Bridge", inactive.Items[0].SiteName);

        // Supervisor's my-assigned returns only Alpha Tower
        using var supClient = await AuthenticatedClientAsync(factory, "sup1@site.local", "Pass1234!");
        var supAssigned = await supClient.GetFromJsonAsync<List<AssignedSiteResponse>>("/api/v2/sites/my-assigned");
        Assert.NotNull(supAssigned);
        Assert.Single(supAssigned);
        Assert.Equal(site1.SiteId, supAssigned[0].SiteId);
    }

    [Fact]
    public async Task UpdateSiteUsers_EnforcesMaxOneSupervisorAndMaxOneManager_WhileAllowingMultiSiteManager()
    {
        using var factory = new SiteApiWebApplicationFactory();
        var pw = factory.HashV2Password("Pass1234!");

        await factory.SeedAsync(db =>
        {
            db.UserDetails.AddRange(
                new UserDetail { Id = "admin-1", FullName = "Admin One", ContactNumber = "9000000021", Email = "admin@site.local", Role = "Admin", Status = "Active", Password = pw },
                new UserDetail { Id = "mgr-1", FullName = "Manager One", ContactNumber = "9000000022", Email = "mgr1@site.local", Role = "Manager", Status = "Active", Password = pw },
                new UserDetail { Id = "mgr-2", FullName = "Manager Two", ContactNumber = "9000000023", Email = "mgr2@site.local", Role = "Manager", Status = "Active", Password = pw },
                new UserDetail { Id = "sup-1", FullName = "Supervisor One", ContactNumber = "9000000024", Email = "sup1@site.local", Role = "Supervisor", Status = "Active", Password = pw },
                new UserDetail { Id = "sup-2", FullName = "Supervisor Two", ContactNumber = "9000000025", Email = "sup2@site.local", Role = "Supervisor", Status = "Active", Password = pw },
                new UserDetail { Id = "emp-1", FullName = "Employee One", ContactNumber = "9000000026", Email = "emp1@site.local", Role = "Employee", Status = "Active", Password = pw }
            );
            db.ConstructionSites.AddRange(
                new ConstructionSite { SiteId = 1, SiteName = "Site North", Location = "North", IsActive = true },
                new ConstructionSite { SiteId = 2, SiteName = "Site South", Location = "South", IsActive = true }
            );
        });

        using var adminClient = await AuthenticatedClientAsync(factory, "admin@site.local", "Pass1234!");

        // >1 Supervisor rejected with 409 Conflict
        var twoSupervisorsResp = await adminClient.PutAsJsonAsync(
            "/api/v2/sites/1/users",
            new UpdateSiteUsersRequest { UserIds = ["sup-1", "sup-2"] });
        Assert.Equal(HttpStatusCode.Conflict, twoSupervisorsResp.StatusCode);
        var supProblem = await twoSupervisorsResp.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(supProblem);
        Assert.Equal("sites.supervisor_limit_exceeded", supProblem.Title);

        // >1 Manager rejected with 409 Conflict
        var twoManagersResp = await adminClient.PutAsJsonAsync(
            "/api/v2/sites/1/users",
            new UpdateSiteUsersRequest { UserIds = ["mgr-1", "mgr-2"] });
        Assert.Equal(HttpStatusCode.Conflict, twoManagersResp.StatusCode);
        var mgrProblem = await twoManagersResp.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(mgrProblem);
        Assert.Equal("sites.manager_limit_exceeded", mgrProblem.Title);

        // Assign mgr-1 + sup-1 + emp-1 to Site 1
        var assignSite1 = await adminClient.PutAsJsonAsync(
            "/api/v2/sites/1/users",
            new UpdateSiteUsersRequest { UserIds = ["mgr-1", "sup-1", "emp-1"] });
        Assert.Equal(HttpStatusCode.OK, assignSite1.StatusCode);

        // Manager mgr-1 must remain available for Site 2 (multi-site Manager)
        var site2Users = await adminClient.GetFromJsonAsync<SiteUserAssignmentsResponse>("/api/v2/sites/2/users");
        Assert.NotNull(site2Users);
        Assert.Contains(site2Users.AvailableUsers, u => u.Id == "mgr-1");

        // Assign mgr-1 + sup-1 (transferred from Site 1) to Site 2
        var assignSite2 = await adminClient.PutAsJsonAsync(
            "/api/v2/sites/2/users",
            new UpdateSiteUsersRequest { UserIds = ["mgr-1", "sup-1"] });
        Assert.Equal(HttpStatusCode.OK, assignSite2.StatusCode);

        // Verify mgr-1 now oversees BOTH Site 1 and Site 2 via /my-assigned
        using var mgrClient = await AuthenticatedClientAsync(factory, "mgr1@site.local", "Pass1234!");
        var mgrSites = await mgrClient.GetFromJsonAsync<List<AssignedSiteResponse>>("/api/v2/sites/my-assigned");
        Assert.NotNull(mgrSites);
        Assert.Equal(2, mgrSites.Count);
        Assert.Contains(mgrSites, s => s.SiteId == 1);
        Assert.Contains(mgrSites, s => s.SiteId == 2);

        // Verify sup-1 was transferred cleanly off Site 1
        var site1Detail = await adminClient.GetFromJsonAsync<SiteDetailResponse>("/api/v2/sites/1");
        Assert.NotNull(site1Detail);
        Assert.Null(site1Detail.SupervisorId);
        Assert.Equal("mgr-1", site1Detail.ManagerId);
    }

    [Fact]
    public async Task UpdateSiteWorkers_DeduplicatesAndRejectsInvalidIds()
    {
        using var factory = new SiteApiWebApplicationFactory();
        var pw = factory.HashV2Password("Pass1234!");

        await factory.SeedAsync(db =>
        {
            db.UserDetails.Add(new UserDetail
            {
                Id = "mgr-1",
                FullName = "Manager One",
                ContactNumber = "9000000031",
                Email = "mgr@site.local",
                Role = "Manager",
                Status = "Active",
                Password = pw
            });
            db.ConstructionSites.Add(new ConstructionSite
            {
                SiteId = 1,
                SiteName = "Worker Test Site",
                Location = "Delhi",
                IsActive = true
            });
            db.Workers.AddRange(
                new Worker
                {
                    WorkerId = 10,
                    Name = "Worker Ten",
                    DateOfBirth = new DateOnly(1995, 5, 1),
                    PhoneNumber = "9000000081",
                    WorkerCategory = WorkerCategory.Skilled,
                    IsActive = true
                },
                new Worker
                {
                    WorkerId = 25,
                    Name = "Worker TwentyFive",
                    DateOfBirth = new DateOnly(1992, 8, 15),
                    PhoneNumber = "9000000082",
                    WorkerCategory = WorkerCategory.Unskilled,
                    IsActive = true
                }
            );
        });

        using var mgrClient = await AuthenticatedClientAsync(factory, "mgr@site.local", "Pass1234!");

        // Invalid worker ID <= 0 -> 400
        var invalidResp = await mgrClient.PutAsJsonAsync(
            "/api/v2/sites/1/workers",
            new UpdateSiteWorkersRequest { WorkerIds = [10, 0] });
        Assert.Equal(HttpStatusCode.BadRequest, invalidResp.StatusCode);

        // Duplicate worker IDs deduplicated cleanly -> [10, 25]
        var validResp = await mgrClient.PutAsJsonAsync(
            "/api/v2/sites/1/workers",
            new UpdateSiteWorkersRequest { WorkerIds = [25, 10, 25] });
        Assert.Equal(HttpStatusCode.OK, validResp.StatusCode);

        var workersBody = await validResp.Content.ReadFromJsonAsync<SiteWorkerAssignmentsResponse>();
        Assert.NotNull(workersBody);
        Assert.Equal(new[] { 10, 25 }, workersBody.AssignedWorkerIds);
    }

    private static async Task<HttpClient> AuthenticatedClientAsync(
        SiteApiWebApplicationFactory factory,
        string email,
        string password)
    {
        var client = factory.CreateClient();
        var loginResp = await client.PostAsJsonAsync("/api/v2/auth/login", new LoginRequest
        {
            Email = email,
            Password = password
        });
        loginResp.EnsureSuccessStatusCode();
        var login = await loginResp.Content.ReadFromJsonAsync<LoginResponse>();
        Assert.NotNull(login);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", login.Token);
        return client;
    }
}
