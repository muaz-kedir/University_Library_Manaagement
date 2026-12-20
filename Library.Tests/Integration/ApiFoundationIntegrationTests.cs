using System.Net;
using System.Text.Json;
using Library.Api.Extensions;
using Library.Api.Middleware;
using Library.Tests.Fixtures;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Xunit;

namespace Library.Tests.Integration;

public class ApiFoundationIntegrationTests
{
    [Fact]
    public async Task HealthLivenessAndReadinessReturn200WithLivePostgreSql()
    {
        await using var factory = new ApiFoundationFactory("Development");
        using var client = factory.CreateClient();

        var rootHealth = await client.GetAsync("/health");
        Assert.Equal(HttpStatusCode.OK, rootHealth.StatusCode);
        Assert.True(rootHealth.Headers.Contains(CorrelationIdMiddleware.HeaderName));

        var live = await client.GetAsync("/health/live");
        Assert.Equal(HttpStatusCode.OK, live.StatusCode);

        var ready = await client.GetAsync("/health/ready");
        Assert.Equal(HttpStatusCode.OK, ready.StatusCode);
        var readyBody = await ready.Content.ReadAsStringAsync();
        using var doc = JsonDocument.Parse(readyBody);
        Assert.Equal("Healthy", doc.RootElement.GetProperty("status").GetString());
        Assert.Equal("Healthy", doc.RootElement.GetProperty("checks").GetProperty("postgresql").GetProperty("status").GetString());
    }

    [Fact]
    public async Task SwaggerOpenApiV1IncludesJwtSecuritySchemeInDevelopment()
    {
        await using var factory = new ApiFoundationFactory("Development");
        using var client = factory.CreateClient();

        var swagger = await client.GetAsync("/swagger/v1/swagger.json");
        Assert.Equal(HttpStatusCode.OK, swagger.StatusCode);

        var json = await swagger.Content.ReadAsStringAsync();
        using var doc = JsonDocument.Parse(json);
        Assert.Equal("University Library Management System API", doc.RootElement.GetProperty("info").GetProperty("title").GetString());
        Assert.Equal("v1", doc.RootElement.GetProperty("info").GetProperty("version").GetString());
        Assert.True(doc.RootElement.GetProperty("components").GetProperty("securitySchemes").TryGetProperty("Bearer", out _));
    }

    [Fact]
    public async Task SwaggerIsDisabledInProductionByDefault()
    {
        await using var factory = new ApiFoundationFactory("Production");
        using var client = factory.CreateClient();

        var swagger = await client.GetAsync("/swagger/v1/swagger.json");
        Assert.Equal(HttpStatusCode.NotFound, swagger.StatusCode);
    }

    [Fact]
    public async Task CorsAllowsConfiguredOriginAndBlocksUnknownOrigin()
    {
        await using var factory = new ApiFoundationFactory("Development");
        using var client = factory.CreateClient();

        var allowed = new HttpRequestMessage(HttpMethod.Options, "/health");
        allowed.Headers.Add("Origin", "http://localhost:5173");
        allowed.Headers.Add("Access-Control-Request-Method", "GET");
        var allowedResp = await client.SendAsync(allowed);
        Assert.True(allowedResp.Headers.TryGetValues("Access-Control-Allow-Origin", out var values));
        Assert.Equal("http://localhost:5173", values.Single());

        var blocked = new HttpRequestMessage(HttpMethod.Options, "/health");
        blocked.Headers.Add("Origin", "https://evil.example.com");
        blocked.Headers.Add("Access-Control-Request-Method", "GET");
        var blockedResp = await client.SendAsync(blocked);
        Assert.False(blockedResp.Headers.Contains("Access-Control-Allow-Origin"));
    }

    [Fact]
    public async Task JwtAuthenticationAndRolePoliciesAreConfiguredProperly()
    {
        await using var factory = new ApiFoundationFactory("Development");
        using var scope = factory.Services.CreateScope();

        var authSchemes = scope.ServiceProvider.GetRequiredService<IAuthenticationSchemeProvider>();
        var defaultScheme = await authSchemes.GetDefaultAuthenticateSchemeAsync();
        Assert.Equal(JwtBearerDefaults.AuthenticationScheme, defaultScheme?.Name);

        var jwtBearerOpts = scope.ServiceProvider
            .GetRequiredService<IOptionsMonitor<JwtBearerOptions>>()
            .Get(JwtBearerDefaults.AuthenticationScheme);
        Assert.True(jwtBearerOpts.TokenValidationParameters.ValidateIssuer);
        Assert.True(jwtBearerOpts.TokenValidationParameters.ValidateAudience);
        Assert.True(jwtBearerOpts.TokenValidationParameters.ValidateIssuerSigningKey);
        Assert.True(jwtBearerOpts.TokenValidationParameters.ValidateLifetime);

        var policyProvider = scope.ServiceProvider.GetRequiredService<IAuthorizationPolicyProvider>();
        Assert.NotNull(await policyProvider.GetPolicyAsync(AuthorizationPolicies.StaffOnly));
        Assert.NotNull(await policyProvider.GetPolicyAsync(AuthorizationPolicies.ManagerOnly));
    }

    [Fact]
    public async Task CorrelationIdHeaderIsEchoedWhenSupplied()
    {
        await using var factory = new ApiFoundationFactory("Development");
        using var client = factory.CreateClient();

        var req = new HttpRequestMessage(HttpMethod.Get, "/health/live");
        req.Headers.Add(CorrelationIdMiddleware.HeaderName, "ulms-corr-999");
        var resp = await client.SendAsync(req);

        Assert.Equal(HttpStatusCode.OK, resp.StatusCode);
        Assert.Equal("ulms-corr-999", resp.Headers.GetValues(CorrelationIdMiddleware.HeaderName).Single());
    }
}
