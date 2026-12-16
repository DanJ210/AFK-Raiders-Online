using System.Net;
using System.Net.Http.Json;
using System.Net.WebSockets;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using AFKRaiders.Server.Domain;
using AFKRaiders.Server.Identity;
using AFKRaiders.Server.Realtime;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;

namespace AFKRaiders.Server.Tests;

public sealed class IdentityTests
{
    [Fact]
    public async Task DevelopmentSignInRequiresAgeAndUsesRevocableSecureCookie()
    {
        await using var factory = new IdentityFactory();
        using var client = factory.CreateClient(ClientOptions());
        var noCsrf = await client.PostAsJsonAsync("/api/auth/development", new { slot = "raider-one" });
        Assert.Equal(HttpStatusCode.BadRequest, noCsrf.StatusCode);

        var pending = await SendAsync(client, HttpMethod.Post, "/api/auth/development", new { slot = "raider-one" });
        Assert.Equal(HttpStatusCode.OK, pending.StatusCode);
        Assert.Equal("age-required", await SessionState(client));
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/dev/handler")).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest,
            (await SendAsync(client, HttpMethod.Post, "/api/auth/confirm-age", new { confirmed = false })).StatusCode);

        var confirm = await SendAsync(client, HttpMethod.Post, "/api/auth/confirm-age", new { confirmed = true });
        Assert.Equal(HttpStatusCode.OK, confirm.StatusCode);
        var cookie = Assert.Single(confirm.Headers.GetValues("Set-Cookie"),
            value => value.StartsWith("__Host-afk-session=", StringComparison.Ordinal));
        Assert.Contains("secure", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("httponly", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("samesite=lax", cookie, StringComparison.OrdinalIgnoreCase);
        Assert.Equal("authenticated", await SessionState(client));
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/dev/handler")).StatusCode);

        Assert.Equal(HttpStatusCode.OK,
            (await SendAsync(client, HttpMethod.Post, "/api/auth/signout", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/dev/handler")).StatusCode);
    }

    [Theory]
    [InlineData("Production")]
    [InlineData("LiveTesting")]
    public async Task DevelopmentSignInCannotBeEnabledOutsideDevelopment(string environment)
    {
        await using var factory = new IdentityFactory(environment);
        using var client = factory.CreateClient(ClientOptions());
        var response = await SendAsync(client, HttpMethod.Post, "/api/auth/development", new { slot = "raider-one" });
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        response = await SendAsync(client, HttpMethod.Post,
            "/api/auth/development/observation-cohort", null);
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task DevelopmentObservationCohortCreatesFiveDistinctAutonomousRaidersIdempotently()
    {
        await using var factory = new IdentityFactory();
        using var bootstrap = factory.CreateClient(ClientOptions());
        var expectedSlots = new[]
        {
            "raider-003", "raider-004", "raider-005", "raider-006", "raider-007"
        };

        for (var attempt = 0; attempt < 2; attempt++)
        {
            var seeded = await SendAsync(bootstrap, HttpMethod.Post,
                "/api/auth/development/observation-cohort", null);
            Assert.Equal(HttpStatusCode.OK, seeded.StatusCode);
            Assert.Equal(expectedSlots, (await seeded.Content.ReadFromJsonAsync<JsonElement>())
                .GetProperty("slots").EnumerateArray().Select(slot => slot.GetString()));
        }
        Assert.Equal(HttpStatusCode.BadRequest, (await SendAsync(bootstrap, HttpMethod.Post,
            "/api/auth/development", new { slot = "raider-008" })).StatusCode);

        var clients = expectedSlots.Select(_ => factory.CreateClient(ClientOptions())).ToArray();
        try
        {
            var playerIds = new List<string>();
            foreach (var (client, slot) in clients.Zip(expectedSlots))
            {
                await SignIn(client, slot);
                var projection = await GetJson(client, "/api/dev/handler");
                playerIds.Add(projection.GetProperty("playerId").GetString()!);
                Assert.True(projection.GetProperty("dutyEnabled").GetBoolean());
                Assert.True(projection.GetProperty("isHome").GetBoolean());
            }

            Assert.Equal(5, playerIds.Distinct(StringComparer.Ordinal).Count());
            var residents = (await GetJson(clients[0], "/api/dev/handler"))
                .GetProperty("hubResidents")
                .EnumerateArray()
                .Select(resident => resident.GetProperty("slot").GetString())
                .ToHashSet(StringComparer.Ordinal);
            Assert.All(expectedSlots, slot => Assert.Contains(slot, residents));
        }
        finally
        {
            foreach (var client in clients) client.Dispose();
        }
    }

    [Fact]
    public async Task InsecureIdentityRequestsFailExplicitly()
    {
        await using var factory = new IdentityFactory();
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("http://localhost"),
            AllowAutoRedirect = false
        });
        client.DefaultRequestHeaders.Add("X-Forwarded-Proto", "https");
        using var response = await client.GetAsync("/api/auth/csrf");
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("HttpsRequired",
            (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("error").GetString());
    }

    [Theory]
    [InlineData("192.0.2.10", HttpStatusCode.OK)]
    [InlineData("192.0.2.11", HttpStatusCode.BadRequest)]
    public async Task ForwardedHttpsIsAcceptedOnlyFromAConfiguredProxy(string remoteAddress, HttpStatusCode expected)
    {
        await using var factory = new IdentityFactory(remoteAddress: remoteAddress, trustedProxy: "192.0.2.10");
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("http://localhost"),
            AllowAutoRedirect = false
        });
        client.DefaultRequestHeaders.Add("X-Forwarded-Proto", "https");
        using var response = await client.GetAsync("/api/auth/csrf");
        Assert.Equal(expected, response.StatusCode);
    }

    [Fact]
    public async Task CrossOriginRequestsAreRejectedEvenWithAValidSessionAndAntiforgeryToken()
    {
        await using var factory = new IdentityFactory();
        using var client = factory.CreateClient(ClientOptions());
        await SignIn(client, "raider-one");
        var csrf = (await GetJson(client, "/api/auth/csrf")).GetProperty("token").GetString();
        using var request = new HttpRequestMessage(HttpMethod.Put, "/api/dev/handler/duty")
        {
            Content = JsonContent.Create(new { enabled = false })
        };
        request.Headers.Add("Origin", "https://other.localhost");
        request.Headers.Add("X-CSRF-TOKEN", csrf);
        using var response = await client.SendAsync(request);
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.True((await GetJson(client, "/api/dev/handler")).GetProperty("dutyEnabled").GetBoolean());
    }

    [Fact]
    public async Task SessionsExpireAfterFourteenDaysAndActivitySlidesExpiry()
    {
        await using var factory = new IdentityFactory();
        using var active = factory.CreateClient(ClientOptions());
        using var idle = factory.CreateClient(ClientOptions());
        await SignIn(active, "raider-one");
        await SignIn(idle, "raider-one");
        factory.Clock.Now += TimeSpan.FromDays(8);
        Assert.Equal(HttpStatusCode.OK, (await active.GetAsync("/api/dev/handler")).StatusCode);
        factory.Clock.Now += TimeSpan.FromDays(6);
        Assert.Equal(HttpStatusCode.Unauthorized, (await idle.GetAsync("/api/dev/handler")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await active.GetAsync("/api/dev/handler")).StatusCode);
        factory.Clock.Now += TimeSpan.FromDays(8);
        Assert.Equal(HttpStatusCode.Unauthorized, (await active.GetAsync("/api/dev/handler")).StatusCode);
    }

    [Fact]
    public async Task EveryHandlerEndpointAndRaidProjectionRequiresAnAccount()
    {
        await using var factory = new IdentityFactory();
        using var client = factory.CreateClient(ClientOptions());
        var requests = new (HttpMethod Method, string Path, object? Body)[]
        {
            (HttpMethod.Get, "/api/dev/handler", null),
            (HttpMethod.Get, "/api/dev/handler/comms", null),
            (HttpMethod.Put, "/api/dev/handler/duty", new { enabled = false }),
            (HttpMethod.Post, "/api/dev/handler/ready-up", new { commandId = "test" }),
            (HttpMethod.Post, "/api/dev/handler/item/appraise", new { catalogId = "bandage_white" }),
            (HttpMethod.Post, "/api/dev/handler/support/action", new { commandId = "test", actionType = "Calm" }),
            (HttpMethod.Post, "/api/dev/handler/pocket/designate", new { commandId = "test", itemInstanceId = (string?)null }),
            (HttpMethod.Get, "/api/raids/other-raid", null)
        };
        foreach (var (method, path, body) in requests)
        {
            using var response = await SendAsync(client, method, path, body);
            Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        }
    }

    [Fact]
    public async Task RepeatedSignInAttemptsAreRateLimited()
    {
        await using var factory = new IdentityFactory();
        using var client = factory.CreateClient(ClientOptions());
        for (var attempt = 0; attempt < 20; attempt++)
        {
            using var response = await SendAsync(client, HttpMethod.Post, "/api/auth/development", new { slot = "invalid" });
            Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        }
        using var limited = await SendAsync(client, HttpMethod.Post, "/api/auth/development", new { slot = "invalid" });
        Assert.Equal(HttpStatusCode.TooManyRequests, limited.StatusCode);
    }

    [Fact]
    public async Task RevokeAllSessionsAndSoftDeleteRecoveryAndCleanupAreAccountScoped()
    {
        await using var factory = new IdentityFactory();
        using var first = factory.CreateClient(ClientOptions());
        using var second = factory.CreateClient(ClientOptions());
        await SignIn(first, "raider-one");
        await SignIn(second, "raider-one");
        var original = await PlayerId(first);
        Assert.Equal(original, await PlayerId(second));
        Assert.Equal(HttpStatusCode.OK,
            (await SendAsync(first, HttpMethod.Post, "/api/auth/sessions/revoke-all", null)).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await first.GetAsync("/api/dev/handler")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await second.GetAsync("/api/dev/handler")).StatusCode);

        await SignIn(first, "raider-one");
        Assert.Equal(HttpStatusCode.OK, (await SendAsync(first, HttpMethod.Delete, "/api/auth/account", null)).StatusCode);
        await BeginDevelopmentSignIn(first, "raider-one");
        Assert.Equal("recovery-required", await SessionState(first));
        Assert.Equal(HttpStatusCode.OK, (await SendAsync(first, HttpMethod.Post, "/api/auth/recover", null)).StatusCode);
        Assert.Equal(original, await PlayerId(first));
        Assert.Equal(HttpStatusCode.OK, (await SendAsync(first, HttpMethod.Delete, "/api/auth/account", null)).StatusCode);

        var coordinator = factory.Services.GetRequiredService<RaidCoordinator>();
        var subject = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes("raider-one")));
        factory.Clock.Now += TimeSpan.FromDays(29);
        coordinator.CleanupDeletedIdentityAccounts();
        Assert.NotNull(coordinator.FindIdentityAccount("development", subject));
        factory.Clock.Now += TimeSpan.FromDays(1);
        coordinator.CleanupDeletedIdentityAccounts();
        Assert.Null(coordinator.FindIdentityAccount("development", subject));
        await SignIn(first, "raider-one");
        Assert.NotEqual(original, await PlayerId(first));
    }

    [Fact]
    public async Task DeletingAnActiveRaiderAllowsSettlementBeforeHardCleanup()
    {
        await using var factory = new IdentityFactory();
        using var owner = factory.CreateClient(ClientOptions());
        await SignIn(owner, "raider-one");
        Assert.Equal(HttpStatusCode.OK, (await SendAsync(owner, HttpMethod.Post,
            "/api/dev/handler/ready-up", new { commandId = "delete-active" })).StatusCode);
        factory.Clock.Now += TimeSpan.FromSeconds(30);
        var coordinator = factory.Services.GetRequiredService<RaidCoordinator>();
        coordinator.AdvanceRaids();
        Assert.NotEqual(JsonValueKind.Null,
            (await GetJson(owner, "/api/dev/handler")).GetProperty("currentRaidId").ValueKind);
        var subject = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes("raider-one")));
        var account = Assert.IsType<AccountRecord>(coordinator.FindIdentityAccount("development", subject));
        var token = coordinator.GetIdentityAccessToken(account.AccountId, account.SessionGeneration);
        Assert.Equal(HttpStatusCode.OK,
            (await SendAsync(owner, HttpMethod.Delete, "/api/auth/account", null)).StatusCode);

        factory.Clock.Now += TimeSpan.FromHours(1);
        coordinator.AdvanceRaids();
        Assert.True(coordinator.GetHandlerProjection(token).IsHome);
        factory.Clock.Now += TimeSpan.FromDays(30);
        coordinator.CleanupDeletedIdentityAccounts();

        Assert.Null(coordinator.FindIdentityAccount("development", subject));
    }

    [Fact]
    public async Task ASignInSnapshotCannotRegainAccessAfterRevocationOrDeletionRecovery()
    {
        await using var factory = new IdentityFactory();
        using var client = factory.CreateClient(ClientOptions());
        await SignIn(client, "raider-one");
        var coordinator = factory.Services.GetRequiredService<RaidCoordinator>();
        var subject = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes("raider-one")));
        var snapshot = Assert.IsType<AccountRecord>(coordinator.FindIdentityAccount("development", subject));

        coordinator.RevokeIdentitySessions(snapshot.AccountId, snapshot.SessionGeneration);
        Assert.Throws<RaidAccessException>(() =>
            coordinator.GetIdentityAccessToken(snapshot.AccountId, snapshot.SessionGeneration));
        Assert.Throws<RaidAccessException>(() => coordinator.ExecuteForIdentity(
            snapshot.AccountId, snapshot.SessionGeneration, token => coordinator.SetDuty(token, false)));
        var current = Assert.IsType<AccountRecord>(coordinator.FindIdentityAccount("development", subject));
        coordinator.DeleteIdentityAccount(current.AccountId, current.SessionGeneration);
        Assert.Throws<RaidAccessException>(() => coordinator.ExecuteForIdentity(
            current.AccountId, current.SessionGeneration, token => coordinator.SetDuty(token, true)));
        coordinator.RecoverIdentityAccount("development", subject);
        Assert.Throws<RaidAccessException>(() =>
            coordinator.GetIdentityAccessToken(current.AccountId, current.SessionGeneration));
        Assert.Throws<RaidAccessException>(() =>
            coordinator.DeleteIdentityAccount(current.AccountId, current.SessionGeneration));
    }

    [Fact]
    public async Task HandlerEndpointsResolveOnlyTheCookieAccountAndRejectAnotherRaid()
    {
        await using var factory = new IdentityFactory();
        using var one = factory.CreateClient(ClientOptions());
        using var two = factory.CreateClient(ClientOptions());
        await SignIn(one, "raider-one");
        var firstId = await PlayerId(one);
        Assert.Equal(HttpStatusCode.OK,
            (await SendAsync(one, HttpMethod.Post, "/api/dev/handler/ready-up", new { commandId = "ready-one" })).StatusCode);
        factory.Clock.Now += TimeSpan.FromSeconds(30);
        factory.Services.GetRequiredService<RaidCoordinator>().AdvanceRaids();
        var firstProjection = await GetJson(one, "/api/dev/handler");
        var raidId = firstProjection.GetProperty("currentRaidId").GetString();
        Assert.NotNull(raidId);
        await SignIn(two, "raider-two");
        var secondId = await PlayerId(two);
        Assert.NotEqual(firstId, secondId);
        Assert.Equal(HttpStatusCode.Unauthorized, (await two.GetAsync($"/api/raids/{raidId}")).StatusCode);
        Assert.Equal(secondId, (await GetJson(two, $"/api/dev/handler?playerId={firstId}"))
            .GetProperty("playerId").GetString());
        Assert.Equal(HttpStatusCode.OK, (await two.GetAsync($"/api/dev/handler/comms?playerId={firstId}")).StatusCode);

        var before = await GetJson(one, "/api/dev/handler");
        Assert.Equal(HttpStatusCode.OK,
            (await SendAsync(two, HttpMethod.Put, "/api/dev/handler/duty", new { enabled = false, playerId = firstId })).StatusCode);
        Assert.Equal(HttpStatusCode.OK,
            (await SendAsync(two, HttpMethod.Post, "/api/dev/handler/ready-up", new { commandId = "ready-two", playerId = firstId })).StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest,
            (await SendAsync(two, HttpMethod.Post, "/api/dev/handler/item/appraise", new { catalogId = "bandage_white", playerId = firstId })).StatusCode);
        await SendAsync(two, HttpMethod.Post, "/api/dev/handler/support/action",
            new { commandId = "support-two", actionType = "Spend", playerId = firstId });
        await SendAsync(two, HttpMethod.Post, "/api/dev/handler/pocket/designate",
            new { commandId = "pocket-two", itemInstanceId = (string?)null, playerId = firstId });
        var after = await GetJson(one, "/api/dev/handler");
        Assert.Equal(before.GetProperty("signalCurrent").GetInt32(), after.GetProperty("signalCurrent").GetInt32());
        Assert.Equal(before.GetProperty("dutyEnabled").GetBoolean(), after.GetProperty("dutyEnabled").GetBoolean());
        Assert.Equal(firstId, after.GetProperty("playerId").GetString());
    }

    [Fact]
    public async Task HubRejectsAnotherAccountsRaidAndRevocationClosesTheOwnersConnection()
    {
        await using var factory = new IdentityFactory();
        using var owner = factory.CreateClient(ClientOptions());
        using var other = factory.CreateClient(ClientOptions());
        var ownerCookie = await SignIn(owner, "raider-one");
        Assert.Equal(HttpStatusCode.OK,
            (await SendAsync(owner, HttpMethod.Post, "/api/dev/handler/ready-up", new { commandId = "hub-ready" })).StatusCode);
        factory.Clock.Now += TimeSpan.FromSeconds(30);
        factory.Services.GetRequiredService<RaidCoordinator>().AdvanceRaids();
        var raidId = (await GetJson(owner, "/api/dev/handler")).GetProperty("currentRaidId").GetString();
        Assert.NotNull(raidId);
        var otherCookie = await SignIn(other, "raider-two");
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(20));
        var ownerSocketClient = factory.Server.CreateWebSocketClient();
        ownerSocketClient.ConfigureRequest = request => request.Headers["Cookie"] = ownerCookie;
        using var ownerSocket = await ownerSocketClient.ConnectAsync(
            new Uri($"wss://localhost/hubs/raid?raidId={raidId}"), timeout.Token);
        var handshake = Encoding.UTF8.GetBytes("{\"protocol\":\"json\",\"version\":1}\u001e");
        await ownerSocket.SendAsync(handshake, WebSocketMessageType.Text, true, timeout.Token);
        var buffer = new byte[1024];
        var response = await ownerSocket.ReceiveAsync(buffer, timeout.Token);
        Assert.Equal(WebSocketMessageType.Text, response.MessageType);
        Assert.Equal("{}\u001e", Encoding.UTF8.GetString(buffer, 0, response.Count));

        var otherSocketClient = factory.Server.CreateWebSocketClient();
        otherSocketClient.ConfigureRequest = request => request.Headers["Cookie"] = otherCookie;
        using var otherSocket = await otherSocketClient.ConnectAsync(
            new Uri($"wss://localhost/hubs/raid?raidId={raidId}"), timeout.Token);
        await otherSocket.SendAsync(handshake, WebSocketMessageType.Text, true, timeout.Token);
        var rejectedMessages = await ReceiveUntilClose(otherSocket, timeout.Token);
        Assert.Equal("{}", rejectedMessages[0]);
        Assert.All(rejectedMessages.Skip(1), AssertSignalRCloseMessage);

        Assert.Equal(HttpStatusCode.OK,
            (await SendAsync(owner, HttpMethod.Post, "/api/auth/sessions/revoke-all", null)).StatusCode);
        Assert.All(await ReceiveUntilClose(ownerSocket, timeout.Token), AssertSignalRCloseMessage);
    }

    private static async Task<string[]> ReceiveUntilClose(WebSocket socket, CancellationToken cancellationToken)
    {
        using var content = new MemoryStream();
        var buffer = new byte[1024];
        while (true)
        {
            var message = await socket.ReceiveAsync(buffer, cancellationToken);
            if (message.MessageType == WebSocketMessageType.Close) break;
            Assert.Equal(WebSocketMessageType.Text, message.MessageType);
            content.Write(buffer, 0, message.Count);
            Assert.True(content.Length < 4096);
        }
        return Encoding.UTF8.GetString(content.ToArray()).Split('\u001e', StringSplitOptions.RemoveEmptyEntries);
    }

    private static void AssertSignalRCloseMessage(string message)
    {
        using var json = JsonDocument.Parse(message);
        Assert.Equal(7, json.RootElement.GetProperty("type").GetInt32());
    }

    private static WebApplicationFactoryClientOptions ClientOptions() => new()
    {
        BaseAddress = new Uri("https://localhost"),
        AllowAutoRedirect = false,
        HandleCookies = true
    };

    private static async Task<string> SignIn(HttpClient client, string slot)
    {
        await BeginDevelopmentSignIn(client, slot);
        var state = await SessionState(client);
        var endpoint = state == "age-required" ? "/api/auth/confirm-age" : "/api/auth/finish";
        var response = await SendAsync(client, HttpMethod.Post, endpoint, new { confirmed = true });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return Assert.Single(response.Headers.GetValues("Set-Cookie"),
            value => value.StartsWith("__Host-afk-session=", StringComparison.Ordinal)).Split(';')[0];
    }

    private static async Task BeginDevelopmentSignIn(HttpClient client, string slot)
    {
        var response = await SendAsync(client, HttpMethod.Post, "/api/auth/development", new { slot });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    private static async Task<string?> SessionState(HttpClient client) =>
        (await GetJson(client, "/api/auth/session")).GetProperty("state").GetString();

    private static async Task<string?> PlayerId(HttpClient client) =>
        (await GetJson(client, "/api/dev/handler")).GetProperty("playerId").GetString();

    private static async Task<JsonElement> GetJson(HttpClient client, string path)
    {
        using var response = await client.GetAsync(path);
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<JsonElement>();
    }

    private static async Task<HttpResponseMessage> SendAsync(HttpClient client, HttpMethod method, string path, object? body)
    {
        var csrf = (await GetJson(client, "/api/auth/csrf")).GetProperty("token").GetString();
        using var request = new HttpRequestMessage(method, path);
        request.Headers.Add("X-CSRF-TOKEN", csrf);
        if (body is not null) request.Content = JsonContent.Create(body);
        return await client.SendAsync(request);
    }

    private sealed class ManualTime : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = DateTimeOffset.UtcNow;
        public override DateTimeOffset GetUtcNow() => Now;
    }

    private sealed class IdentityFactory(
        string environment = "Development", string? remoteAddress = null, string? trustedProxy = null)
        : WebApplicationFactory<Program>
    {
        public ManualTime Clock { get; } = new();

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment(environment);
            builder.UseSetting("Identity:DevelopmentSignInEnabled", "true");
            if (trustedProxy is not null) builder.UseSetting("Identity:TrustedProxies:0", trustedProxy);
            builder.ConfigureServices(services =>
            {
                if (remoteAddress is not null)
                    services.AddSingleton<IStartupFilter>(new RemoteAddressFilter(IPAddress.Parse(remoteAddress)));
                var raidClock = services.SingleOrDefault(descriptor =>
                    descriptor.ServiceType == typeof(IHostedService)
                    && descriptor.ImplementationType == typeof(RaidClock));
                if (raidClock is not null) services.Remove(raidClock);
                services.RemoveAll<TimeProvider>();
                services.AddSingleton<TimeProvider>(Clock);
            });
        }
    }

    private sealed class RemoteAddressFilter(IPAddress address) : IStartupFilter
    {
        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
        {
            app.Use((context, following) =>
            {
                context.Connection.RemoteIpAddress = address;
                return following();
            });
            next(app);
        };
    }
}
