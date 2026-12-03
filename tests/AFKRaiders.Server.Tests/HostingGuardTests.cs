using AFKRaiders.Server.Realtime;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using System.Net;
using System.Net.Http.Json;

namespace AFKRaiders.Server.Tests;

public sealed class HostingGuardTests
{
    [Theory]
    [InlineData("Development", false, true)]
    [InlineData("LiveTesting", false, false)]
    [InlineData("LiveTesting", true, true)]
    [InlineData("Production", false, false)]
    [InlineData("Production", true, false)]
    public async Task RoutesAndSchedulerRequireAnExplicitlyAllowedInMemoryRuntime(
        string environment,
        bool liveTestingEnabled,
        bool expectedEnabled)
    {
        await using var factory = new GuardedApplicationFactory(environment, liveTestingEnabled);
        using var client = factory.CreateClient();

        var status = await client.GetAsync("/api/dev/status");
        var hubNegotiate = await client.PostAsync("/hubs/raid/negotiate?negotiateVersion=1", content: null);
        var raidClockCount = factory.Services.GetServices<IHostedService>()
            .Count(service => service is RaidClock);

        if (expectedEnabled)
        {
            Assert.Equal(HttpStatusCode.OK, status.StatusCode);
            Assert.NotEqual(HttpStatusCode.NotFound, hubNegotiate.StatusCode);
            Assert.Equal(1, raidClockCount);
        }
        else
        {
            Assert.Equal(HttpStatusCode.NotFound, status.StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, hubNegotiate.StatusCode);
            Assert.Equal(0, raidClockCount);

            var blockedRoutes = new[]
            {
                new HttpRequestMessage(HttpMethod.Get, "/api/dev/catalog"),
                new HttpRequestMessage(HttpMethod.Get, "/api/dev/handler"),
                new HttpRequestMessage(HttpMethod.Get, "/api/dev/handler/comms"),
                new HttpRequestMessage(HttpMethod.Post, "/api/dev/handlers/enroll"),
                new HttpRequestMessage(HttpMethod.Put, "/api/dev/handler/duty"),
                new HttpRequestMessage(HttpMethod.Post, "/api/dev/handler/ready-up"),
                new HttpRequestMessage(HttpMethod.Post, "/api/dev/handler/item/appraise"),
                new HttpRequestMessage(HttpMethod.Post, "/api/dev/handler/support/action"),
                new HttpRequestMessage(HttpMethod.Post, "/api/dev/handler/pocket/designate"),
                new HttpRequestMessage(HttpMethod.Post, "/api/dev/raids"),
                new HttpRequestMessage(HttpMethod.Post, "/api/dev/raids/join"),
                new HttpRequestMessage(HttpMethod.Get, "/api/raids/private-check")
            };

            foreach (var request in blockedRoutes)
            {
                using var response = await client.SendAsync(request);
                Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
            }
        }
    }

    [Theory]
    [InlineData("Development", false, true)]
    [InlineData("LiveTesting", true, true)]
    [InlineData("Production", true, false)]
    public async Task HealthReportsOnlyNonPrivateRuntimeMetadata(
        string environment,
        bool liveTestingEnabled,
        bool gameplayEnabled)
    {
        await using var factory = new GuardedApplicationFactory(environment, liveTestingEnabled);
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/health");
        var payload = await response.Content.ReadFromJsonAsync<HealthPayload>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(payload);
        Assert.Equal("AFK Raiders Online", payload.Service);
        Assert.Equal(environment, payload.Environment);
        Assert.Equal("desperanza-bal-4-arm3-econ3b-v1", payload.RulesVersion);
        Assert.Equal("InMemory", payload.StatePersistence);
        Assert.Equal(gameplayEnabled, payload.GameplayEndpointsEnabled);
    }

    [Fact]
    public async Task RestartedProcessCannotRestoreAnInMemoryDevelopmentSession()
    {
        var firstProcess = new GuardedApplicationFactory("LiveTesting", true);
        using var firstClient = firstProcess.CreateClient();
        var enrollment = await firstClient.PostAsJsonAsync("/api/dev/handlers/enroll", new
        {
            slot = "raider-one",
            requestId = Guid.NewGuid().ToString()
        });
        var access = await enrollment.Content.ReadFromJsonAsync<EnrollmentPayload>();
        Assert.NotNull(access);

        await firstProcess.DisposeAsync();
        await using var restartedProcess = new GuardedApplicationFactory("LiveTesting", true);
        using var restartedClient = restartedProcess.CreateClient();
        restartedClient.DefaultRequestHeaders.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", access.AccessToken);

        var response = await restartedClient.GetAsync("/api/dev/handler");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    private sealed class GuardedApplicationFactory(
        string environment,
        bool liveTestingEnabled) : WebApplicationFactory<Program>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment(environment);
            builder.UseSetting("LiveTesting:Enabled", liveTestingEnabled.ToString());
        }
    }

    private sealed record HealthPayload(
        string Service,
        string Environment,
        string RulesVersion,
        string StatePersistence,
        bool GameplayEndpointsEnabled);

    private sealed record EnrollmentPayload(string AccessToken);
}
