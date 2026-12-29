using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc;
using Site_Api_V2.Application.DTOs;
using Site_Api_V2.Domain.Entities;
using Site_Api_V2.Tests.TestInfrastructure;

namespace Site_Api_V2.Tests;

public sealed class AttendanceEndpointsTests
{
    [Fact]
    public async Task Clock_EntryExitAndDoubleCheckoutConflict_UpdatesDashboardSummaryLive()
    {
        using var factory = new SiteApiWebApplicationFactory();
        var pw = factory.HashV2Password("Pass1234!");

        await factory.SeedAsync(db =>
        {
            db.UserDetails.Add(new UserDetail
            {
                Id = "emp-1",
                FullName = "Employee One",
                ContactNumber = "9000000201",
                Email = "emp1@site.local",
                Role = "Employee",
                Status = "Active",
                Password = pw
            });
            db.ConstructionSites.Add(new ConstructionSite
            {
                SiteId = 1,
                SiteName = "Tower One",
                Location = "Mumbai",
                IsActive = true
            });
            db.UserSiteAssignments.Add(new UserSiteAssignment { UserId = "emp-1", SiteId = 1 });
        });

        using var empClient = await AuthenticatedClientAsync(factory, "emp1@site.local", "Pass1234!");

        // Before clock-in: Dashboard shows NotMarked
        var initialSummary = await empClient.GetFromJsonAsync<DashboardSummaryResponse>("/api/v2/dashboard/summary");
        Assert.NotNull(initialSummary);
        Assert.Equal("NotMarked", initialSummary.TodayAttendance.Status);

        // First clock -> Checked In
        var checkInResp = await empClient.PostAsJsonAsync("/api/v2/attendance/clock", new ClockAttendanceRequest());
        Assert.Equal(HttpStatusCode.OK, checkInResp.StatusCode);
        var checkIn = await checkInResp.Content.ReadFromJsonAsync<AttendanceClockResponse>();
        Assert.NotNull(checkIn);
        Assert.Equal("Checked In", checkIn.Status);
        Assert.Equal(1, checkIn.SiteId);
        Assert.Equal("Tower One", checkIn.SiteName);
        Assert.Null(checkIn.ExitTime);

        // Dashboard reflects Checked In live
        var midSummary = await empClient.GetFromJsonAsync<DashboardSummaryResponse>("/api/v2/dashboard/summary");
        Assert.NotNull(midSummary);
        Assert.Equal("Checked In", midSummary.TodayAttendance.Status);
        Assert.NotNull(midSummary.TodayAttendance.EntryTime);
        Assert.Null(midSummary.TodayAttendance.ExitTime);

        // Explicit duplicate "entry" -> 409 Conflict
        var dupEntryResp = await empClient.PostAsJsonAsync("/api/v2/attendance/clock", new ClockAttendanceRequest { Action = "entry" });
        Assert.Equal(HttpStatusCode.Conflict, dupEntryResp.StatusCode);

        // Second clock -> Checked Out
        var checkOutResp = await empClient.PostAsJsonAsync("/api/v2/attendance/clock", new ClockAttendanceRequest { Notes = "Shift complete" });
        Assert.Equal(HttpStatusCode.OK, checkOutResp.StatusCode);
        var checkOut = await checkOutResp.Content.ReadFromJsonAsync<AttendanceClockResponse>();
        Assert.NotNull(checkOut);
        Assert.Equal("Checked Out", checkOut.Status);
        Assert.NotNull(checkOut.ExitTime);
        Assert.NotNull(checkOut.WorkedMinutes);
        Assert.Equal("Shift complete", checkOut.Notes);

        // Dashboard reflects Checked Out live
        var endSummary = await empClient.GetFromJsonAsync<DashboardSummaryResponse>("/api/v2/dashboard/summary");
        Assert.NotNull(endSummary);
        Assert.Equal("Checked Out", endSummary.TodayAttendance.Status);
        Assert.NotNull(endSummary.TodayAttendance.ExitTime);

        // Third clock (already checked out) -> 409 Conflict ProblemDetails
        var doubleCheckoutResp = await empClient.PostAsJsonAsync("/api/v2/attendance/clock", new ClockAttendanceRequest());
        Assert.Equal(HttpStatusCode.Conflict, doubleCheckoutResp.StatusCode);
        var problem = await doubleCheckoutResp.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(problem);
        Assert.Equal("attendance.already_checked_out", problem.Title);
    }

    [Fact]
    public async Task Clock_UnassignedUserOrExitBeforeEntry_Returns400ProblemDetails()
    {
        using var factory = new SiteApiWebApplicationFactory();
        var pw = factory.HashV2Password("Pass1234!");

        await factory.SeedAsync(db =>
        {
            db.UserDetails.AddRange(
                new UserDetail { Id = "emp-none", FullName = "No Site", ContactNumber = "9000000202", Email = "nosite@site.local", Role = "Employee", Status = "Active", Password = pw },
                new UserDetail { Id = "emp-2", FullName = "Assigned", ContactNumber = "9000000203", Email = "assigned@site.local", Role = "Employee", Status = "Active", Password = pw }
            );
            db.ConstructionSites.Add(new ConstructionSite { SiteId = 1, SiteName = "Site 1", Location = "Loc 1", IsActive = true });
            db.UserSiteAssignments.Add(new UserSiteAssignment { UserId = "emp-2", SiteId = 1 });
        });

        using var unassignedClient = await AuthenticatedClientAsync(factory, "nosite@site.local", "Pass1234!");
        var unassignedResp = await unassignedClient.PostAsJsonAsync("/api/v2/attendance/clock", new ClockAttendanceRequest());
        Assert.Equal(HttpStatusCode.BadRequest, unassignedResp.StatusCode);
        var unassignedProblem = await unassignedResp.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(unassignedProblem);
        Assert.Equal("attendance.no_assigned_site", unassignedProblem.Title);

        using var assignedClient = await AuthenticatedClientAsync(factory, "assigned@site.local", "Pass1234!");
        var exitFirstResp = await assignedClient.PostAsJsonAsync("/api/v2/attendance/clock", new ClockAttendanceRequest { Action = "exit" });
        Assert.Equal(HttpStatusCode.BadRequest, exitFirstResp.StatusCode);
        var exitProblem = await exitFirstResp.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(exitProblem);
        Assert.Equal("attendance.not_checked_in", exitProblem.Title);
    }

    [Fact]
    public async Task MyReport_SargableRangeAndMonthlyModes_ReturnScheduleComparisonAndHeatmapDays()
    {
        using var factory = new SiteApiWebApplicationFactory();
        var pw = factory.HashV2Password("Pass1234!");

        var day1 = new DateOnly(2026, 11, 10);
        var day2 = new DateOnly(2026, 11, 11);
        var day3 = new DateOnly(2026, 11, 12);

        await factory.SeedAsync(db =>
        {
            db.UserDetails.Add(new UserDetail
            {
                Id = "emp-rep",
                FullName = "Report User",
                ContactNumber = "9000000204",
                Email = "report@site.local",
                Role = "Employee",
                Status = "Active",
                Password = pw
            });
            db.ConstructionSites.Add(new ConstructionSite { SiteId = 1, SiteName = "Site Alpha", Location = "Pune", IsActive = true });
            db.UserSiteAssignments.Add(new UserSiteAssignment { UserId = "emp-rep", SiteId = 1 });
            db.WorkSchedules.AddRange(
                new WorkSchedule { SiteId = 1, ScheduleDate = day1, StartTime = new TimeOnly(8, 0), EndTime = new TimeOnly(16, 0) }, // 480m
                new WorkSchedule { SiteId = 1, ScheduleDate = day2, StartTime = new TimeOnly(8, 0), EndTime = new TimeOnly(16, 0) }, // 480m
                new WorkSchedule { SiteId = 1, ScheduleDate = day3, StartTime = new TimeOnly(8, 0), EndTime = new TimeOnly(16, 0) }  // 480m
            );
            db.AttendanceRecords.AddRange(
                new AttendanceRecord
                {
                    UserId = "emp-rep",
                    SiteId = 1,
                    AttendanceDate = day1,
                    EntryTime = new DateTime(2026, 11, 10, 8, 0, 0, DateTimeKind.Utc),
                    ExitTime = new DateTime(2026, 11, 10, 18, 0, 0, DateTimeKind.Utc), // 600m => 120m OT, intensity 4
                    Status = "Checked Out",
                    WorkedMinutes = 600
                },
                new AttendanceRecord
                {
                    UserId = "emp-rep",
                    SiteId = 1,
                    AttendanceDate = day2,
                    EntryTime = new DateTime(2026, 11, 11, 8, 0, 0, DateTimeKind.Utc),
                    ExitTime = new DateTime(2026, 11, 11, 11, 0, 0, DateTimeKind.Utc), // 180m (<50%) => intensity 1
                    Status = "Checked Out",
                    WorkedMinutes = 180
                }
            );
        });

        using var client = await AuthenticatedClientAsync(factory, "report@site.local", "Pass1234!");

        var rangeReport = await client.GetFromJsonAsync<AttendanceReportResponse>(
            "/api/v2/attendance/my-report?mode=range&startDate=2026-11-10&endDate=2026-11-12");

        Assert.NotNull(rangeReport);
        Assert.Equal("range", rangeReport.Mode);
        Assert.Equal(3, rangeReport.DailyRows.Count);
        Assert.Equal(3, rangeReport.HeatmapDays.Count);

        Assert.Equal(1440, rangeReport.Summary.TotalScheduledMinutes);
        Assert.Equal(780, rangeReport.Summary.TotalWorkedMinutes);
        Assert.Equal(120, rangeReport.Summary.TotalOvertimeMinutes);
        Assert.Equal(2, rangeReport.Summary.PresentDays);

        Assert.Equal(4, rangeReport.HeatmapDays[0].Intensity);
        Assert.Equal(1, rangeReport.HeatmapDays[1].Intensity);
        Assert.Equal(0, rangeReport.HeatmapDays[2].Intensity);
        Assert.Equal("Absent", rangeReport.HeatmapDays[2].Status);

        var monthlyReport = await client.GetFromJsonAsync<AttendanceReportResponse>(
            "/api/v2/attendance/my-report?mode=monthly&year=2026&month=11");
        Assert.NotNull(monthlyReport);
        Assert.Equal(30, monthlyReport.DailyRows.Count);
        Assert.Equal(30, monthlyReport.HeatmapDays.Count);
    }

    [Fact]
    public async Task TeamEndpoints_EnforceRoleAndSiteScoping_AndReturnSingleQueryAggregates()
    {
        using var factory = new SiteApiWebApplicationFactory();
        var pw = factory.HashV2Password("Pass1234!");
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var todayStr = today.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

        await factory.SeedAsync(db =>
        {
            db.UserDetails.AddRange(
                new UserDetail { Id = "admin-1", FullName = "Admin", ContactNumber = "9000000210", Email = "admin@site.local", Role = "Admin", Status = "Active", Password = pw },
                new UserDetail { Id = "mgr-1", FullName = "Manager", ContactNumber = "9000000211", Email = "mgr1@site.local", Role = "Manager", Status = "Active", Password = pw },
                new UserDetail { Id = "sup-1", FullName = "Sup One", ContactNumber = "9000000212", Email = "sup1@site.local", Role = "Supervisor", Status = "Active", Password = pw },
                new UserDetail { Id = "emp-1", FullName = "Emp One", ContactNumber = "9000000213", Email = "emp1@site.local", Role = "Employee", Status = "Active", Password = pw },
                new UserDetail { Id = "emp-2", FullName = "Emp Two", ContactNumber = "9000000214", Email = "emp2@site.local", Role = "Employee", Status = "Active", Password = pw }
            );
            db.ConstructionSites.AddRange(
                new ConstructionSite { SiteId = 1, SiteName = "Site One", Location = "North", SupervisorId = "sup-1", IsActive = true },
                new ConstructionSite { SiteId = 2, SiteName = "Site Two", Location = "South", IsActive = true }
            );
            db.UserSiteAssignments.AddRange(
                new UserSiteAssignment { UserId = "mgr-1", SiteId = 1 },
                new UserSiteAssignment { UserId = "sup-1", SiteId = 1 },
                new UserSiteAssignment { UserId = "emp-1", SiteId = 1 },
                new UserSiteAssignment { UserId = "emp-2", SiteId = 2 }
            );
            db.AttendanceRecords.Add(new AttendanceRecord
            {
                UserId = "emp-1",
                SiteId = 1,
                AttendanceDate = today,
                EntryTime = DateTime.UtcNow.AddHours(-2),
                Status = "Checked In"
            });
        });

        // Supervisor today
        using var supClient = await AuthenticatedClientAsync(factory, "sup1@site.local", "Pass1234!");
        var supToday = await supClient.GetFromJsonAsync<SupervisorTodayAttendanceResponse>("/api/v2/attendance/supervisor/today");
        Assert.NotNull(supToday);
        Assert.Equal(1, supToday.SiteId);
        Assert.Equal(1, supToday.PresentCount);
        Assert.Equal(1, supToday.TotalAssignedCount);
        Assert.Single(supToday.Members);

        // Employee forbidden on supervisor/admin endpoints
        using var empClient = await AuthenticatedClientAsync(factory, "emp1@site.local", "Pass1234!");
        var empForbidden = await empClient.GetAsync("/api/v2/attendance/admin/summary");
        Assert.Equal(HttpStatusCode.Forbidden, empForbidden.StatusCode);

        // Manager scoped to managed Site 1, forbidden on unmanaged Site 2
        using var mgrClient = await AuthenticatedClientAsync(factory, "mgr1@site.local", "Pass1234!");
        var mgrSites = await mgrClient.GetFromJsonAsync<List<SiteAttendanceSummaryItemResponse>>("/api/v2/attendance/manager/sites");
        Assert.NotNull(mgrSites);
        Assert.Single(mgrSites);
        Assert.Equal(1, mgrSites[0].SiteId);
        Assert.Equal(1, mgrSites[0].PresentCount);

        var mgrSite1Detail = await mgrClient.GetFromJsonAsync<ManagerSiteAttendanceDetailResponse>("/api/v2/attendance/manager/sites/1");
        Assert.NotNull(mgrSite1Detail);
        Assert.Equal(0, mgrSite1Detail.Supervisors.PresentCount);
        Assert.Equal(1, mgrSite1Detail.Supervisors.TotalCount);
        Assert.Equal(1, mgrSite1Detail.Employees.PresentCount);
        Assert.Equal(1, mgrSite1Detail.Employees.TotalCount);

        var mgrSite2Forbidden = await mgrClient.GetAsync("/api/v2/attendance/manager/sites/2");
        Assert.Equal(HttpStatusCode.Forbidden, mgrSite2Forbidden.StatusCode);

        // Admin single-query summary across all active sites
        using var adminClient = await AuthenticatedClientAsync(factory, "admin@site.local", "Pass1234!");
        var adminSummary = await adminClient.GetFromJsonAsync<AdminAttendanceSummaryResponse>($"/api/v2/attendance/admin/summary?date={todayStr}");
        Assert.NotNull(adminSummary);
        Assert.Equal(2, adminSummary.TotalSites);
        Assert.Equal(4, adminSummary.TotalAssignedUsers);
        Assert.Equal(1, adminSummary.TotalPresentUsers);

        // Site daily details filtered by role=Employee
        var dailyDetails = await adminClient.GetFromJsonAsync<SiteDailyAttendanceResponse>(
            $"/api/v2/attendance/sites/1/daily-details?date={todayStr}&role=Employee");
        Assert.NotNull(dailyDetails);
        Assert.Single(dailyDetails.Users);
        Assert.Equal("emp-1", dailyDetails.Users[0].UserId);
        Assert.Equal("Checked In", dailyDetails.Users[0].Status);

        // Dashboard management summary also reflects live attendance count
        var adminDash = await adminClient.GetFromJsonAsync<DashboardSummaryResponse>("/api/v2/dashboard/summary");
        Assert.NotNull(adminDash?.ManagementOverview);
        Assert.Equal(1, adminDash.ManagementOverview.TodayPresentUsersCount);
        Assert.Equal(4, adminDash.ManagementOverview.TodayAssignedUsersCount);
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
