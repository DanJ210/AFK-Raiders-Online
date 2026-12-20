using AFKRaiders.Server.Domain;
using AFKRaiders.Server.Content;
using AFKRaiders.Server.Identity;
using AFKRaiders.Server.Realtime;
using AFKRaiders.Server.Hosting;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Configuration;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace AFKRaiders.Server.Tests;

public sealed class HostingGuardTests
{
    [Fact]
    public async Task StartupValidatesHubActivityCatalogAndEnablesSelection()
    {
        await using var factory = new GuardedApplicationFactory("Development", false);
        using var client = factory.CreateClient();

        var content = factory.Services.GetRequiredService<ActivityContent>();
        var selector = factory.Services.GetRequiredService<ActivitySelector>();

        Assert.Equal(9, content.Activities.Count);
        Assert.All(content.Activities, activity =>
            Assert.True(activity.Context.Kind is "HUB" or "KNOCKED_OUT"));
        Assert.NotNull(selector.TrySelect(new ActivitySelectionRequest(
            "startup-disabled",
            "HUB",
            HubPlaceId: "handler-certification-office")));
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/health")).StatusCode);
    }

    [Fact]
    public void LiveTestingWorldCapacityIsSnapshottedForThePolicyLifetime()
    {
        var configuration = new ConfigurationManager();
        configuration["LiveTesting:Enabled"] = "true";
        configuration["LiveTesting:WorldRaidCapacity"] = "7";
        var environment = new TestHostEnvironment
        {
            EnvironmentName = InMemoryGameplayRuntimePolicy.LiveTestingEnvironmentName
        };
        var policy = new InMemoryGameplayRuntimePolicy(environment, configuration);

        Assert.Equal(7, policy.WorldRaidCapacity);
        configuration["LiveTesting:WorldRaidCapacity"] = "200";
        Assert.Equal(7, policy.WorldRaidCapacity);
    }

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
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost")
        });

        var status = await client.GetAsync("/api/dev/status");
        var gameplayStatus = await client.GetAsync("/api/gameplay/status");
        client.DefaultRequestHeaders.Add("X-CSRF-TOKEN", await CsrfToken(client));
        var hubNegotiate = await client.PostAsync("/hubs/raid/negotiate?negotiateVersion=1", content: null);
        var raidClockCount = factory.Services.GetServices<IHostedService>()
            .Count(service => service is RaidClock);

        if (expectedEnabled)
        {
            Assert.Equal(HttpStatusCode.OK, status.StatusCode);
            Assert.Equal(HttpStatusCode.OK, gameplayStatus.StatusCode);
            Assert.NotEqual(HttpStatusCode.NotFound, hubNegotiate.StatusCode);
            Assert.Equal(1, raidClockCount);
        }
        else
        {
            Assert.Equal(HttpStatusCode.NotFound, status.StatusCode);
            Assert.Equal(HttpStatusCode.NotFound, gameplayStatus.StatusCode);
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
        Assert.Equal("desperanza-bal-4-arm3-econ3b-ko1-v1", payload.RulesVersion);
        Assert.Equal("InMemory", payload.StatePersistence);
        Assert.Equal(gameplayEnabled, payload.GameplayEndpointsEnabled);
        Assert.Equal(gameplayEnabled ? "Everyone" : "Off", payload.GameplayMode);
        Assert.Equal(environment == "LiveTesting" && liveTestingEnabled ? 200 : 2,
            payload.WorldRaidCapacity);
    }

    [Theory]
    [InlineData("AllowList")]
    [InlineData("Everyone")]
    public void ProductionEnabledModesWithoutDurablePersistenceFailAtStartup(string mode)
    {
        using var factory = new GuardedApplicationFactory(
            "Production",
            liveTestingEnabled: false,
            gameplayMode: mode);

        var error = Assert.Throws<InvalidOperationException>(() => factory.CreateClient());

        Assert.Contains(
            "requires a durable ConnectionStrings:AfkRaidersSql configuration",
            error.Message,
            StringComparison.Ordinal);
    }

    [Theory]
    [InlineData("AllowList")]
    [InlineData("Everyone")]
    public async Task ProductionEnabledModesUseSafeRoutesAndScheduler(
        string mode)
    {
        await using var factory = new GuardedApplicationFactory(
            "Production",
            liveTestingEnabled: false,
            gameplayMode: mode,
            durablePersistenceConfigured: true);
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost")
        });

        Assert.Equal(
            HttpStatusCode.Unauthorized,
            (await client.GetAsync("/api/gameplay/status")).StatusCode);
        Assert.Equal(
            HttpStatusCode.NotFound,
            (await client.GetAsync("/api/dev/status")).StatusCode);
        Assert.Equal(
            HttpStatusCode.NotFound,
            (await client.GetAsync("/api/dev/catalog")).StatusCode);
        client.DefaultRequestHeaders.Add("X-CSRF-TOKEN", await CsrfToken(client));
        Assert.Equal(HttpStatusCode.Unauthorized,
            (await client.PostAsync("/hubs/raid/negotiate?negotiateVersion=1", content: null)).StatusCode);
        Assert.Equal(1, factory.Services.GetServices<IHostedService>()
            .Count(service => service is RaidClock));
        var health = await client.GetFromJsonAsync<HealthPayload>("/health");
        Assert.True(health!.GameplayEndpointsEnabled);
        Assert.Equal(mode, health.GameplayMode);
    }

    [Fact]
    public async Task RestartedProcessCannotRestoreAnInMemoryDevelopmentSession()
    {
        var firstProcess = new GuardedApplicationFactory("Development", false);
        using var firstClient = firstProcess.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost")
        });
        firstClient.DefaultRequestHeaders.Add("X-CSRF-TOKEN", await CsrfToken(firstClient));
        var pending = await firstClient.PostAsJsonAsync("/api/auth/development", new { slot = "raider-one" });
        Assert.Equal(HttpStatusCode.OK, pending.StatusCode);
        firstClient.DefaultRequestHeaders.Remove("X-CSRF-TOKEN");
        firstClient.DefaultRequestHeaders.Add("X-CSRF-TOKEN", await CsrfToken(firstClient));
        var confirmation = await firstClient.PostAsJsonAsync("/api/auth/confirm-age", new { confirmed = true });
        Assert.Equal(HttpStatusCode.OK, confirmation.StatusCode);
        var cookie = Assert.Single(confirmation.Headers.GetValues("Set-Cookie"),
            value => value.StartsWith("__Host-afk-session=", StringComparison.Ordinal)).Split(';')[0];

        await firstProcess.DisposeAsync();
        await using var restartedProcess = new GuardedApplicationFactory("Development", false);
        using var restartedClient = restartedProcess.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
            HandleCookies = false
        });
        restartedClient.DefaultRequestHeaders.Add("Cookie", cookie);

        var response = await restartedClient.GetAsync("/api/dev/handler");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    private static async Task<string> CsrfToken(HttpClient client)
    {
        var response = await client.GetFromJsonAsync<JsonElement>("/api/auth/csrf");
        return response.GetProperty("token").GetString()!;
    }

    private sealed class GuardedApplicationFactory(
        string environment,
        bool liveTestingEnabled,
        string gameplayMode = "Off",
        bool durablePersistenceConfigured = false) : WebApplicationFactory<Program>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment(environment);
            builder.UseSetting("LiveTesting:Enabled", liveTestingEnabled.ToString());
            builder.UseSetting("Identity:DevelopmentSignInEnabled", "true");
            builder.UseSetting("Gameplay:Mode", gameplayMode);
            if (durablePersistenceConfigured)
            {
                builder.UseSetting(
                    "ConnectionStrings:AfkRaidersSql",
                    "Server=(localdb)\\MSSQLLocalDB;Database=AfkRaidersHostingGuard;Trusted_Connection=True;TrustServerCertificate=True");
                builder.ConfigureServices(services =>
                {
                    services.RemoveAll<IGameStateStore>();
                    services.AddSingleton<IGameStateStore, InMemoryGameStateStore>();
                    services.RemoveAll<IRevocableTicketStore>();
                    services.AddSingleton<IRevocableTicketStore, InMemoryTicketStore>();
                    services.AddDataProtection().UseEphemeralDataProtectionProvider();
                });
            }
        }
    }

    private sealed record HealthPayload(
        string Service,
        string Environment,
        string RulesVersion,
        string StatePersistence,
        bool GameplayEndpointsEnabled,
        string GameplayMode,
        int WorldRaidCapacity);

    private sealed class TestHostEnvironment : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = Environments.Production;
        public string ApplicationName { get; set; } = "AFKRaiders.Server.Tests";
        public string ContentRootPath { get; set; } = AppContext.BaseDirectory;
        public Microsoft.Extensions.FileProviders.IFileProvider ContentRootFileProvider
        {
            get => new Microsoft.Extensions.FileProviders.NullFileProvider();
            set { }
        }
    }

}
