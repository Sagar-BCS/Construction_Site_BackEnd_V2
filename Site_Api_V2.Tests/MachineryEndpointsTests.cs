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

public sealed class MachineryEndpointsTests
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
    public async Task MachineryTypesCrud_Duplicate409AndReferencedDelete409AndRoleGuardsWork()
    {
        using var factory = new SiteApiWebApplicationFactory();
        var pw = factory.HashV2Password("Pass1234!");

        await factory.SeedAsync(db => db.UserDetails.AddRange(
            new UserDetail { Id = "adm-1", FullName = "Admin One", ContactNumber = "9000000401", Email = "adm@site.local", Role = "Admin", Status = "Active", Password = pw },
            new UserDetail { Id = "sup-1", FullName = "Supervisor One", ContactNumber = "9000000402", Email = "sup@site.local", Role = "Supervisor", Status = "Active", Password = pw }
        ));

        // Supervisor can read types but gets 403 on mutations
        using var supClient = await AuthenticatedClientAsync(factory, "sup@site.local", "Pass1234!");
        var supCreateType = await supClient.PostAsJsonAsync("/api/v2/machinery/types", new UpsertMachineryTypeRequest { TypeName = "Loader" });
        Assert.Equal(HttpStatusCode.Forbidden, supCreateType.StatusCode);

        using var adminClient = await AuthenticatedClientAsync(factory, "adm@site.local", "Pass1234!");

        // Create type -> 201
        var createType1 = await adminClient.PostAsJsonAsync("/api/v2/machinery/types", new UpsertMachineryTypeRequest { TypeName = "Excavator" });
        Assert.Equal(HttpStatusCode.Created, createType1.StatusCode);
        var type1 = await createType1.Content.ReadFromJsonAsync<MachineryTypeResponse>();
        Assert.NotNull(type1);

        // Case-insensitive duplicate -> 409 Conflict
        var dupType = await adminClient.PostAsJsonAsync("/api/v2/machinery/types", new UpsertMachineryTypeRequest { TypeName = "  excavator  " });
        Assert.Equal(HttpStatusCode.Conflict, dupType.StatusCode);

        var createType2 = await adminClient.PostAsJsonAsync("/api/v2/machinery/types", new UpsertMachineryTypeRequest { TypeName = "Unused Type" });
        var type2 = await createType2.Content.ReadFromJsonAsync<MachineryTypeResponse>();
        Assert.NotNull(type2);

        // Create a machine referencing type1
        var createMachine = await adminClient.PostAsJsonAsync("/api/v2/machinery", new UpsertMachineryRequest
        {
            MachineryNumber = "EX-100",
            MachineryTypeId = type1.MachineryTypeId,
            OwnershipType = OwnershipType.Our,
            UsageType = UsageType.HoursBased,
            BillingMode = BillingMode.Hourly,
            BaseRate = 900.00m,
            DeductDiesel = true,
            EngineNumber = "ENG-100"
        }, ApiJsonOptions);
        Assert.Equal(HttpStatusCode.Created, createMachine.StatusCode);

        // Deleting referenced type1 -> 409 Conflict
        var delReferenced = await adminClient.DeleteAsync($"/api/v2/machinery/types/{type1.MachineryTypeId}");
        Assert.Equal(HttpStatusCode.Conflict, delReferenced.StatusCode);
        var problem = await delReferenced.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(problem);
        Assert.Equal("machinery.type_in_use", problem.Title);

        // Updating and deleting unreferenced type2 -> 200 then 204
        var updType2 = await adminClient.PutAsJsonAsync($"/api/v2/machinery/types/{type2.MachineryTypeId}", new UpsertMachineryTypeRequest { TypeName = "Temp Hoist", IsActive = true });
        Assert.Equal(HttpStatusCode.OK, updType2.StatusCode);

        var delUnreferenced = await adminClient.DeleteAsync($"/api/v2/machinery/types/{type2.MachineryTypeId}");
        Assert.Equal(HttpStatusCode.NoContent, delUnreferenced.StatusCode);
    }

    [Fact]
    public async Task MachineryCatalog_BillingModesFiltersPhotoUploadAndSoftDeleteWork()
    {
        using var factory = new SiteApiWebApplicationFactory();
        var pw = factory.HashV2Password("Pass1234!");

        await factory.SeedAsync(db =>
        {
            db.UserDetails.AddRange(
                new UserDetail { Id = "adm-1", FullName = "Admin", ContactNumber = "9000000403", Email = "adm@site.local", Role = "Admin", Status = "Active", Password = pw },
                new UserDetail { Id = "emp-1", FullName = "Employee", ContactNumber = "9000000404", Email = "emp@site.local", Role = "Employee", Status = "Active", Password = pw }
            );
            db.MachineryTypes.AddRange(
                new MachineryType { MachineryTypeId = 1, TypeName = "Excavator", IsActive = true },
                new MachineryType { MachineryTypeId = 2, TypeName = "Tower Crane", IsActive = true }
            );
        });

        using var adminClient = await AuthenticatedClientAsync(factory, "adm@site.local", "Pass1234!");

        var m1Resp = await adminClient.PostAsJsonAsync("/api/v2/machinery", new UpsertMachineryRequest
        {
            MachineryNumber = "CAT-320D",
            MachineryTypeId = 1,
            OwnershipType = OwnershipType.Our,
            UsageType = UsageType.HoursBased,
            BillingMode = BillingMode.Hourly,
            BaseRate = 900m,
            DeductDiesel = true,
            EngineNumber = "ENG-1"
        }, ApiJsonOptions);
        Assert.Equal(HttpStatusCode.Created, m1Resp.StatusCode);
        var m1 = await m1Resp.Content.ReadFromJsonAsync<MachineryDetailResponse>(ApiJsonOptions);
        Assert.NotNull(m1);

        var m2Resp = await adminClient.PostAsJsonAsync("/api/v2/machinery", new UpsertMachineryRequest
        {
            MachineryNumber = "POTAIN-85",
            MachineryTypeId = 2,
            OwnershipType = OwnershipType.Rental,
            UsageType = UsageType.DayBased,
            BillingMode = BillingMode.FixedMonthly,
            BaseRate = 310000m,
            DeductDiesel = false,
            OwnerName = "SkyLift Cranes",
            OwnerPhoneNumber = "9800000001"
        }, ApiJsonOptions);
        Assert.Equal(HttpStatusCode.Created, m2Resp.StatusCode);
        var m2 = await m2Resp.Content.ReadFromJsonAsync<MachineryDetailResponse>(ApiJsonOptions);
        Assert.NotNull(m2);

        // Filter by billingMode=FixedMonthly & typeId=2
        var filtered = await adminClient.GetFromJsonAsync<PagedResult<MachineryListItemResponse>>(
            "/api/v2/machinery?page=1&pageSize=10&billingMode=FixedMonthly&typeId=2",
            ApiJsonOptions);
        Assert.NotNull(filtered);
        Assert.Single(filtered.Items);
        Assert.Equal("POTAIN-85", filtered.Items[0].MachineryNumber);
        Assert.Equal(BillingMode.FixedMonthly, filtered.Items[0].BillingMode);
        Assert.Equal(310000m, filtered.Items[0].BaseRate);

        // Update m1 from Our -> Rental (clears EngineNumber cleanly & switches to Daily)
        var updResp = await adminClient.PutAsJsonAsync($"/api/v2/machinery/{m1.MachineryId}", new UpsertMachineryRequest
        {
            MachineryNumber = "CAT-320D",
            MachineryTypeId = 1,
            OwnershipType = OwnershipType.Rental,
            UsageType = UsageType.DayBased,
            BillingMode = BillingMode.Daily,
            BaseRate = 4500m,
            DeductDiesel = false,
            OwnerName = "Patel Rentals",
            OwnerPhoneNumber = "9811112222"
        }, ApiJsonOptions);
        Assert.Equal(HttpStatusCode.OK, updResp.StatusCode);
        var updated = await updResp.Content.ReadFromJsonAsync<MachineryDetailResponse>(ApiJsonOptions);
        Assert.NotNull(updated);
        Assert.Null(updated.EngineNumber);
        Assert.Equal("Patel Rentals", updated.OwnerName);
        Assert.Equal(BillingMode.Daily, updated.BillingMode);

        // Upload photo outside wwwroot and stream via authorized endpoint
        using var photoForm = new MultipartFormDataContent();
        var fileContent = new ByteArrayContent(MinimalPngBytes);
        fileContent.Headers.ContentType = new MediaTypeHeaderValue("image/png");
        photoForm.Add(fileContent, "file", "excavator.png");

        var uploadResp = await adminClient.PostAsync($"/api/v2/machinery/{m1.MachineryId}/photo", photoForm);
        Assert.Equal(HttpStatusCode.OK, uploadResp.StatusCode);
        var withPhoto = await uploadResp.Content.ReadFromJsonAsync<MachineryDetailResponse>(ApiJsonOptions);
        Assert.NotNull(withPhoto);
        Assert.True(withPhoto.HasPhoto);

        using var empClient = await AuthenticatedClientAsync(factory, "emp@site.local", "Pass1234!");
        var getPhotoResp = await empClient.GetAsync($"/api/v2/machinery/{m1.MachineryId}/photo");
        Assert.Equal(HttpStatusCode.OK, getPhotoResp.StatusCode);
        Assert.Equal("image/png", getPhotoResp.Content.Headers.ContentType?.MediaType);

        // Employee forbidden on delete -> 403; Admin soft-deactivates -> 204
        var empDelete = await empClient.DeleteAsync($"/api/v2/machinery/{m1.MachineryId}");
        Assert.Equal(HttpStatusCode.Forbidden, empDelete.StatusCode);

        var adminDelete = await adminClient.DeleteAsync($"/api/v2/machinery/{m1.MachineryId}");
        Assert.Equal(HttpStatusCode.NoContent, adminDelete.StatusCode);

        var activeOnly = await adminClient.GetFromJsonAsync<PagedResult<MachineryListItemResponse>>(
            "/api/v2/machinery?isActive=true",
            ApiJsonOptions);
        Assert.NotNull(activeOnly);
        Assert.Single(activeOnly.Items);
        Assert.Equal(m2.MachineryId, activeOnly.Items[0].MachineryId);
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
