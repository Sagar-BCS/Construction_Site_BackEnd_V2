using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc;
using Site_Api_V2.Application.DTOs;
using Site_Api_V2.Domain.Entities;
using Site_Api_V2.Tests.TestInfrastructure;

namespace Site_Api_V2.Tests;

public sealed class DashboardSummaryAndScheduleTests
{
    [Fact]
    public async Task GetSummary_SupervisorWithAssignedSite_ReturnsPrimarySiteCrewAndThreeDaySchedule()
    {
        using var factory = new SiteApiWebApplicationFactory();
        var pw = factory.HashV2Password("Pass1234!");
        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        await factory.SeedAsync(db =>
        {
            db.UserDetails.Add(new UserDetail
            {
                Id = "sup-1",
                FullName = "Supervisor One",
                ContactNumber = "9000000101",
                Email = "sup1@site.local",
                Role = "Supervisor",
                Status = "Active",
                Password = pw
            });
            db.ConstructionSites.Add(new ConstructionSite
            {
                SiteId = 1,
                SiteName = "Metro Phase 2",
                Location = "Pune",
                Description = "Foundation rebar pouring",
                GoogleMapsUrl = "https://maps.google.com/?q=18.5204,73.8567",
                SupervisorId = "sup-1",
                IsActive = true
            });
            db.WorkerSiteAssignments.AddRange(
                new WorkerSiteAssignment { WorkerId = 1, SiteId = 1 },
                new WorkerSiteAssignment { WorkerId = 2, SiteId = 1 },
                new WorkerSiteAssignment { WorkerId = 3, SiteId = 1 }
            );
            db.WorkSchedules.AddRange(
                new WorkSchedule { SiteId = 1, ScheduleDate = today.AddDays(-1), StartTime = new TimeOnly(8, 0), EndTime = new TimeOnly(17, 0) },
                new WorkSchedule { SiteId = 1, ScheduleDate = today, StartTime = new TimeOnly(8, 0), EndTime = new TimeOnly(17, 0) },
                new WorkSchedule { SiteId = 1, ScheduleDate = today.AddDays(1), StartTime = new TimeOnly(8, 0), EndTime = new TimeOnly(12, 0) },
                new WorkSchedule { SiteId = 1, ScheduleDate = today.AddDays(3), StartTime = new TimeOnly(8, 0), EndTime = new TimeOnly(17, 0) }
            );
        });

        using var supClient = await AuthenticatedClientAsync(factory, "sup1@site.local", "Pass1234!");
        var summary = await supClient.GetFromJsonAsync<DashboardSummaryResponse>("/api/v2/dashboard/summary");

        Assert.NotNull(summary);
        Assert.Equal("Supervisor", summary.Role);
        Assert.False(summary.IsManagementView);
        Assert.Null(summary.ManagementOverview);
        Assert.NotNull(summary.PrimarySite);
        Assert.Equal(1, summary.PrimarySite.SiteId);
        Assert.Equal("Metro Phase 2", summary.PrimarySite.SiteName);
        Assert.Equal("Supervisor One", summary.PrimarySite.SupervisorName);
        Assert.Equal("Foundation rebar pouring", summary.PrimarySite.TodayWork);
        Assert.Equal(3, summary.PrimarySite.CrewCount);

        // 3-day window today..today+2 excludes yesterday and +3
        Assert.Equal(2, summary.ScheduleDays.Count);
        Assert.Equal(today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture), summary.ScheduleDays[0].ScheduleDate);
        Assert.Equal("08:00", summary.ScheduleDays[0].StartTime);
        Assert.Equal("17:00", summary.ScheduleDays[0].EndTime);
        Assert.Equal("NotImplemented", summary.TodayAttendance.Status);
    }

    [Fact]
    public async Task GetSummary_UnassignedEmployee_Returns200GracefullyWithNullPrimarySite()
    {
        using var factory = new SiteApiWebApplicationFactory();
        var pw = factory.HashV2Password("Pass1234!");

        await factory.SeedAsync(db => db.UserDetails.Add(new UserDetail
        {
            Id = "emp-unassigned",
            FullName = "Unassigned Employee",
            ContactNumber = "9000000102",
            Email = "emp@site.local",
            Role = "Employee",
            Status = "Active",
            Password = pw
        }));

        using var empClient = await AuthenticatedClientAsync(factory, "emp@site.local", "Pass1234!");
        var resp = await empClient.GetAsync("/api/v2/dashboard/summary");

        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
        var summary = await resp.Content.ReadFromJsonAsync<DashboardSummaryResponse>();
        Assert.NotNull(summary);
        Assert.False(summary.IsManagementView);
        Assert.Null(summary.PrimarySite);
        Assert.Empty(summary.ScheduleDays);
    }

    [Fact]
    public async Task GetSummary_ManagerAndAdmin_ReturnRoleScopedManagementOverviews()
    {
        using var factory = new SiteApiWebApplicationFactory();
        var pw = factory.HashV2Password("Pass1234!");
        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        await factory.SeedAsync(db =>
        {
            db.UserDetails.AddRange(
                new UserDetail { Id = "admin-1", FullName = "Admin One", ContactNumber = "9000000103", Email = "admin@site.local", Role = "Admin", Status = "Active", Password = pw },
                new UserDetail { Id = "mgr-1", FullName = "Manager One", ContactNumber = "9000000104", Email = "mgr1@site.local", Role = "Manager", Status = "Active", Password = pw }
            );
            db.ConstructionSites.AddRange(
                new ConstructionSite { SiteId = 1, SiteName = "Site A", Location = "North", IsActive = true },
                new ConstructionSite { SiteId = 2, SiteName = "Site B", Location = "South", IsActive = true },
                new ConstructionSite { SiteId = 3, SiteName = "Site Inactive", Location = "West", IsActive = false }
            );
            db.UserSiteAssignments.Add(new UserSiteAssignment { UserId = "mgr-1", SiteId = 1 });
            db.WorkerSiteAssignments.AddRange(
                new WorkerSiteAssignment { WorkerId = 1, SiteId = 1 },
                new WorkerSiteAssignment { WorkerId = 2, SiteId = 1 },
                new WorkerSiteAssignment { WorkerId = 3, SiteId = 2 }
            );
            db.WorkSchedules.Add(new WorkSchedule
            {
                SiteId = 1,
                ScheduleDate = today,
                StartTime = new TimeOnly(8, 0),
                EndTime = new TimeOnly(17, 0)
            });
        });

        using var mgrClient = await AuthenticatedClientAsync(factory, "mgr1@site.local", "Pass1234!");
        var mgrSummary = await mgrClient.GetFromJsonAsync<DashboardSummaryResponse>("/api/v2/dashboard/summary");
        Assert.NotNull(mgrSummary);
        Assert.True(mgrSummary.IsManagementView);
        Assert.NotNull(mgrSummary.ManagementOverview);
        Assert.Equal(1, mgrSummary.ManagementOverview.ActiveSitesCount);
        Assert.Equal(2, mgrSummary.ManagementOverview.TotalAssignedCrewCount);
        Assert.Single(mgrSummary.ManagementOverview.SiteSummaries);
        Assert.NotNull(mgrSummary.ManagementOverview.SiteSummaries[0].TodaySchedule);

        using var adminClient = await AuthenticatedClientAsync(factory, "admin@site.local", "Pass1234!");
        var adminSummary = await adminClient.GetFromJsonAsync<DashboardSummaryResponse>("/api/v2/dashboard/summary");
        Assert.NotNull(adminSummary);
        Assert.True(adminSummary.IsManagementView);
        Assert.NotNull(adminSummary.ManagementOverview);
        Assert.Equal(2, adminSummary.ManagementOverview.ActiveSitesCount);
        Assert.Equal(3, adminSummary.ManagementOverview.TotalAssignedCrewCount);
        Assert.Equal(0, adminSummary.ManagementOverview.ActiveMachinerySessionsCount);
        Assert.Equal(0, adminSummary.ManagementOverview.PendingExpenseApprovalsCount);
        Assert.Equal(0, adminSummary.ManagementOverview.PendingStockRequestsCount);
    }

    [Fact]
    public async Task ScheduleEndpoints_CreateGetConflictAndRoleGuardsWork()
    {
        using var factory = new SiteApiWebApplicationFactory();
        var pw = factory.HashV2Password("Pass1234!");
        var today = DateOnly.FromDateTime(DateTime.UtcNow).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

        await factory.SeedAsync(db =>
        {
            db.UserDetails.AddRange(
                new UserDetail { Id = "sup-1", FullName = "Sup One", ContactNumber = "9000000105", Email = "sup1@site.local", Role = "Supervisor", Status = "Active", Password = pw },
                new UserDetail { Id = "emp-1", FullName = "Emp One", ContactNumber = "9000000106", Email = "emp1@site.local", Role = "Employee", Status = "Active", Password = pw }
            );
            db.ConstructionSites.AddRange(
                new ConstructionSite { SiteId = 1, SiteName = "Site 1", Location = "Loc 1", SupervisorId = "sup-1", IsActive = true },
                new ConstructionSite { SiteId = 2, SiteName = "Site 2", Location = "Loc 2", IsActive = true }
            );
        });

        using var empClient = await AuthenticatedClientAsync(factory, "emp1@site.local", "Pass1234!");
        var forbidden = await empClient.PostAsJsonAsync("/api/v2/dashboard/schedule", new CreateWorkScheduleRequest
        {
            SiteId = 1,
            ScheduleDate = today,
            StartTime = "08:00",
            EndTime = "17:00"
        });
        Assert.Equal(HttpStatusCode.Forbidden, forbidden.StatusCode);

        using var supClient = await AuthenticatedClientAsync(factory, "sup1@site.local", "Pass1234!");

        // Supervisor cannot post to unassigned Site 2
        var otherSiteForbidden = await supClient.PostAsJsonAsync("/api/v2/dashboard/schedule", new CreateWorkScheduleRequest
        {
            SiteId = 2,
            ScheduleDate = today,
            StartTime = "08:00",
            EndTime = "17:00"
        });
        Assert.Equal(HttpStatusCode.Forbidden, otherSiteForbidden.StatusCode);

        // Create schedule for assigned Site 1 (siteId omitted)
        var createResp = await supClient.PostAsJsonAsync("/api/v2/dashboard/schedule", new CreateWorkScheduleRequest
        {
            ScheduleDate = today,
            StartTime = "08:00",
            EndTime = "17:00"
        });
        Assert.Equal(HttpStatusCode.Created, createResp.StatusCode);

        // Duplicate schedule for same site + date -> 409 Conflict
        var conflictResp = await supClient.PostAsJsonAsync("/api/v2/dashboard/schedule", new CreateWorkScheduleRequest
        {
            ScheduleDate = today,
            StartTime = "09:00",
            EndTime = "18:00"
        });
        Assert.Equal(HttpStatusCode.Conflict, conflictResp.StatusCode);

        var list = await supClient.GetFromJsonAsync<List<WorkScheduleItemResponse>>("/api/v2/dashboard/schedule?days=3");
        Assert.NotNull(list);
        Assert.Single(list);
        Assert.Equal("08:00", list[0].StartTime);
        Assert.Equal("17:00", list[0].EndTime);
    }

    [Fact]
    public async Task SchedulePresetsEndpoints_CrudResetAndDefaultGuardWork()
    {
        using var factory = new SiteApiWebApplicationFactory();
        var pw = factory.HashV2Password("Pass1234!");

        await factory.SeedAsync(db => db.UserDetails.AddRange(
            new UserDetail { Id = "sup-1", FullName = "Sup One", ContactNumber = "9000000107", Email = "sup1@site.local", Role = "Supervisor", Status = "Active", Password = pw },
            new UserDetail { Id = "sup-2", FullName = "Sup Two", ContactNumber = "9000000108", Email = "sup2@site.local", Role = "Supervisor", Status = "Active", Password = pw }
        ));

        using var sup1Client = await AuthenticatedClientAsync(factory, "sup1@site.local", "Pass1234!");

        // GET seeds/returns the 4 global defaults
        var defaults = await sup1Client.GetFromJsonAsync<List<SchedulePresetResponse>>("/api/v2/dashboard/schedule-presets");
        Assert.NotNull(defaults);
        Assert.Equal(4, defaults.Count);
        Assert.Equal(new[] { "Whole Day", "Morning", "Afternoon", "Evening" }, defaults.Select(d => d.Label).ToArray());
        Assert.All(defaults, d => Assert.True(d.IsDefault));

        // Guard: deleting a default preset returns 409 Conflict
        var deleteDefaultResp = await sup1Client.DeleteAsync($"/api/v2/dashboard/schedule-presets/{defaults[0].PresetId}");
        Assert.Equal(HttpStatusCode.Conflict, deleteDefaultResp.StatusCode);
        var defaultProblem = await deleteDefaultResp.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(defaultProblem);
        Assert.Equal("dashboard.preset_default_protected", defaultProblem.Title);

        // Create custom preset
        var createResp = await sup1Client.PostAsJsonAsync("/api/v2/dashboard/schedule-presets", new CreateSchedulePresetRequest
        {
            Label = "Night Concrete",
            StartTime = "20:00",
            EndTime = "23:30"
        });
        Assert.Equal(HttpStatusCode.Created, createResp.StatusCode);
        var created = await createResp.Content.ReadFromJsonAsync<SchedulePresetResponse>();
        Assert.NotNull(created);
        Assert.False(created.IsDefault);
        Assert.Equal("sup-1", created.UserId);

        // Other supervisor cannot update or delete sup-1's custom preset
        using var sup2Client = await AuthenticatedClientAsync(factory, "sup2@site.local", "Pass1234!");
        var forbiddenUpdate = await sup2Client.PutAsJsonAsync(
            $"/api/v2/dashboard/schedule-presets/{created.PresetId}",
            new UpdateSchedulePresetRequest { Label = "Hijack", StartTime = "09:00", EndTime = "10:00" });
        Assert.Equal(HttpStatusCode.Forbidden, forbiddenUpdate.StatusCode);

        // Owner updates custom preset
        var updateResp = await sup1Client.PutAsJsonAsync(
            $"/api/v2/dashboard/schedule-presets/{created.PresetId}",
            new UpdateSchedulePresetRequest { Label = "Late Pour", StartTime = "19:00", EndTime = "23:00" });
        Assert.Equal(HttpStatusCode.OK, updateResp.StatusCode);
        var updated = await updateResp.Content.ReadFromJsonAsync<SchedulePresetResponse>();
        Assert.NotNull(updated);
        Assert.Equal("Late Pour", updated.Label);

        // Reset removes sup-1's custom presets and keeps the 4 defaults
        var resetResp = await sup1Client.PostAsync("/api/v2/dashboard/schedule-presets/reset", null);
        Assert.Equal(HttpStatusCode.OK, resetResp.StatusCode);
        var afterReset = await resetResp.Content.ReadFromJsonAsync<List<SchedulePresetResponse>>();
        Assert.NotNull(afterReset);
        Assert.Equal(4, afterReset.Count);
        Assert.DoesNotContain(afterReset, p => p.Label == "Late Pour");

        // Also test explicit DELETE 204 on a newly created custom preset
        var create2 = await sup1Client.PostAsJsonAsync("/api/v2/dashboard/schedule-presets", new CreateSchedulePresetRequest
        {
            Label = "Temp Shift",
            StartTime = "06:00",
            EndTime = "10:00"
        });
        var created2 = await create2.Content.ReadFromJsonAsync<SchedulePresetResponse>();
        Assert.NotNull(created2);
        var delResp = await sup1Client.DeleteAsync($"/api/v2/dashboard/schedule-presets/{created2.PresetId}");
        Assert.Equal(HttpStatusCode.NoContent, delResp.StatusCode);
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
