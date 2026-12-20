using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc;
using Site_Api_V2.Application.DTOs;
using Site_Api_V2.Domain.Entities;
using Site_Api_V2.Tests.TestInfrastructure;

namespace Site_Api_V2.Tests;

public sealed class AuthEndpointsTests
{
    [Fact]
    public async Task Login_ValidActiveUser_Returns200With8HourJwtClaimsAndUserSummary()
    {
        using var factory = new SiteApiWebApplicationFactory();
        var hashedPassword = factory.HashV2Password("Pass1234!");

        await factory.SeedAsync(db => db.UserDetails.Add(new UserDetail
        {
            Id = "usr-super-1",
            FullName = "Aarav Patel",
            ContactNumber = "9876543210",
            Email = "aarav@site.local",
            Role = "SuperAdmin",
            Status = "Active",
            Password = hashedPassword
        }));

        using var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/v2/auth/login", new LoginRequest
        {
            Email = "AARAV@site.local",
            Password = "Pass1234!"
        });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var body = await response.Content.ReadFromJsonAsync<LoginResponse>();
        Assert.NotNull(body);
        Assert.False(string.IsNullOrWhiteSpace(body.Token));
        Assert.Equal("usr-super-1", body.User.Id);
        Assert.Equal("Aarav Patel", body.User.FullName);
        Assert.Equal("aarav@site.local", body.User.Email);
        Assert.Equal("SuperAdmin", body.User.Role);

        var handler = new JwtSecurityTokenHandler();
        var jwt = handler.ReadJwtToken(body.Token);
        Assert.Equal(SiteApiWebApplicationFactory.TestIssuer, jwt.Issuer);
        Assert.Contains(SiteApiWebApplicationFactory.TestAudience, jwt.Audiences);
        Assert.Equal("usr-super-1", jwt.Subject);
        Assert.Equal("aarav@site.local", jwt.Claims.First(c => c.Type == JwtRegisteredClaimNames.Email).Value);
        Assert.Equal("Aarav Patel", jwt.Claims.First(c => c.Type == JwtRegisteredClaimNames.UniqueName).Value);
        Assert.Equal("SuperAdmin", jwt.Claims.First(c => c.Type == "role").Value);
        Assert.InRange((jwt.ValidTo - jwt.ValidFrom).TotalHours, 7.9, 8.1);
    }

    [Fact]
    public async Task Login_LegacyV1PasswordHash_SucceedsAndTransparentlyUpgradesToV2Hash()
    {
        using var factory = new SiteApiWebApplicationFactory();
        var legacyHash = SiteApiWebApplicationFactory.CreateLegacyV1Hash("LegacyPass9");

        await factory.SeedAsync(db => db.UserDetails.Add(new UserDetail
        {
            Id = "usr-legacy-1",
            FullName = "Legacy User",
            ContactNumber = "9000000001",
            Email = "legacy@site.local",
            Role = "Supervisor",
            Status = "Active",
            Password = legacyHash
        }));

        using var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/v2/auth/login", new LoginRequest
        {
            Email = "legacy@site.local",
            Password = "LegacyPass9"
        });

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var updatedUser = await factory.FindUserAsync("usr-legacy-1");
        Assert.NotNull(updatedUser);
        Assert.StartsWith("v2.", updatedUser.Password, StringComparison.Ordinal);

        // Second login with upgraded hash must also succeed
        var secondResponse = await client.PostAsJsonAsync("/api/v2/auth/login", new LoginRequest
        {
            Email = "legacy@site.local",
            Password = "LegacyPass9"
        });
        Assert.Equal(HttpStatusCode.OK, secondResponse.StatusCode);
    }

    [Fact]
    public async Task Login_WrongPassword_Returns401ProblemDetails()
    {
        using var factory = new SiteApiWebApplicationFactory();
        var hashedPassword = factory.HashV2Password("Correct123");

        await factory.SeedAsync(db => db.UserDetails.Add(new UserDetail
        {
            Id = "usr-1",
            FullName = "Test User",
            ContactNumber = "9000000002",
            Email = "user@site.local",
            Role = "Employee",
            Status = "Active",
            Password = hashedPassword
        }));

        using var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/v2/auth/login", new LoginRequest
        {
            Email = "user@site.local",
            Password = "WrongPassword"
        });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(problem);
        Assert.Equal(401, problem.Status);
    }

    [Fact]
    public async Task Login_UnknownEmail_Returns401ProblemDetails()
    {
        using var factory = new SiteApiWebApplicationFactory();
        using var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/v2/auth/login", new LoginRequest
        {
            Email = "nobody@site.local",
            Password = "Password123"
        });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Login_InactiveAccount_Returns403ProblemDetails()
    {
        using var factory = new SiteApiWebApplicationFactory();
        var hashedPassword = factory.HashV2Password("ActivePass1");

        await factory.SeedAsync(db => db.UserDetails.Add(new UserDetail
        {
            Id = "usr-inactive",
            FullName = "Inactive User",
            ContactNumber = "9000000003",
            Email = "inactive@site.local",
            Role = "Manager",
            Status = "Inactive",
            Password = hashedPassword
        }));

        using var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/v2/auth/login", new LoginRequest
        {
            Email = "inactive@site.local",
            Password = "ActivePass1"
        });

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.NotNull(problem);
        Assert.Equal(403, problem.Status);
    }

    [Fact]
    public async Task ChangePassword_Unauthenticated_Returns401()
    {
        using var factory = new SiteApiWebApplicationFactory();
        using var client = factory.CreateClient();

        var response = await client.PostAsJsonAsync("/api/v2/auth/change-password", new ChangePasswordRequest
        {
            CurrentPassword = "OldPass123",
            NewPassword = "NewPass123",
            ConfirmPassword = "NewPass123"
        });

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task ChangePassword_ValidRequest_UpdatesHashAndAllowsNewLogin()
    {
        using var factory = new SiteApiWebApplicationFactory();
        var hashedPassword = factory.HashV2Password("Initial123");

        await factory.SeedAsync(db => db.UserDetails.Add(new UserDetail
        {
            Id = "usr-cp-1",
            FullName = "Change Pass User",
            ContactNumber = "9000000004",
            Email = "changepass@site.local",
            Role = "Admin",
            Status = "Active",
            Password = hashedPassword
        }));

        using var client = factory.CreateClient();

        var loginResp = await client.PostAsJsonAsync("/api/v2/auth/login", new LoginRequest
        {
            Email = "changepass@site.local",
            Password = "Initial123"
        });
        var loginBody = await loginResp.Content.ReadFromJsonAsync<LoginResponse>();
        Assert.NotNull(loginBody);

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", loginBody.Token);

        // Wrong current password -> 400
        var badChange = await client.PostAsJsonAsync("/api/v2/auth/change-password", new ChangePasswordRequest
        {
            CurrentPassword = "WrongCurrent1",
            NewPassword = "Updated999",
            ConfirmPassword = "Updated999"
        });
        Assert.Equal(HttpStatusCode.BadRequest, badChange.StatusCode);

        // Weak password -> 400
        var weakChange = await client.PostAsJsonAsync("/api/v2/auth/change-password", new ChangePasswordRequest
        {
            CurrentPassword = "Initial123",
            NewPassword = "onlyletters",
            ConfirmPassword = "onlyletters"
        });
        Assert.Equal(HttpStatusCode.BadRequest, weakChange.StatusCode);

        // Valid change -> 200
        var goodChange = await client.PostAsJsonAsync("/api/v2/auth/change-password", new ChangePasswordRequest
        {
            CurrentPassword = "Initial123",
            NewPassword = "Updated999",
            ConfirmPassword = "Updated999"
        });
        Assert.Equal(HttpStatusCode.OK, goodChange.StatusCode);

        // Old password now fails with 401; new password succeeds with 200
        client.DefaultRequestHeaders.Authorization = null;
        var oldLogin = await client.PostAsJsonAsync("/api/v2/auth/login", new LoginRequest
        {
            Email = "changepass@site.local",
            Password = "Initial123"
        });
        Assert.Equal(HttpStatusCode.Unauthorized, oldLogin.StatusCode);

        var newLogin = await client.PostAsJsonAsync("/api/v2/auth/login", new LoginRequest
        {
            Email = "changepass@site.local",
            Password = "Updated999"
        });
        Assert.Equal(HttpStatusCode.OK, newLogin.StatusCode);
    }

    [Fact]
    public async Task RemovedPasswordlessMobileEndpoints_Return404()
    {
        using var factory = new SiteApiWebApplicationFactory();
        using var client = factory.CreateClient();

        var tokenResp = await client.GetAsync("/api/Login/jwt-Token/For-Mobile-Number?mobileNumber=9876543210");
        var checkResp = await client.GetAsync("/api/Login/Check-Number?mobileNumber=9876543210");

        Assert.Equal(HttpStatusCode.NotFound, tokenResp.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, checkResp.StatusCode);
    }
}
