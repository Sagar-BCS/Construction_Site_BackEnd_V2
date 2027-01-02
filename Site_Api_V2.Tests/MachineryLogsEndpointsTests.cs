using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Mvc;
using Site_Api_V2.Application.Common;
using Site_Api_V2.Application.DTOs;
using Site_Api_V2.Domain.Entities;
using Site_Api_V2.Domain.Enums;
using Site_Api_V2.Tests.TestInfrastructure;

namespace Site_Api_V2.Tests;

public sealed class MachineryLogsEndpointsTests
{
    private static readonly byte[] MinimalPngBytes =
    [
        0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A,
        0x00, 0x00, 0x00, 0x0D, 0x49, 0x48, 0x44, 0x52
    ];

    private static readonly JsonSerializerOptions ApiJsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    [Fact]
    public async Task StartAndEndSession_ValidatesReadingsDieselPhotosConflictsSiteAccessAndDashboardCount()
    {
        using var factory = new SiteApiWebApplicationFactory();
        var pw = factory.HashV2Password("Pass1234!");

        await factory.SeedAsync(db =>
        {
            db.UserDetails.AddRange(
                new UserDetail { Id = "adm-1", FullName = "Admin One", ContactNumber = "9000000601", Email = "adm@site.local", Role = "Admin", Status = "Active", Password = pw },
                new UserDetail { Id = "mgr-1", FullName = "Manager One", ContactNumber = "9000000602", Email = "mgr@site.local", Role = "Manager", Status = "Active", Password = pw },
                new UserDetail { Id = "sup-1", FullName = "Supervisor One", ContactNumber = "9000000603", Email = "sup@site.local", Role = "Supervisor", Status = "Active", Password = pw },
                new UserDetail { Id = "emp-1", FullName = "Employee One", ContactNumber = "9000000604", Email = "emp@site.local", Role = "Employee", Status = "Active", Password = pw }
            );

            db.ConstructionSites.AddRange(
                new ConstructionSite { SiteId = 1, SiteName = "Site Alpha", Location = "Mumbai", SupervisorId = "sup-1", IsActive = true },
                new ConstructionSite { SiteId = 2, SiteName = "Site Beta", Location = "Pune", IsActive = true }
            );

            db.UserSiteAssignments.AddRange(
                new UserSiteAssignment { UserId = "sup-1", SiteId = 1 },
                new UserSiteAssignment { UserId = "mgr-1", SiteId = 1 }
            );

            db.MachineryTypes.Add(new MachineryType { MachineryTypeId = 1, TypeName = "Excavator", IsActive = true });
            db.Machinery.Add(new Machinery
            {
                MachineryId = 1,
                MachineryNumber = "EX-201",
                MachineryTypeId = 1,
                OwnershipType = OwnershipType.Our,
                UsageType = UsageType.HoursBased,
                BillingMode = BillingMode.Hourly,
                BaseRate = 950m,
                DeductDiesel = true,
                Status = "Active",
                IsActive = true
            });

            db.Workers.Add(new Worker
            {
                WorkerId = 1,
                Name = "Ramesh Operator",
                DateOfBirth = new DateOnly(1990, 5, 1),
                PhoneNumber = "9700000601",
                WorkerCategory = WorkerCategory.Skilled,
                IsActive = true
            });
            db.WorkerSiteAssignments.Add(new WorkerSiteAssignment { WorkerId = 1, SiteId = 1 });
        });

        using var empClient = await AuthenticatedClientAsync(factory, "emp@site.local", "Pass1234!");
        using var supClient = await AuthenticatedClientAsync(factory, "sup@site.local", "Pass1234!");
        using var mgrClient = await AuthenticatedClientAsync(factory, "mgr@site.local", "Pass1234!");
        using var admClient = await AuthenticatedClientAsync(factory, "adm@site.local", "Pass1234!");

        // Employee forbidden on start -> 403
        using (var empStart = BuildStartForm(siteId: 1, operatorWorkerId: 1, startReading: 100.5m, includePhoto: false))
        {
            var empResp = await empClient.PostAsync("/api/v2/machinery/1/logs/start", empStart);
            Assert.Equal(HttpStatusCode.Forbidden, empResp.StatusCode);
        }

        // Supervisor forbidden on unassigned Site 2 -> 403
        using (var unauthSiteForm = BuildStartForm(siteId: 2, operatorWorkerId: null, startReading: 100.5m, includePhoto: false, operatorName: "Other Op"))
        {
            var supSite2Resp = await supClient.PostAsync("/api/v2/machinery/1/logs/start", unauthSite2Resp(unauthSiteForm));
            Assert.Equal(HttpStatusCode.Forbidden, supSite2Resp.StatusCode);
        }

        // HoursBased requires StartReading -> 400
        using (var missingReadingForm = BuildStartForm(siteId: 1, operatorWorkerId: 1, startReading: null, includePhoto: false))
        {
            var missingResp = await supClient.PostAsync("/api/v2/machinery/1/logs/start", missingReadingForm);
            Assert.Equal(HttpStatusCode.BadRequest, missingResp.StatusCode);
        }

        // Valid Start with PNG start photo -> 201 Created
        MachineryLogItemResponse? started;
        using (var validStartForm = BuildStartForm(siteId: 1, operatorWorkerId: 1, startReading: 100.5m, includePhoto: true, workDescription: "Foundation trench"))
        {
            var startResp = await supClient.PostAsync("/api/v2/machinery/1/logs/start", validStartForm);
            Assert.Equal(HttpStatusCode.Created, startResp.StatusCode);
            started = await startResp.Content.ReadFromJsonAsync<MachineryLogItemResponse>(ApiJsonOptions);
        }

        Assert.NotNull(started);
        Assert.Equal(MachineryLogStatus.Working, started.LogStatus);
        Assert.Equal("Ramesh Operator", started.OperatorName);
        Assert.Equal(100.5m, started.StartReading);
        Assert.True(started.HasStartPhoto);
        Assert.False(started.HasEndPhoto);

        // In-progress returns active session
        var inProg = await supClient.GetFromJsonAsync<MachineryInProgressResponse>("/api/v2/machinery/1/in-progress", ApiJsonOptions);
        Assert.NotNull(inProg);
        Assert.True(inProg.HasActiveSession);
        Assert.Equal(started.SessionId, inProg.Session?.SessionId);

        // Dashboard reflects live ActiveMachinerySessionsCount = 1 for Manager and Admin
        var mgrDash = await mgrClient.GetFromJsonAsync<DashboardSummaryResponse>("/api/v2/dashboard/summary", ApiJsonOptions);
        Assert.Equal(1, mgrDash?.ManagementOverview?.ActiveMachinerySessionsCount);
        var admDash = await admClient.GetFromJsonAsync<DashboardSummaryResponse>("/api/v2/dashboard/summary", ApiJsonOptions);
        Assert.Equal(1, admDash?.ManagementOverview?.ActiveMachinerySessionsCount);

        // Duplicate start while session open -> 409 Conflict
        using (var dupStartForm = BuildStartForm(siteId: 1, operatorWorkerId: 1, startReading: 101m, includePhoto: false))
        {
            var dupResp = await supClient.PostAsync("/api/v2/machinery/1/logs/start", dupStartForm);
            Assert.Equal(HttpStatusCode.Conflict, dupResp.StatusCode);
        }

        // Day-status while session open -> 409 Conflict
        var idleWhileOpen = await supClient.PostAsJsonAsync(
            "/api/v2/machinery/1/logs/day-status",
            new LogMachineryDayStatusRequest { SiteId = 1, LogStatus = MachineryLogStatus.Idle },
            ApiJsonOptions);
        Assert.Equal(HttpStatusCode.Conflict, idleWhileOpen.StatusCode);

        // EndReading < StartReading -> 400 BadRequest
        using (var badEndForm = BuildEndForm(endReading: 99m, dieselLiters: 20m, dieselCost: 1900m, includePhoto: false))
        {
            var badEndResp = await supClient.PutAsync($"/api/v2/machinery/logs/{started.SessionId}/end", badEndForm);
            Assert.Equal(HttpStatusCode.BadRequest, badEndResp.StatusCode);
            var err = await badEndResp.Content.ReadFromJsonAsync<ProblemDetails>();
            Assert.Equal("machinery.invalid_reading", err?.Title);
        }

        // Negative diesel -> 400 BadRequest
        using (var negDieselForm = BuildEndForm(endReading: 108m, dieselLiters: -5m, dieselCost: 500m, includePhoto: false))
        {
            var negResp = await supClient.PutAsync($"/api/v2/machinery/logs/{started.SessionId}/end", negDieselForm);
            Assert.Equal(HttpStatusCode.BadRequest, negResp.StatusCode);
        }

        // Valid End with diesel & PNG end photo -> 200 OK
        MachineryLogItemResponse? ended;
        using (var validEndForm = BuildEndForm(endReading: 108.0m, dieselLiters: 35m, dieselCost: 3325m, includePhoto: true))
        {
            var endResp = await supClient.PutAsync($"/api/v2/machinery/logs/{started.SessionId}/end", validEndForm);
            Assert.Equal(HttpStatusCode.OK, endResp.StatusCode);
            ended = await endResp.Content.ReadFromJsonAsync<MachineryLogItemResponse>(ApiJsonOptions);
        }

        Assert.NotNull(ended);
        Assert.Equal(108.0m, ended.EndReading);
        Assert.Equal(7.5m, ended.LoggedHours);
        Assert.Equal(35m, ended.DieselAddedLiters);
        Assert.Equal(3325m, ended.DieselCost);
        Assert.True(ended.HasStartPhoto);
        Assert.True(ended.HasEndPhoto);

        // Authorized photo streaming works for start & end photos
        var startPhotoResp = await empClient.GetAsync($"/api/v2/machinery/logs/{started.SessionId}/photo?kind=start");
        Assert.Equal(HttpStatusCode.OK, startPhotoResp.StatusCode);
        Assert.Equal("image/png", startPhotoResp.Content.Headers.ContentType?.MediaType);

        var endPhotoResp = await empClient.GetAsync($"/api/v2/machinery/logs/{started.SessionId}/photo?kind=end");
        Assert.Equal(HttpStatusCode.OK, endPhotoResp.StatusCode);
        Assert.Equal("image/png", endPhotoResp.Content.Headers.ContentType?.MediaType);

        // After closing session, in-progress is false and dashboard count drops to 0
        var afterCloseInProg = await supClient.GetFromJsonAsync<MachineryInProgressResponse>("/api/v2/machinery/1/in-progress", ApiJsonOptions);
        Assert.False(afterCloseInProg?.HasActiveSession);
        var afterCloseDash = await admClient.GetFromJsonAsync<DashboardSummaryResponse>("/api/v2/dashboard/summary", ApiJsonOptions);
        Assert.Equal(0, afterCloseDash?.ManagementOverview?.ActiveMachinerySessionsCount);
    }

    [Fact]
    public async Task DayStatus_IdleNoWorkTransferAndLogsFilteringAndOperators_WorkProperly()
    {
        using var factory = new SiteApiWebApplicationFactory();
        var pw = factory.HashV2Password("Pass1234!");

        await factory.SeedAsync(db =>
        {
            db.UserDetails.AddRange(
                new UserDetail { Id = "adm-1", FullName = "Admin One", ContactNumber = "9000000611", Email = "adm@site.local", Role = "Admin", Status = "Active", Password = pw },
                new UserDetail { Id = "sup-1", FullName = "Supervisor One", ContactNumber = "9000000612", Email = "sup@site.local", Role = "Supervisor", Status = "Active", Password = pw }
            );
            db.ConstructionSites.AddRange(
                new ConstructionSite { SiteId = 1, SiteName = "Site One", Location = "Mumbai", SupervisorId = "sup-1", IsActive = true },
                new ConstructionSite { SiteId = 2, SiteName = "Site Two", Location = "Thane", IsActive = true }
            );
            db.UserSiteAssignments.Add(new UserSiteAssignment { UserId = "sup-1", SiteId = 1 });

            db.MachineryTypes.Add(new MachineryType { MachineryTypeId = 1, TypeName = "Concrete Mixer", IsActive = true });
            db.Machinery.Add(new Machinery
            {
                MachineryId = 1,
                MachineryNumber = "MIX-05",
                MachineryTypeId = 1,
                OwnershipType = OwnershipType.Rental,
                UsageType = UsageType.DayBased,
                BillingMode = BillingMode.Daily,
                BaseRate = 3200m,
                IsActive = true
            });

            db.Workers.Add(new Worker
            {
                WorkerId = 10,
                Name = "Mahesh SiteWorker",
                DateOfBirth = new DateOnly(1992, 1, 15),
                PhoneNumber = "9700000610",
                WorkerCategory = WorkerCategory.Skilled,
                IsActive = true
            });
            db.WorkerSiteAssignments.Add(new WorkerSiteAssignment { WorkerId = 10, SiteId = 1 });
        });

        using var supClient = await AuthenticatedClientAsync(factory, "sup@site.local", "Pass1234!");
        using var admClient = await AuthenticatedClientAsync(factory, "adm@site.local", "Pass1234!");

        // DayBased allows StartReading omitted
        using (var dayStartForm = BuildStartForm(siteId: 1, operatorWorkerId: null, startReading: null, includePhoto: false, operatorName: "External Driver", logDate: "2026-12-01"))
        {
            var startResp = await supClient.PostAsync("/api/v2/machinery/1/logs/start", dayStartForm);
            Assert.Equal(HttpStatusCode.Created, startResp.StatusCode);
            var started = await startResp.Content.ReadFromJsonAsync<MachineryLogItemResponse>(ApiJsonOptions);
            Assert.NotNull(started);

            using var endForm = BuildEndForm(endReading: null, dieselLiters: 25m, dieselCost: 2375m, includePhoto: false);
            var endResp = await supClient.PutAsync($"/api/v2/machinery/logs/{started.SessionId}/end", endForm);
            Assert.Equal(HttpStatusCode.OK, endResp.StatusCode);
        }

        // Transfer requires DestinationSiteId != SiteId -> 400 if equal
        var sameSiteTransfer = await admClient.PostAsJsonAsync(
            "/api/v2/machinery/1/logs/day-status",
            new LogMachineryDayStatusRequest
            {
                SiteId = 1,
                LogStatus = MachineryLogStatus.Transfer,
                DestinationSiteId = 1,
                LogDate = "2026-12-02"
            },
            ApiJsonOptions);
        Assert.Equal(HttpStatusCode.BadRequest, sameSiteTransfer.StatusCode);

        // Valid Idle, NoWork, and Transfer (Site 2 -> Site 1)
        var idleResp = await supClient.PostAsJsonAsync(
            "/api/v2/machinery/1/logs/day-status",
            new LogMachineryDayStatusRequest { SiteId = 1, LogStatus = MachineryLogStatus.Idle, LogDate = "2026-12-02", WorkDescription = "Waiting for RMC" },
            ApiJsonOptions);
        Assert.Equal(HttpStatusCode.Created, idleResp.StatusCode);

        var transferFromSite2Resp = await admClient.PostAsJsonAsync(
            "/api/v2/machinery/1/logs/day-status",
            new LogMachineryDayStatusRequest { SiteId = 2, DestinationSiteId = 1, LogStatus = MachineryLogStatus.Transfer, LogDate = "2026-12-03", WorkDescription = "Moved to Site One" },
            ApiJsonOptions);
        Assert.Equal(HttpStatusCode.Created, transferFromSite2Resp.StatusCode);

        // Operators returns both recent custom driver and assigned Site 1 worker
        var operators = await admClient.GetFromJsonAsync<IReadOnlyList<MachineryOperatorOptionResponse>>("/api/v2/machinery/1/operators?siteId=1", ApiJsonOptions);
        Assert.NotNull(operators);
        Assert.Contains(operators, o => o.OperatorName == "External Driver" && o.Source == "RecentLog");
        Assert.Contains(operators, o => o.OperatorWorkerId == 10 && o.OperatorName == "Mahesh SiteWorker" && o.Source == "SiteWorker");

        // Admin sees all 3 logs; date filter and status filter work; Supervisor sees only Site 1 logs (2 rows)
        var admAll = await admClient.GetFromJsonAsync<PagedResult<MachineryLogItemResponse>>("/api/v2/machinery/1/logs", ApiJsonOptions);
        Assert.Equal(3, admAll?.TotalCount);

        var admIdle = await admClient.GetFromJsonAsync<PagedResult<MachineryLogItemResponse>>("/api/v2/machinery/1/logs?status=Idle&fromDate=2026-12-02&toDate=2026-12-02", ApiJsonOptions);
        Assert.Equal(1, admIdle?.TotalCount);
        Assert.Equal(MachineryLogStatus.Idle, admIdle?.Items[0].LogStatus);

        var supScoped = await supClient.GetFromJsonAsync<PagedResult<MachineryLogItemResponse>>("/api/v2/machinery/1/logs", ApiJsonOptions);
        Assert.Equal(2, supScoped?.TotalCount);
    }

    [Fact]
    public async Task SettlementAdjustments_RoleGuardsAndCrudWork()
    {
        using var factory = new SiteApiWebApplicationFactory();
        var pw = factory.HashV2Password("Pass1234!");

        await factory.SeedAsync(db =>
        {
            db.UserDetails.AddRange(
                new UserDetail { Id = "mgr-1", FullName = "Manager One", ContactNumber = "9000000621", Email = "mgr@site.local", Role = "Manager", Status = "Active", Password = pw },
                new UserDetail { Id = "sup-1", FullName = "Supervisor One", ContactNumber = "9000000622", Email = "sup@site.local", Role = "Supervisor", Status = "Active", Password = pw }
            );
            db.MachineryTypes.Add(new MachineryType { MachineryTypeId = 1, TypeName = "Tipper", IsActive = true });
            db.Machinery.Add(new Machinery
            {
                MachineryId = 1,
                MachineryNumber = "TIP-07",
                MachineryTypeId = 1,
                OwnershipType = OwnershipType.Rental,
                UsageType = UsageType.DayBased,
                BillingMode = BillingMode.Daily,
                BaseRate = 2800m,
                IsActive = true
            });
        });

        using var supClient = await AuthenticatedClientAsync(factory, "sup@site.local", "Pass1234!");
        using var mgrClient = await AuthenticatedClientAsync(factory, "mgr@site.local", "Pass1234!");

        // Supervisor forbidden on POST -> 403
        var supCreate = await supClient.PostAsJsonAsync(
            "/api/v2/machinery/1/settlement-adjustments",
            new CreateMachinerySettlementAdjustmentRequest { BillingYear = 2026, BillingMonth = 12, Title = "Bonus", AmountDelta = 1500m });
        Assert.Equal(HttpStatusCode.Forbidden, supCreate.StatusCode);

        // Zero delta -> 400
        var zeroCreate = await mgrClient.PostAsJsonAsync(
            "/api/v2/machinery/1/settlement-adjustments",
            new CreateMachinerySettlementAdjustmentRequest { BillingYear = 2026, BillingMonth = 12, Title = "Zero", AmountDelta = 0m });
        Assert.Equal(HttpStatusCode.BadRequest, zeroCreate.StatusCode);

        // Manager creates positive and negative adjustments across months
        var adj1Resp = await mgrClient.PostAsJsonAsync(
            "/api/v2/machinery/1/settlement-adjustments",
            new CreateMachinerySettlementAdjustmentRequest { BillingYear = 2026, BillingMonth = 12, Title = "Mobilization Bonus", AmountDelta = 2500m, Notes = "Extra night run" });
        Assert.Equal(HttpStatusCode.Created, adj1Resp.StatusCode);
        var adj1 = await adj1Resp.Content.ReadFromJsonAsync<MachinerySettlementAdjustmentResponse>();
        Assert.NotNull(adj1);

        var adj2Resp = await mgrClient.PostAsJsonAsync(
            "/api/v2/machinery/1/settlement-adjustments",
            new CreateMachinerySettlementAdjustmentRequest { BillingYear = 2026, BillingMonth = 11, Title = "Breakdown Deduction", AmountDelta = -1200m });
        Assert.Equal(HttpStatusCode.Created, adj2Resp.StatusCode);

        var decOnly = await supClient.GetFromJsonAsync<IReadOnlyList<MachinerySettlementAdjustmentResponse>>("/api/v2/machinery/1/settlement-adjustments?year=2026&month=12");
        Assert.NotNull(decOnly);
        Assert.Single(decOnly);
        Assert.Equal(2500m, decOnly[0].AmountDelta);

        // Supervisor forbidden on DELETE -> 403; Manager deletes -> 204
        var supDel = await supClient.DeleteAsync($"/api/v2/machinery/1/settlement-adjustments/{adj1.AdjustmentId}");
        Assert.Equal(HttpStatusCode.Forbidden, supDel.StatusCode);

        var mgrDel = await mgrClient.DeleteAsync($"/api/v2/machinery/1/settlement-adjustments/{adj1.AdjustmentId}");
        Assert.Equal(HttpStatusCode.NoContent, mgrDel.StatusCode);

        var afterDel = await mgrClient.GetFromJsonAsync<IReadOnlyList<MachinerySettlementAdjustmentResponse>>("/api/v2/machinery/1/settlement-adjustments?year=2026&month=12");
        Assert.NotNull(afterDel);
        Assert.Empty(afterDel);
    }

    private static MultipartFormDataContent unauthSite2Resp(MultipartFormDataContent form) => form;

    private static MultipartFormDataContent BuildStartForm(
        int siteId,
        int? operatorWorkerId,
        decimal? startReading,
        bool includePhoto,
        string? operatorName = null,
        string? logDate = null,
        string? workDescription = null)
    {
        var form = new MultipartFormDataContent
        {
            { new StringContent(siteId.ToString()), "SiteId" }
        };
        if (operatorWorkerId.HasValue)
        {
            form.Add(new StringContent(operatorWorkerId.Value.ToString()), "OperatorWorkerId");
        }
        if (!string.IsNullOrWhiteSpace(operatorName))
        {
            form.Add(new StringContent(operatorName), "OperatorName");
        }
        if (startReading.HasValue)
        {
            form.Add(new StringContent(startReading.Value.ToString(System.Globalization.CultureInfo.InvariantCulture)), "StartReading");
        }
        if (!string.IsNullOrWhiteSpace(logDate))
        {
            form.Add(new StringContent(logDate), "LogDate");
        }
        if (!string.IsNullOrWhiteSpace(workDescription))
        {
            form.Add(new StringContent(workDescription), "WorkDescription");
        }
        if (includePhoto)
        {
            var fileContent = new ByteArrayContent(MinimalPngBytes);
            fileContent.Headers.ContentType = new MediaTypeHeaderValue("image/png");
            form.Add(fileContent, "photo", "start.png");
        }

        return form;
    }

    private static MultipartFormDataContent BuildEndForm(
        decimal? endReading,
        decimal? dieselLiters,
        decimal? dieselCost,
        bool includePhoto)
    {
        var form = new MultipartFormDataContent();
        if (endReading.HasValue)
        {
            form.Add(new StringContent(endReading.Value.ToString(System.Globalization.CultureInfo.InvariantCulture)), "EndReading");
        }
        if (dieselLiters.HasValue)
        {
            form.Add(new StringContent(dieselLiters.Value.ToString(System.Globalization.CultureInfo.InvariantCulture)), "DieselAddedLiters");
        }
        if (dieselCost.HasValue)
        {
            form.Add(new StringContent(dieselCost.Value.ToString(System.Globalization.CultureInfo.InvariantCulture)), "DieselCost");
        }
        if (includePhoto)
        {
            var fileContent = new ByteArrayContent(MinimalPngBytes);
            fileContent.Headers.ContentType = new MediaTypeHeaderValue("image/png");
            form.Add(fileContent, "photo", "end.png");
        }

        return form;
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
