using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Mvc;
using Site_Api_V2.Application.Common;
using Site_Api_V2.Application.DTOs;
using Site_Api_V2.Application.Services;
using Site_Api_V2.Domain.Entities;
using Site_Api_V2.Domain.Enums;
using Site_Api_V2.Tests.TestInfrastructure;

namespace Site_Api_V2.Tests;

public sealed class WorkforceEndpointsTests
{
    private static readonly byte[] MinimalPngBytes =
    [
        0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A,
        0x00, 0x00, 0x00, 0x0D, 0x49, 0x48, 0x44, 0x52
    ];

    private static readonly byte[] MinimalPdfBytes = Encoding.ASCII.GetBytes("%PDF-1.4\n%test\n");

    private static readonly JsonSerializerOptions ApiJsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    [Fact]
    public async Task UsersEndpoints_UniqueIds404And409GuardsAndAuthorizedPhotoStreamingWork()
    {
        using var factory = new SiteApiWebApplicationFactory();
        var pw = factory.HashV2Password("Pass1234!");

        await factory.SeedAsync(db => db.UserDetails.AddRange(
            new UserDetail { Id = "sa-1", FullName = "Super Admin", ContactNumber = "9000000301", Email = "sa@site.local", Role = "SuperAdmin", Status = "Active", Password = pw },
            new UserDetail { Id = "adm-1", FullName = "Admin One", ContactNumber = "9000000302", Email = "adm@site.local", Role = "Admin", Status = "Active", Password = pw },
            new UserDetail { Id = "emp-1", FullName = "Emp One", ContactNumber = "9000000303", Email = "emp1@site.local", Role = "Employee", Status = "Active", Password = pw }
        ));

        using var adminClient = await AuthenticatedClientAsync(factory, "adm@site.local", "Pass1234!");

        // Create two users with identical DOB & JoiningDate + PNG profile photo -> unique IDs (no DHU collision)
        using var form1 = BuildUserForm("Riya Sharma", "riya@site.local", "9811111111", "Supervisor", "1995-03-15", "2024-01-10", withPngPhoto: true);
        var create1Resp = await adminClient.PostAsync("/api/v2/workforce/users", form1);
        Assert.Equal(HttpStatusCode.Created, create1Resp.StatusCode);
        var user1 = await create1Resp.Content.ReadFromJsonAsync<UserDetailResponse>();
        Assert.NotNull(user1);
        Assert.True(user1.HasPhoto);
        Assert.StartsWith("USR-", user1.Id, StringComparison.Ordinal);

        using var form2 = BuildUserForm("Kabir Sharma", "kabir@site.local", "9822222222", "Employee", "1995-03-15", "2024-01-10", withPngPhoto: false);
        var create2Resp = await adminClient.PostAsync("/api/v2/workforce/users", form2);
        Assert.Equal(HttpStatusCode.Created, create2Resp.StatusCode);
        var user2 = await create2Resp.Content.ReadFromJsonAsync<UserDetailResponse>();
        Assert.NotNull(user2);
        Assert.NotEqual(user1.Id, user2.Id);

        // Duplicate email on create -> 409 Conflict
        using var dupCreateForm = BuildUserForm("Dup User", "riya@site.local", "9833333333", "Employee", "1995-03-15", "2024-01-10", withPngPhoto: false);
        var dupCreateResp = await adminClient.PostAsync("/api/v2/workforce/users", dupCreateForm);
        Assert.Equal(HttpStatusCode.Conflict, dupCreateResp.StatusCode);

        // Update missing user -> 404 NotFound (fixes V1 missing return)
        using var missingForm = BuildUserForm("Ghost", "ghost@site.local", "9844444444", "Employee", null, null, withPngPhoto: false, includeStatus: "Active");
        var missingUpdateResp = await adminClient.PutAsync("/api/v2/workforce/users/NONEXISTENT", missingForm);
        Assert.Equal(HttpStatusCode.NotFound, missingUpdateResp.StatusCode);

        // Update user2 with user1's email -> 409 Conflict
        using var dupUpdateForm = BuildUserForm("Kabir Updated", "riya@site.local", "9822222222", "Employee", null, null, withPngPhoto: false, includeStatus: "Active");
        var dupUpdateResp = await adminClient.PutAsync($"/api/v2/workforce/users/{user2.Id}", dupUpdateForm);
        Assert.Equal(HttpStatusCode.Conflict, dupUpdateResp.StatusCode);

        // Admin cannot view SuperAdmin in list or detail
        var adminList = await adminClient.GetFromJsonAsync<PagedResult<UserListItemResponse>>("/api/v2/workforce/users?page=1&pageSize=20");
        Assert.NotNull(adminList);
        Assert.DoesNotContain(adminList.Items, u => u.Role == "SuperAdmin");

        var saDetailByAdmin = await adminClient.GetAsync("/api/v2/workforce/users/sa-1");
        Assert.Equal(HttpStatusCode.Forbidden, saDetailByAdmin.StatusCode);

        // Authorized photo streaming: Admin -> 200 PNG, unrelated Employee -> 403
        var adminPhotoResp = await adminClient.GetAsync($"/api/v2/workforce/users/{user1.Id}/photos/profile");
        Assert.Equal(HttpStatusCode.OK, adminPhotoResp.StatusCode);
        Assert.Equal("image/png", adminPhotoResp.Content.Headers.ContentType?.MediaType);

        using var empClient = await AuthenticatedClientAsync(factory, "emp1@site.local", "Pass1234!");
        var empPhotoForbidden = await empClient.GetAsync($"/api/v2/workforce/users/{user1.Id}/photos/profile");
        Assert.Equal(HttpStatusCode.Forbidden, empPhotoForbidden.StatusCode);
    }

    [Fact]
    public void CalculateAge_AccountsForBirthdayNotYetOccurredThisYear()
    {
        var today = new DateOnly(2026, 6, 15);
        Assert.Equal(29, WorkforceService.CalculateAge(new DateOnly(1996, 6, 16), today));
        Assert.Equal(30, WorkforceService.CalculateAge(new DateOnly(1996, 6, 15), today));
        Assert.Equal(30, WorkforceService.CalculateAge(new DateOnly(1996, 6, 14), today));
    }

    [Fact]
    public async Task WorkersAndDocuments_SiteScopingAccurateAgeAndAuthorizedDocumentStreamingWork()
    {
        using var factory = new SiteApiWebApplicationFactory();
        var pw = factory.HashV2Password("Pass1234!");

        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var dobTomorrow = today.AddYears(-30).AddDays(1); // still 29 today

        await factory.SeedAsync(db =>
        {
            db.UserDetails.AddRange(
                new UserDetail { Id = "adm-1", FullName = "Admin", ContactNumber = "9000000310", Email = "adm@site.local", Role = "Admin", Status = "Active", Password = pw },
                new UserDetail { Id = "sup-1", FullName = "Sup One", ContactNumber = "9000000311", Email = "sup1@site.local", Role = "Supervisor", Status = "Active", Password = pw }
            );
            db.ConstructionSites.AddRange(
                new ConstructionSite { SiteId = 1, SiteName = "Site 1", Location = "North", SupervisorId = "sup-1", IsActive = true },
                new ConstructionSite { SiteId = 2, SiteName = "Site 2", Location = "South", IsActive = true }
            );
            db.Contractors.Add(new Contractor { ContractorId = 1, ContractorName = "BuildCraft", IsActive = true });
            db.WorkerSubcategories.Add(new WorkerSubcategory { SubcategoryId = 1, SubcategoryName = "Mason", IsActive = true });
        });

        using var adminClient = await AuthenticatedClientAsync(factory, "adm@site.local", "Pass1234!");

        var w1Resp = await adminClient.PostAsJsonAsync("/api/v2/workforce/workers", new UpsertWorkerRequest
        {
            Name = "Ramesh Kumar",
            DateOfBirth = dobTomorrow.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            PhoneNumber = "9870000001",
            WorkerCategory = WorkerCategory.Skilled,
            ContractorId = 1,
            SubcategoryId = 1
        }, ApiJsonOptions);
        Assert.Equal(HttpStatusCode.Created, w1Resp.StatusCode);
        var w1 = await w1Resp.Content.ReadFromJsonAsync<WorkerDetailResponse>(ApiJsonOptions);
        Assert.NotNull(w1);
        Assert.Equal(29, w1.Age);

        var w2Resp = await adminClient.PostAsJsonAsync("/api/v2/workforce/workers", new UpsertWorkerRequest
        {
            Name = "Suresh Yadav",
            DateOfBirth = "1990-01-01",
            PhoneNumber = "9870000002",
            WorkerCategory = WorkerCategory.Unskilled
        }, ApiJsonOptions);
        var w2 = await w2Resp.Content.ReadFromJsonAsync<WorkerDetailResponse>(ApiJsonOptions);
        Assert.NotNull(w2);

        // Assign w1 -> Site 1, w2 -> Site 2
        await adminClient.PutAsJsonAsync("/api/v2/sites/1/workers", new UpdateSiteWorkersRequest { WorkerIds = [w1.WorkerId] });
        await adminClient.PutAsJsonAsync("/api/v2/sites/2/workers", new UpdateSiteWorkersRequest { WorkerIds = [w2.WorkerId] });

        // Upload PDF document for w1 and w2
        using var docContent1 = BuildDocumentForm("Aadhar", "kyc.pdf", "application/pdf", MinimalPdfBytes);
        var upload1 = await adminClient.PostAsync($"/api/v2/workforce/workers/{w1.WorkerId}/documents", docContent1);
        Assert.Equal(HttpStatusCode.Created, upload1.StatusCode);
        var doc1 = await upload1.Content.ReadFromJsonAsync<WorkerDocumentResponse>();
        Assert.NotNull(doc1);

        using var docContent2 = BuildDocumentForm("PAN", "pan.pdf", "application/pdf", MinimalPdfBytes);
        var upload2 = await adminClient.PostAsync($"/api/v2/workforce/workers/{w2.WorkerId}/documents", docContent2);
        var doc2 = await upload2.Content.ReadFromJsonAsync<WorkerDocumentResponse>();
        Assert.NotNull(doc2);

        // Supervisor on Site 1 only sees w1, gets 403 on w2 and w2's documents
        using var supClient = await AuthenticatedClientAsync(factory, "sup1@site.local", "Pass1234!");
        var supWorkers = await supClient.GetFromJsonAsync<PagedResult<WorkerListItemResponse>>("/api/v2/workforce/workers?page=1&pageSize=20", ApiJsonOptions);
        Assert.NotNull(supWorkers);
        Assert.Single(supWorkers.Items);
        Assert.Equal(w1.WorkerId, supWorkers.Items[0].WorkerId);

        var forbiddenW2 = await supClient.GetAsync($"/api/v2/workforce/workers/{w2.WorkerId}");
        Assert.Equal(HttpStatusCode.Forbidden, forbiddenW2.StatusCode);

        var allowedDoc1 = await supClient.GetAsync($"/api/v2/workforce/workers/documents/{doc1.DocumentId}");
        Assert.Equal(HttpStatusCode.OK, allowedDoc1.StatusCode);
        Assert.Equal("application/pdf", allowedDoc1.Content.Headers.ContentType?.MediaType);

        var forbiddenDoc2 = await supClient.GetAsync($"/api/v2/workforce/workers/documents/{doc2.DocumentId}");
        Assert.Equal(HttpStatusCode.Forbidden, forbiddenDoc2.StatusCode);

        // Admin deletes doc1 -> 204, subsequent download -> 404
        var delDocResp = await adminClient.DeleteAsync($"/api/v2/workforce/workers/documents/{doc1.DocumentId}");
        Assert.Equal(HttpStatusCode.NoContent, delDocResp.StatusCode);
        var afterDel = await adminClient.GetAsync($"/api/v2/workforce/workers/documents/{doc1.DocumentId}");
        Assert.Equal(HttpStatusCode.NotFound, afterDel.StatusCode);
    }

    [Fact]
    public async Task SubcategoriesAndContractors_EmptySearchWildcardRejectionAndRoleGuardsWork()
    {
        using var factory = new SiteApiWebApplicationFactory();
        var pw = factory.HashV2Password("Pass1234!");

        await factory.SeedAsync(db =>
        {
            db.UserDetails.AddRange(
                new UserDetail { Id = "adm-1", FullName = "Admin", ContactNumber = "9000000320", Email = "adm@site.local", Role = "Admin", Status = "Active", Password = pw },
                new UserDetail { Id = "emp-1", FullName = "Employee", ContactNumber = "9000000321", Email = "emp@site.local", Role = "Employee", Status = "Active", Password = pw }
            );
            db.WorkerSubcategories.AddRange(
                new WorkerSubcategory { SubcategoryName = "Carpenter", IsActive = true },
                new WorkerSubcategory { SubcategoryName = "Electrician", IsActive = true }
            );
        });

        // Unauthenticated contractors request -> 401
        using var anonClient = factory.CreateClient();
        var anonContractors = await anonClient.GetAsync("/api/v2/workforce/contractors");
        Assert.Equal(HttpStatusCode.Unauthorized, anonContractors.StatusCode);

        using var empClient = await AuthenticatedClientAsync(factory, "emp@site.local", "Pass1234!");

        // Empty search returns all active subcategories cleanly
        var allSubs = await empClient.GetFromJsonAsync<List<SubcategoryResponse>>("/api/v2/workforce/subcategories");
        Assert.NotNull(allSubs);
        Assert.Equal(2, allSubs.Count);

        // Wildcard subcategory strings rejected with 400
        foreach (var wildcard in new[] { "Any", "NA", "N/A", "none" })
        {
            var badSubResp = await empClient.PostAsJsonAsync(
                "/api/v2/workforce/subcategories/find-or-create",
                new FindOrCreateSubcategoryRequest { SubcategoryName = wildcard });
            Assert.Equal(HttpStatusCode.BadRequest, badSubResp.StatusCode);
        }

        // Trimmed find-or-create creates once (201) then returns existing case-insensitively (200)
        var createSubResp = await empClient.PostAsJsonAsync(
            "/api/v2/workforce/subcategories/find-or-create",
            new FindOrCreateSubcategoryRequest { SubcategoryName = "  Plumber  " });
        Assert.Equal(HttpStatusCode.Created, createSubResp.StatusCode);
        var createdSub = await createSubResp.Content.ReadFromJsonAsync<SubcategoryResponse>();
        Assert.NotNull(createdSub);
        Assert.Equal("Plumber", createdSub.SubcategoryName);

        var findSubResp = await empClient.PostAsJsonAsync(
            "/api/v2/workforce/subcategories/find-or-create",
            new FindOrCreateSubcategoryRequest { SubcategoryName = "plumber" });
        Assert.Equal(HttpStatusCode.OK, findSubResp.StatusCode);

        // Employee forbidden from creating contractors -> 403
        var forbiddenContractor = await empClient.PostAsJsonAsync("/api/v2/workforce/contractors", new UpsertContractorRequest
        {
            ContractorName = "Blocked Contractor"
        });
        Assert.Equal(HttpStatusCode.Forbidden, forbiddenContractor.StatusCode);

        // Admin contractor CRUD
        using var adminClient = await AuthenticatedClientAsync(factory, "adm@site.local", "Pass1234!");
        var createCon = await adminClient.PostAsJsonAsync("/api/v2/workforce/contractors", new UpsertContractorRequest
        {
            ContractorName = "Apex Labor",
            Company = "Apex Infra",
            PhoneNumber = "9899999999"
        });
        Assert.Equal(HttpStatusCode.Created, createCon.StatusCode);
        var con = await createCon.Content.ReadFromJsonAsync<ContractorResponse>();
        Assert.NotNull(con);

        var updateCon = await adminClient.PutAsJsonAsync($"/api/v2/workforce/contractors/{con.ContractorId}", new UpsertContractorRequest
        {
            ContractorName = "Apex Labor Ltd",
            Company = "Apex Infra",
            PhoneNumber = "9899999999"
        });
        Assert.Equal(HttpStatusCode.OK, updateCon.StatusCode);

        var listCon = await adminClient.GetFromJsonAsync<PagedResult<ContractorResponse>>("/api/v2/workforce/contractors?page=1&pageSize=10");
        Assert.NotNull(listCon);
        Assert.Single(listCon.Items);
        Assert.Equal("Apex Labor Ltd", listCon.Items[0].ContractorName);

        var delCon = await adminClient.DeleteAsync($"/api/v2/workforce/contractors/{con.ContractorId}");
        Assert.Equal(HttpStatusCode.NoContent, delCon.StatusCode);
    }

    private static MultipartFormDataContent BuildUserForm(
        string fullName,
        string email,
        string contactNumber,
        string role,
        string? dob,
        string? joiningDate,
        bool withPngPhoto,
        string? includeStatus = null)
    {
        var form = new MultipartFormDataContent
        {
            { new StringContent(fullName), "FullName" },
            { new StringContent(email), "Email" },
            { new StringContent(contactNumber), "ContactNumber" },
            { new StringContent(role), "Role" }
        };

        if (dob is not null) form.Add(new StringContent(dob), "DateOfBirth");
        if (joiningDate is not null) form.Add(new StringContent(joiningDate), "JoiningDate");
        if (includeStatus is not null) form.Add(new StringContent(includeStatus), "Status");

        if (withPngPhoto)
        {
            var fileContent = new ByteArrayContent(MinimalPngBytes);
            fileContent.Headers.ContentType = new MediaTypeHeaderValue("image/png");
            form.Add(fileContent, "userPhoto", "avatar.png");
        }

        return form;
    }

    private static MultipartFormDataContent BuildDocumentForm(
        string documentType,
        string fileName,
        string contentType,
        byte[] payload)
    {
        var form = new MultipartFormDataContent
        {
            { new StringContent(documentType), "documentType" }
        };
        var fileContent = new ByteArrayContent(payload);
        fileContent.Headers.ContentType = new MediaTypeHeaderValue(contentType);
        form.Add(fileContent, "file", fileName);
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
