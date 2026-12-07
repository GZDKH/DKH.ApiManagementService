using System.Net;
using System.Text.Json;
using DKH.ApiManagementService.Api.Controllers.DeveloperPortal.V1;
using DKH.Platform.RestfulApi;
using FluentAssertions;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using PlatformHost = DKH.Platform.Platform;

namespace DKH.ApiManagementService.IntegrationTests.Integration.OpenApi;

[Trait("Category", "Integration")]
public sealed class ApiManagementOpenApiTests
{
    [Fact]
    public async Task NamedDocument_DescribesConfiguredPortalAndWebhookOperationsAsync()
    {
        await using var app = await PlatformHost.CreateWeb(["--contentRoot", GetApiDirectory()])
            .ConfigurePlatformWebApplicationBuilder(builder => builder.WebHost.UseTestServer())
            .AddPlatformRestfulApi(api => api
                .ConfigureConfiguration()
                .ConfigureMvc(mvc => mvc.AddApplicationPart(typeof(DeveloperPortalController).Assembly)))
            .BuildAsync();

        await app.StartAsync();
        using var client = app.GetTestClient();
        using var response = await client.GetAsync("/openapi/api-management.json");
        var content = await response.Content.ReadAsStringAsync();

        response.StatusCode.Should().Be(HttpStatusCode.OK, "the configured document must generate successfully: {0}", content);
        using var document = JsonDocument.Parse(content);
        var root = document.RootElement;
        root.GetProperty("openapi").GetString().Should().StartWith("3.0.");
        root.GetProperty("info").GetProperty("title").GetString().Should().Be("DKH Public API Management");
        root.GetProperty("info").GetProperty("version").GetString().Should().Be("v1");

        var paths = root.GetProperty("paths");
        AssertResponses(paths, "/api/v1/developer-portal/documents", "get", "200");
        AssertResponses(paths, "/api/v1/webhook-subscriptions", "get", "200", "403");
        AssertResponses(paths, "/api/v1/webhook-subscriptions", "post", "201", "403");
        AssertResponses(paths, "/api/v1/webhook-subscriptions/{id}", "get", "200", "403", "404");
        AssertResponses(paths, "/api/v1/webhook-subscriptions/{id}", "put", "200", "403", "404");
        AssertResponses(paths, "/api/v1/webhook-subscriptions/{id}/disable", "post", "204", "403", "404");
        AssertResponses(paths, "/api/v1/webhook-subscriptions/{id}/rotate-secret", "post", "200", "403", "404");
    }

    private static void AssertResponses(JsonElement paths, string path, string method, params string[] statusCodes)
    {
        var responses = paths.GetProperty(path).GetProperty(method).GetProperty("responses");
        responses.EnumerateObject().Select(response => response.Name)
            .Should().Contain(statusCodes, "{0} {1} must preserve its documented responses", method, path);
    }

    private static string GetApiDirectory()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null && !File.Exists(Path.Combine(directory.FullName, "DKH.ApiManagementService.slnx")))
        {
            directory = directory.Parent;
        }

        directory.Should().NotBeNull("the test must run from inside the ApiManagementService repository");
        return Path.Combine(directory!.FullName, "DKH.ApiManagementService.Api");
    }
}
