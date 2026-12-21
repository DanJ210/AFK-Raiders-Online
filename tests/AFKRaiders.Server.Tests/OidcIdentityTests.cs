using System.Collections.Concurrent;
using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using AFKRaiders.Server.Domain;
using AFKRaiders.Server.Identity;
using AFKRaiders.Server.Persistence;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Logging;
using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;

namespace AFKRaiders.Server.Tests;

public sealed class OidcIdentityTests
{
    [Theory]
    [InlineData("Microsoft", true)]
    [InlineData("Microsoft", false)]
    [InlineData("Google", true)]
    [InlineData("Google", false)]
    public async Task PartialProviderConfigurationDisablesProviderWarnsOnceAndStarts(
        string provider, bool clientIdPresent)
    {
        await using var factory = new PartialProviderFactory(provider, clientIdPresent);
        using var client = factory.CreateClient(ClientOptions());

        var providers = await client.GetFromJsonAsync<JsonElement>("/api/auth/providers");

        Assert.False(providers.GetProperty(provider.ToLowerInvariant()).GetBoolean());
        var warning = Assert.Single(factory.Warnings.Entries);
        Assert.Equal("Identity providers disabled because required settings are incomplete: {Providers}.", warning);
        Assert.DoesNotContain("test-only-client-id", warning, StringComparison.Ordinal);
        Assert.DoesNotContain("test-only-client-secret", warning, StringComparison.Ordinal);
        Assert.Equal(provider, Assert.Single(factory.Warnings.Providers));
    }

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    [InlineData(false, false)]
    public async Task AbsentProvidersAreUnavailableWithoutPreventingStartup(bool microsoftEnabled, bool googleEnabled)
    {
        await using var factory = new OidcFactory(microsoftEnabled, googleEnabled);
        using var client = factory.CreateClient(ClientOptions());
        var providers = await client.GetFromJsonAsync<JsonElement>("/api/auth/providers");
        Assert.Equal(microsoftEnabled, providers.GetProperty("microsoft").GetBoolean());
        Assert.Equal(googleEnabled, providers.GetProperty("google").GetBoolean());
        Assert.False(providers.GetProperty("development").GetBoolean());
        foreach (var provider in new[] { "Microsoft", "Google" })
        {
            if (provider == "Microsoft" ? microsoftEnabled : googleEnabled)
            {
                await CompleteSignIn(factory, client, provider);
                continue;
            }
            using var challenge = await client.PostAsync($"/api/auth/signin/{provider}", null);
            Assert.Equal(HttpStatusCode.NotFound, challenge.StatusCode);
            using var callback = await client.GetAsync($"/signin-{provider.ToLowerInvariant()}?code=unused");
            Assert.Equal(HttpStatusCode.NotFound, callback.StatusCode);
        }
    }

    [Fact]
    public async Task DisabledCallbacksReturn404InsteadOfThePublishedSpa()
    {
        var webRoot = Directory.CreateTempSubdirectory("afk-identity-spa-");
        try
        {
            await File.WriteAllTextAsync(Path.Combine(webRoot.FullName, "index.html"), "<html>SPA fixture</html>");
            await using var factory = new OidcFactory(microsoftEnabled: false, googleEnabled: false, webRoot: webRoot.FullName);
            using var client = factory.CreateClient(ClientOptions());
            Assert.Contains("SPA fixture", await client.GetStringAsync("/client-route"));
            foreach (var path in new[] { "/signin-microsoft", "/signin-google", "/SIGNIN-GOOGLE" })
            {
                using var get = await client.GetAsync(path);
                using var post = await client.PostAsync(path, null);
                Assert.Equal(HttpStatusCode.NotFound, get.StatusCode);
                Assert.Equal(HttpStatusCode.NotFound, post.StatusCode);
            }
        }
        finally
        {
            webRoot.Delete(recursive: true);
        }
    }

    [Theory]
    [InlineData("9188040d-6c67-4c5b-b112-36a304b66dad")]
    [InlineData("11111111-2222-3333-4444-555555555555")]
    public async Task MicrosoftOnlyCommonAuthorityAcceptsConsumerAndOrganizationIssuers(string tenantId)
    {
        await using var factory = new OidcFactory(googleEnabled: false, microsoftTenant: tenantId);
        using var client = factory.CreateClient(ClientOptions());
        var options = factory.Services.GetRequiredService<IOptionsMonitor<OpenIdConnectOptions>>().Get("Microsoft");
        Assert.Equal("https://login.microsoftonline.com/common/v2.0", options.Authority);
        Assert.IsType<Microsoft.IdentityModel.Validators.AadIssuerValidator>(
            options.TokenValidationParameters.IssuerValidator!.Target);
        var accountId = await CompleteSignIn(factory, client, "Microsoft");
        Assert.Equal(HttpStatusCode.OK, (await SendAsync(client, "/api/auth/signout", null)).StatusCode);
        Assert.Equal("anonymous", await SessionState(client));
        Assert.Equal(accountId, await CompleteSignIn(factory, client, "Microsoft"));
        Assert.Equal(HttpStatusCode.OK, (await SendAsync(client, "/api/auth/sessions/revoke-all", null)).StatusCode);
        Assert.Equal("anonymous", await SessionState(client));
        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/dev/handler")).StatusCode);
    }

    [Theory]
    [InlineData("https://invalid.example.test/9188040d-6c67-4c5b-b112-36a304b66dad/v2.0", "9188040d-6c67-4c5b-b112-36a304b66dad")]
    [InlineData("https://login.microsoftonline.com/11111111-2222-3333-4444-555555555555/v2.0", "9188040d-6c67-4c5b-b112-36a304b66dad")]
    [InlineData("https://login.microsoftonline.com/common/v2.0", "")]
    public void ProductionMicrosoftIssuerValidatorRejectsWrongHostTenantOrMissingTenant(string issuer, string tenantId)
    {
        using var factory = new OidcFactory(googleEnabled: false, microsoftTenant: "9188040d-6c67-4c5b-b112-36a304b66dad");
        var options = factory.Services.GetRequiredService<IOptionsMonitor<OpenIdConnectOptions>>().Get("Microsoft");
        var token = new JwtSecurityToken(issuer: issuer, claims: [new Claim("tid", tenantId)]);
        var parameters = options.TokenValidationParameters.Clone();
        parameters.ValidIssuer = "https://login.microsoftonline.com/{tenantid}/v2.0";
        parameters.ValidateWithLKG = true;
        Assert.Throws<SecurityTokenInvalidIssuerException>(() => parameters.IssuerValidator!(issuer, token, parameters));
    }

    [Theory]
    [InlineData("100.100.1.33", true, "LiveTesting")]
    [InlineData("::ffff:100.100.1.33", true, "LiveTesting")]
    [InlineData("100.100.1.34", true, "LiveTesting")]
    [InlineData("::ffff:100.100.1.23", true, "LiveTesting")]
    [InlineData("::ffff:127.0.0.1", true, "LiveTesting")]
    [InlineData("::1", true, "LiveTesting")]
    [InlineData("100.100.128.1", false, "LiveTesting")]
    [InlineData("192.0.2.11", false, "LiveTesting")]
    [InlineData("100.100.1.34", true, "Production")]
    [InlineData("::ffff:127.0.0.1", true, "Production")]
    [InlineData("192.0.2.11", false, "Production")]
    public async Task AzureIngressTrustsBoundedPlatformAndLocalProxyPeersAndKeepsHttpsCallback(
        string peer, bool trusted, string environment)
    {
        await using var factory = new OidcFactory(googleEnabled: false, azureIngressPeer: peer, environment: environment);
        using var client = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://afk-raiders-live-test.graysky-c3b9c7e8.eastus2.azurecontainerapps.io"),
            AllowAutoRedirect = false
        });
        client.DefaultRequestHeaders.Add("X-Forwarded-Proto", "https");
        client.DefaultRequestHeaders.Add("X-Forwarded-Host", "attacker.example.test");
        client.DefaultRequestHeaders.Add("User-Agent", "do-not-log-this-header");
        using var discovery = await client.GetAsync("/api/auth/providers");
        Assert.Equal(trusted ? HttpStatusCode.OK : HttpStatusCode.BadRequest, discovery.StatusCode);
        var log = Assert.Single(factory.IngressLogs.Entries);
        Assert.Equal(new[] { "RemoteIpAddress", "XForwardedProtoPresent", "{OriginalFormat}" }, log.Select(field => field.Key));
        Assert.Equal(IPAddress.Parse(peer), log[0].Value);
        Assert.Equal(true, log[1].Value);
        if (trusted)
            Assert.NotNull(await CompleteSignIn(factory, client, "Microsoft"));
    }

    [Fact]
    public async Task TrustedIngressWithoutProtocolHeaderStillRequiresHttpsAndLogsOnlyPresence()
    {
        await using var factory = new OidcFactory(googleEnabled: false,
            azureIngressPeer: "127.0.0.1", environment: "Production");
        using var client = factory.CreateClient(ClientOptions());
        using var response = await client.GetAsync("/api/auth/providers");
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("HttpsRequired", await response.Content.ReadAsStringAsync());
        Assert.Equal(false, Assert.Single(factory.IngressLogs.Entries)[1].Value);
    }

    [Fact]
    public async Task ProductionSupportsMicrosoftIdentityButNeverFakeSignInOrVolatileGameplay()
    {
        await using var factory = new OidcFactory(googleEnabled: false,
            microsoftTenant: "9188040d-6c67-4c5b-b112-36a304b66dad", environment: "Production");
        using var client = factory.CreateClient(ClientOptions());
        var providers = await client.GetFromJsonAsync<JsonElement>("/api/auth/providers");
        Assert.True(providers.GetProperty("microsoft").GetBoolean());
        Assert.False(providers.GetProperty("development").GetBoolean());
        Assert.NotNull(await CompleteSignIn(factory, client, "Microsoft"));
        using var fake = await SendAsync(client, "/api/auth/development", new { slot = "raider-one" });
        Assert.Equal(HttpStatusCode.NotFound, fake.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("/api/dev/handler")).StatusCode);
        var health = await client.GetFromJsonAsync<JsonElement>("/health");
        Assert.Equal("Production", health.GetProperty("environment").GetString());
        Assert.False(health.GetProperty("gameplayEndpointsEnabled").GetBoolean());
        Assert.Equal("Off", health.GetProperty("gameplayMode").GetString());
    }

    [Fact]
    public async Task ProductionEveryoneAllowsEveryAuthenticatedAccount()
    {
        await using var factory = new OidcFactory(
            googleEnabled: false,
            environment: "Production",
            gameplayMode: "Everyone");
        using var client = factory.CreateClient(ClientOptions());
        await CompleteSignIn(factory, client, "Microsoft");

        var gameplayStatus = await client.GetFromJsonAsync<JsonElement>("/api/gameplay/status");
        Assert.Equal("desperanza-bal-4-arm3-econ3b-ko1-v1",
            gameplayStatus.GetProperty("rulesVersion").GetString());
        Assert.Equal(JsonValueKind.Null, gameplayStatus.GetProperty("ai").ValueKind);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("/api/dev/status")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await client.GetAsync("/api/dev/catalog")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/dev/handler")).StatusCode);
        var session = await client.GetFromJsonAsync<JsonElement>("/api/auth/session");
        Assert.True(session.GetProperty("gameplayAccessEnabled").GetBoolean());
        Assert.Equal(JsonValueKind.Object, session.GetProperty("projection").ValueKind);
        Assert.False(session.GetProperty("projection")
            .TryGetProperty("technicalJournal", out _));
    }

    [Fact]
    public async Task ProductionOffReturnsIdentityOnlySession()
    {
        await using var factory = new OidcFactory(environment: "Production", gameplayMode: "Off");
        using var client = factory.CreateClient(ClientOptions());
        var accountId = await CompleteSignIn(factory, client, "Microsoft");

        var session = await client.GetFromJsonAsync<JsonElement>("/api/auth/session");
        AssertIdentityOnlySession(session, accountId, "Off");
    }

    [Fact]
    public async Task ProductionAllowListExposesOwnAccountIdAndDeniesEveryGameplaySurfaceElsewhere()
    {
        await using var factory = new OidcFactory(
            environment: "Production",
            gameplayMode: "AllowList");
        using var allowed = factory.CreateClient(ClientOptions());
        await CompleteSignIn(factory, allowed, "Microsoft");
        var allowedSession = await (await allowed.GetAsync("/api/auth/session"))
            .Content.ReadFromJsonAsync<JsonElement>();
        var accountId = allowedSession.GetProperty("accountId").GetString()
            ?? throw new InvalidOperationException("Authenticated session is missing accountId.");
        Assert.StartsWith("account:", accountId);
        Assert.False(allowedSession.GetProperty("gameplayAccessEnabled").GetBoolean());
        var coordinator = factory.Services.GetRequiredService<RaidCoordinator>();
        var accountToken = coordinator.GetIdentityAccessToken(accountId, 0);
        Assert.Empty(coordinator.GetHandlerProjection(accountToken).LatestPreparationDecisions!);
        factory.Services.GetRequiredService<IConfiguration>()["Gameplay:AllowedAccountIds"] =
            accountId;
        coordinator.AdvanceRaids();
        Assert.NotEmpty(coordinator.GetHandlerProjection(accountToken).LatestPreparationDecisions!);
        var healthBody = await (await allowed.GetAsync("/health")).Content.ReadAsStringAsync();
        Assert.DoesNotContain(accountId, healthBody);
        Assert.Contains("\"gameplayMode\":\"AllowList\"", healthBody);

        Assert.Equal(HttpStatusCode.OK, (await allowed.GetAsync("/api/gameplay/status")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await allowed.GetAsync("/api/dev/status")).StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await allowed.GetAsync("/api/dev/catalog")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await allowed.GetAsync("/api/dev/handler")).StatusCode);
        var enabledSession = await allowed.GetFromJsonAsync<JsonElement>("/api/auth/session");
        Assert.True(enabledSession.GetProperty("gameplayAccessEnabled").GetBoolean());
        Assert.Equal(JsonValueKind.Object, enabledSession.GetProperty("projection").ValueKind);
        Assert.False(enabledSession.GetProperty("projection")
            .TryGetProperty("technicalJournal", out _));
        Assert.Equal(HttpStatusCode.OK, (await SendAsync(
            allowed, "/api/dev/handler/ready-up", new { commandId = "allowlist-ready" })).StatusCode);

        using var denied = factory.CreateClient(ClientOptions());
        await CompleteSignIn(factory, denied, "Google");
        var deniedSession = await (await denied.GetAsync("/api/auth/session"))
            .Content.ReadFromJsonAsync<JsonElement>();
        Assert.StartsWith("account:", deniedSession.GetProperty("accountId").GetString());
        Assert.NotEqual(accountId, deniedSession.GetProperty("accountId").GetString());
        AssertIdentityOnlySession(deniedSession, deniedSession.GetProperty("accountId").GetString(), "AllowList");
        Assert.Equal(
            HttpStatusCode.NotFound,
            (await denied.GetAsync("/api/dev/status")).StatusCode);
        Assert.Equal(
            HttpStatusCode.NotFound,
            (await denied.GetAsync("/api/dev/catalog")).StatusCode);

        var deniedRequests = new (HttpMethod Method, string Path, object? Body)[]
        {
            (HttpMethod.Get, "/api/gameplay/status", null),
            (HttpMethod.Get, "/api/dev/handler", null),
            (HttpMethod.Get, "/api/dev/handler/comms", null),
            (HttpMethod.Put, "/api/dev/handler/duty", new { enabled = false }),
            (HttpMethod.Post, "/api/dev/handler/ready-up", new { commandId = "denied-ready" }),
            (HttpMethod.Post, "/api/dev/handler/item/appraise", new { catalogId = "bandage_white" }),
            (HttpMethod.Post, "/api/dev/handler/support/action", new { commandId = "denied", actionType = "Calm" }),
            (HttpMethod.Post, "/api/dev/handler/pocket/designate", new { commandId = "denied-pocket", itemInstanceId = (string?)null }),
            (HttpMethod.Get, "/api/raids/not-the-account-raid", null),
            (HttpMethod.Post, "/hubs/raid/negotiate?negotiateVersion=1", null)
        };
        foreach (var (method, path, body) in deniedRequests)
        {
            using var response = await SendAsync(denied, method, path, body);
            Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        }

        var deniedSocketClient = factory.Server.CreateWebSocketClient();
        deniedSocketClient.ConfigureRequest = request =>
            request.Headers["Cookie"] = factory.Google.SessionCookie;
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        var websocket = await Assert.ThrowsAsync<InvalidOperationException>(async () =>
            await deniedSocketClient.ConnectAsync(
                new Uri("wss://localhost/hubs/raid?raidId=not-allowed"),
                timeout.Token));
        Assert.Contains("403", websocket.Message);

        factory.Services.GetRequiredService<IConfiguration>()["Gameplay:AllowedAccountIds"] = "";
        var revokedSession = await allowed.GetFromJsonAsync<JsonElement>("/api/auth/session");
        AssertIdentityOnlySession(revokedSession, accountId, "AllowList");
    }

    [Fact]
    public async Task PrivateJournalReadIsStrictlyBoundToTheAuthenticatedAccount()
    {
        await using var factory = new OidcFactory(
            environment: "Production",
            gameplayMode: "AllowList");
        using var firstClient = factory.CreateClient(ClientOptions());
        using var secondClient = factory.CreateClient(ClientOptions());
        var firstAccountId = await CompleteSignIn(factory, firstClient, "Microsoft");
        var secondAccountId = await CompleteSignIn(factory, secondClient, "Google");
        factory.Services.GetRequiredService<IConfiguration>()["Gameplay:AllowedAccountIds"] =
            $"{firstAccountId},{secondAccountId}";
        var coordinator = factory.Services.GetRequiredService<RaidCoordinator>();
        var firstToken = coordinator.GetIdentityAccessToken(firstAccountId!, 0);
        var privateText = "FIRST_ACCOUNT_PRIVATE_ONLY";
        coordinator.ExecuteSupportAction(firstToken, new(privateText, "Spend"));

        var first = await firstClient.GetFromJsonAsync<JsonElement>(
            "/api/dev/handler/comms?sinceSequence=0&limit=200");
        var second = await secondClient.GetFromJsonAsync<JsonElement>(
            "/api/dev/handler/comms?sinceSequence=0&limit=200");

        Assert.Contains(
            first.GetProperty("entries").EnumerateArray(),
            entry => entry.GetProperty("kind").GetString() == "HandlerSupportAction");
        Assert.DoesNotContain(
            second.GetProperty("entries").EnumerateArray(),
            entry => entry.GetProperty("kind").GetString() == "HandlerSupportAction");
        Assert.DoesNotContain(
            first.GetProperty("entries").EnumerateArray()
                .Concat(second.GetProperty("entries").EnumerateArray())
                .Select(entry => entry.GetProperty("sourceEventId").GetString() ?? string.Empty),
            source => source.Contains(privateText, StringComparison.Ordinal));
        Assert.DoesNotContain(
            second.GetProperty("entries").EnumerateArray(),
            entry => entry.GetProperty("text").GetString()?
                .Contains(firstAccountId!, StringComparison.Ordinal) == true);
    }

    private static void AssertIdentityOnlySession(JsonElement session, string? accountId, string mode)
    {
        Assert.Equal("authenticated", session.GetProperty("state").GetString());
        Assert.StartsWith("account:", accountId);
        Assert.Equal(accountId, session.GetProperty("accountId").GetString());
        Assert.Equal(mode, session.GetProperty("gameplayMode").GetString());
        Assert.False(session.GetProperty("gameplayAccessEnabled").GetBoolean());
        Assert.Equal(JsonValueKind.Null, session.GetProperty("projection").ValueKind);
        Assert.Equal(
            new[] { "accountId", "gameplayAccessEnabled", "gameplayMode", "projection", "state" },
            session.EnumerateObject().Select(property => property.Name).Order(StringComparer.Ordinal));
    }

    [Fact]
    public async Task BothProvidersCompleteCodeFlowAndSameSubjectDoesNotLinkAccounts()
    {
        await using var factory = new OidcFactory();
        using var microsoft = factory.CreateClient(ClientOptions());
        using var google = factory.CreateClient(ClientOptions());
        var first = await CompleteSignIn(factory, microsoft, "Microsoft");
        var second = await CompleteSignIn(factory, google, "Google");
        Assert.NotEqual(first, second);

        using var microsoftAgain = factory.CreateClient(ClientOptions());
        Assert.Equal(first, await CompleteSignIn(factory, microsoftAgain, "Microsoft"));
        var coordinator = factory.Services.GetRequiredService<RaidCoordinator>();
        var subjectHash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(FakeProvider.Subject)));
        Assert.NotNull(coordinator.FindIdentityAccount(factory.Microsoft.Issuer, subjectHash));
        Assert.NotNull(coordinator.FindIdentityAccount(factory.Google.Issuer, subjectHash));
    }

    [Fact]
    public async Task FullAlphaStillCompletesProviderSignInButShowsCapacityState()
    {
        await using var factory = new OidcFactory(environment: "Development", liveRaiderCap: 2);
        var coordinator = factory.Services.GetRequiredService<RaidCoordinator>();
        coordinator.CreateIdentityAccount("provider-one", "subject-one");
        coordinator.CreateIdentityAccount("provider-two", "subject-two");
        using var overflow = factory.CreateClient(ClientOptions());

        using var pending = await SendAsync(
            overflow, "/api/auth/development", new { slot = "raider-one" });

        Assert.Equal(HttpStatusCode.OK, pending.StatusCode);
        Assert.Equal("capacity-full", await SessionState(overflow));
        Assert.Equal(HttpStatusCode.OK,
            (await SendAsync(overflow, "/api/auth/signout", null)).StatusCode);
        Assert.Equal("anonymous", await SessionState(overflow));
    }

    [Fact]
    public void SoftDeletedAccountKeepsItsCapacityReservationDuringRecoveryWindow()
    {
        var clock = new CapacityClock(DateTimeOffset.Parse("2026-12-05T12:00:00Z"));
        var coordinator = new RaidCoordinator(
            clock, null, null, null, false, null, null, null,
            BalanceExperimentArm.Arm3Baseline,
            liveRaiderCapacity: 1);
        var account = coordinator.CreateIdentityAccount("issuer", "subject");

        coordinator.DeleteIdentityAccount(account.AccountId, account.SessionGeneration);
        Assert.True(coordinator.IdentityCapacityFull());
        Assert.Throws<RaidCommandException>(() =>
            coordinator.CreateIdentityAccount("other-issuer", "other-subject"));
        var recovered = coordinator.RecoverIdentityAccount("issuer", "subject");

        Assert.Equal(account.AccountId, recovered.AccountId);
    }

    private sealed class CapacityClock(DateTimeOffset now) : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = now;
        public override DateTimeOffset GetUtcNow() => Now;
    }

    [Theory]
    [InlineData("Microsoft")]
    [InlineData("Google")]
    public async Task CallbackRejectsInvalidNonceAndMissingCorrelation(string provider)
    {
        await using var factory = new OidcFactory();
        using var client = factory.CreateClient(ClientOptions());
        var fake = factory.Provider(provider);
        var (state, _, challenge) = await StartSignIn(client, provider);
        fake.ExpectedChallenge = challenge;
        fake.Nonce = "wrong-nonce";
        using var invalid = await client.GetAsync($"/signin-{provider.ToLowerInvariant()}?code=valid&state={Uri.EscapeDataString(state)}");
        Assert.NotEqual(HttpStatusCode.Redirect, invalid.StatusCode);
        Assert.Equal("anonymous", await SessionState(client));

        using var noCookies = factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
            AllowAutoRedirect = false,
            HandleCookies = false
        });
        using var missing = await noCookies.GetAsync($"/signin-{provider.ToLowerInvariant()}?code=valid&state={Uri.EscapeDataString(state)}");
        Assert.NotEqual(HttpStatusCode.Redirect, missing.StatusCode);
    }

    [Theory]
    [InlineData("Microsoft")]
    [InlineData("Google")]
    public async Task CallbackRejectsAnInvalidIssuer(string provider)
    {
        await using var factory = new OidcFactory();
        using var client = factory.CreateClient(ClientOptions());
        var fake = factory.Provider(provider);
        var (state, nonce, challenge) = await StartSignIn(client, provider);
        fake.Nonce = nonce;
        fake.ExpectedChallenge = challenge;
        fake.InvalidIssuer = true;
        using var response = await client.GetAsync($"/signin-{provider.ToLowerInvariant()}?code=valid&state={Uri.EscapeDataString(state)}");
        Assert.NotEqual(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("anonymous", await SessionState(client));
    }

    private static async Task<string?> CompleteSignIn(OidcFactory factory, HttpClient client, string provider)
    {
        var fake = factory.Provider(provider);
        var (state, nonce, challenge) = await StartSignIn(client, provider);
        fake.Nonce = nonce;
        fake.ExpectedChallenge = challenge;
        using var callback = await client.GetAsync($"/signin-{provider.ToLowerInvariant()}?code=valid&state={Uri.EscapeDataString(state)}");
        Assert.Equal(HttpStatusCode.Redirect, callback.StatusCode);
        Assert.True(fake.VerifiedPkce);
        Assert.Equal(
            new[] { IdentityClaims.Issuer, IdentityClaims.SessionId, IdentityClaims.SubjectHash }.Order(),
            fake.PendingClaims.Select(claim => claim.Type).Order());
        Assert.DoesNotContain(fake.PendingClaims, claim => claim.Value is FakeProvider.Subject or FakeProvider.Email or FakeProvider.RealName);
        Assert.Empty(fake.SavedTokens);
        var stateName = await SessionState(client);
        var endpoint = stateName == "age-required" ? "/api/auth/confirm-age" : "/api/auth/finish";
        Assert.Contains(stateName, new[] { "age-required", "complete-signin" });
        using var complete = await SendAsync(client, endpoint, new { confirmed = true });
        Assert.Equal(HttpStatusCode.OK, complete.StatusCode);
        fake.SessionCookie = Assert.Single(
            complete.Headers.GetValues("Set-Cookie"),
            value => value.StartsWith("__Host-afk-session=", StringComparison.Ordinal))
            .Split(';')[0];
        using var response = await client.GetAsync("/api/auth/session");
        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadAsStringAsync();
        Assert.DoesNotContain(FakeProvider.Email, body);
        Assert.DoesNotContain(FakeProvider.RealName, body);
        using var document = JsonDocument.Parse(body);
        Assert.Equal("authenticated", document.RootElement.GetProperty("state").GetString());
        return document.RootElement.GetProperty("accountId").GetString();
    }

    private static async Task<(string State, string Nonce, string Challenge)> StartSignIn(HttpClient client, string provider)
    {
        using var challenge = await SendAsync(client, $"/api/auth/signin/{provider}", null);
        Assert.Equal(HttpStatusCode.Redirect, challenge.StatusCode);
        var location = Assert.IsType<Uri>(challenge.Headers.Location);
        var query = QueryHelpers.ParseQuery(location.Query);
        Assert.Equal("code", query["response_type"].ToString());
        Assert.Equal("S256", query["code_challenge_method"].ToString());
        Assert.Equal("openid", query["scope"].ToString());
        Assert.Equal(new Uri(client.BaseAddress!, $"/signin-{provider.ToLowerInvariant()}").ToString(), query["redirect_uri"].ToString());
        return (query["state"].ToString(), query["nonce"].ToString(), query["code_challenge"].ToString());
    }

    private static async Task<string?> SessionState(HttpClient client)
    {
        using var response = await client.GetAsync("/api/auth/session");
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("state").GetString();
    }

    private static async Task<HttpResponseMessage> SendAsync(HttpClient client, string path, object? body)
        => await SendAsync(client, HttpMethod.Post, path, body);

    private static async Task<HttpResponseMessage> SendAsync(
        HttpClient client,
        HttpMethod method,
        string path,
        object? body)
    {
        using var csrfResponse = await client.GetAsync("/api/auth/csrf");
        csrfResponse.EnsureSuccessStatusCode();
        var token = (await csrfResponse.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("token").GetString();
        using var request = new HttpRequestMessage(method, path);
        request.Headers.Add("X-CSRF-TOKEN", token);
        if (body is not null) request.Content = JsonContent.Create(body);
        return await client.SendAsync(request);
    }

    private static WebApplicationFactoryClientOptions ClientOptions() => new()
    {
        BaseAddress = new Uri("https://localhost"),
        AllowAutoRedirect = false,
        HandleCookies = true
    };

    private sealed class OidcFactory(
        bool microsoftEnabled = true, bool googleEnabled = true, string? microsoftTenant = null,
        string? azureIngressPeer = null, string? webRoot = null, string environment = "LiveTesting",
        int liveRaiderCap = 200, string gameplayMode = "Off")
        : WebApplicationFactory<Program>
    {
        public FakeProvider Microsoft { get; } = new("Microsoft", microsoftTenant);
        public FakeProvider Google { get; } = new("Google");
        public IngressLogProvider IngressLogs { get; } = new();
        public FakeProvider Provider(string name) => name == "Microsoft" ? Microsoft : Google;

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment(environment);
            builder.UseSetting("LiveTesting:Enabled", "true");
            builder.UseSetting("Alpha:LiveRaiderCap", liveRaiderCap.ToString());
            builder.UseSetting("Gameplay:Mode", gameplayMode);
            builder.UseSetting("Identity:DevelopmentSignInEnabled", "true");
            var productionGameplayEnabled =
                environment == "Production" && gameplayMode != "Off";
            if (productionGameplayEnabled)
                builder.UseSetting(
                    "ConnectionStrings:AfkRaidersSql",
                    "Server=(localdb)\\MSSQLLocalDB;Database=AfkRaidersOidcTests;Trusted_Connection=True;TrustServerCertificate=True");
            if (azureIngressPeer is null) builder.UseSetting("Identity:PublicOrigin", "https://localhost");
            if (webRoot is not null) builder.UseWebRoot(webRoot);
            foreach (var name in new[] { "Microsoft", "Google" })
            {
                var enabled = name == "Microsoft" ? microsoftEnabled : googleEnabled;
                builder.UseSetting($"Identity:{name}:ClientId", enabled ? FakeProvider.ClientId : "");
                builder.UseSetting($"Identity:{name}:ClientSecret", enabled ? "test-only-secret" : "");
            }

            builder.ConfigureServices(services =>
            {
                if (productionGameplayEnabled)
                {
                    services.RemoveAll<IGameStateStore>();
                    services.AddSingleton<IGameStateStore, InMemoryGameStateStore>();
                    services.RemoveAll<IRevocableTicketStore>();
                    services.AddSingleton<IRevocableTicketStore, InMemoryTicketStore>();
                    services.AddDataProtection().UseEphemeralDataProtectionProvider();
                }
                services.AddSingleton<ILoggerProvider>(IngressLogs);
                if (azureIngressPeer is not null)
                    services.AddSingleton<IStartupFilter>(new IngressFilter(IPAddress.Parse(azureIngressPeer)));
                foreach (var fake in new[] { Microsoft, Google })
                {
                    if (fake.ProviderName == "Microsoft" ? !microsoftEnabled : !googleEnabled) continue;
                    services.PostConfigure<OpenIdConnectOptions>(fake.ProviderName, options =>
                    {
                        options.Configuration = new OpenIdConnectConfiguration
                        {
                            Issuer = fake.MetadataIssuer,
                            AuthorizationEndpoint = $"{fake.Issuer}/authorize",
                            TokenEndpoint = $"{fake.Issuer}/token",
                            SigningKeys = { fake.Key }
                        };
                        options.ConfigurationManager = new StaticConfigurationManager<OpenIdConnectConfiguration>(options.Configuration);
                        options.Backchannel = new HttpClient(fake);
                        if (fake.ProviderName != "Microsoft" || microsoftTenant is null)
                        {
                            options.TokenValidationParameters.IssuerValidator = null;
                            options.TokenValidationParameters.ValidIssuer = fake.Issuer;
                        }
                        else
                        {
                            var validatorConfiguration =
                                new StaticBaseConfigurationManager(options.Configuration);
                            options.TokenValidationParameters.IssuerValidator =
                                global::Microsoft.IdentityModel.Validators.AadIssuerValidator
                                    .GetAadIssuerValidator(
                                        options.Authority!,
                                        options.Backchannel,
                                        _ => validatorConfiguration)
                                    .Validate;
                        }
                        options.Events.OnTicketReceived = context =>
                        {
                            fake.PendingClaims = context.Principal!.Claims.ToArray();
                            fake.SavedTokens = context.Properties!.GetTokens().ToArray();
                            return Task.CompletedTask;
                        };
                    });
                }
            });
        }
    }

    private sealed class PartialProviderFactory(string provider, bool clientIdPresent)
        : WebApplicationFactory<Program>
    {
        public ProviderWarningLogProvider Warnings { get; } = new();

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Production");
            builder.UseSetting($"Identity:{provider}:ClientId",
                clientIdPresent ? "test-only-client-id" : "");
            builder.UseSetting($"Identity:{provider}:ClientSecret",
                clientIdPresent ? "" : "test-only-client-secret");
            builder.ConfigureServices(services =>
                services.AddSingleton<ILoggerProvider>(Warnings));
        }
    }

    private sealed class StaticBaseConfigurationManager(
        OpenIdConnectConfiguration configuration) : BaseConfigurationManager
    {
        public override Task<BaseConfiguration> GetBaseConfigurationAsync(
            CancellationToken cancel) =>
            Task.FromResult<BaseConfiguration>(configuration);

        public override void RequestRefresh() { }
    }

    private sealed class ProviderWarningLogProvider : ILoggerProvider
    {
        public ConcurrentQueue<string> Entries { get; } = new();
        public ConcurrentQueue<string> Providers { get; } = new();
        public ILogger CreateLogger(string categoryName) => new WarningLogger(this);
        public void Dispose() { }

        private sealed class WarningLogger(ProviderWarningLogProvider owner) : ILogger
        {
            public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
            public bool IsEnabled(LogLevel logLevel) => true;
            public void Log<TState>(LogLevel logLevel, EventId eventId, TState state,
                Exception? exception, Func<TState, Exception?, string> formatter)
            {
                if (state is not IEnumerable<KeyValuePair<string, object?>> fields)
                    return;
                var values = fields.ToArray();
                var format = values.FirstOrDefault(field => field.Key == "{OriginalFormat}").Value as string;
                if (format is null
                    || !format.StartsWith("Identity providers disabled", StringComparison.Ordinal))
                    return;
                owner.Entries.Enqueue(format);
                if (values.FirstOrDefault(field => field.Key == "Providers").Value is string providers)
                    foreach (var name in providers.Split(',', StringSplitOptions.TrimEntries))
                        owner.Providers.Enqueue(name);
            }
        }
    }

    private sealed class IngressLogProvider : ILoggerProvider
    {
        public System.Collections.Concurrent.ConcurrentQueue<KeyValuePair<string, object?>[]> Entries { get; } = new();
        public ILogger CreateLogger(string categoryName) => new IngressLogger(Entries);
        public void Dispose() { }

        private sealed class IngressLogger(System.Collections.Concurrent.ConcurrentQueue<KeyValuePair<string, object?>[]> entries) : ILogger
        {
            public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;
            public bool IsEnabled(LogLevel logLevel) => true;
            public void Log<TState>(LogLevel logLevel, EventId eventId, TState state,
                Exception? exception, Func<TState, Exception?, string> formatter)
            {
                if (state is IEnumerable<KeyValuePair<string, object?>> fields)
                {
                    var values = fields.ToArray();
                    if (values.Any(field => field.Key == "{OriginalFormat}"
                        && field.Value is string format && format.StartsWith("Identity ingress:", StringComparison.Ordinal)))
                        entries.Enqueue(values);
                }
            }
        }
    }

    private sealed class IngressFilter(IPAddress peer) : IStartupFilter
    {
        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next) => app =>
        {
            app.Use((context, following) =>
            {
                context.Connection.RemoteIpAddress = peer;
                context.Request.Scheme = "http";
                return following();
            });
            next(app);
        };
    }

    private sealed class FakeProvider(string name, string? tenantId = null) : HttpMessageHandler
    {
        public const string ClientId = "test-client";
        public const string Subject = "same-test-subject";
        public const string Email = "private@example.test";
        public const string RealName = "Private Provider Name";
        private readonly RSA rsa = RSA.Create(2048);
        public string ProviderName { get; } = name;
        public string Issuer => tenantId is null ? $"https://{ProviderName.ToLowerInvariant()}.example.test"
            : $"https://login.microsoftonline.com/{tenantId}/v2.0";
        public string MetadataIssuer => tenantId is null ? Issuer : "https://login.microsoftonline.com/{tenantid}/v2.0";
        public RsaSecurityKey Key => new(rsa) { KeyId = "test-key" };
        public string? Nonce { get; set; }
        public string? ExpectedChallenge { get; set; }
        public bool InvalidIssuer { get; set; }
        public bool VerifiedPkce { get; private set; }
        public Claim[] PendingClaims { get; set; } = [];
        public AuthenticationToken[] SavedTokens { get; set; } = [];
        public string? SessionCookie { get; set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Assert.Equal(HttpMethod.Post, request.Method);
            Assert.Equal($"{Issuer}/token", request.RequestUri?.ToString());
            var form = QueryHelpers.ParseQuery(await request.Content!.ReadAsStringAsync(cancellationToken));
            Assert.Equal("valid", form["code"].ToString());
            var verifier = form["code_verifier"].ToString();
            VerifiedPkce = WebEncoders.Base64UrlEncode(SHA256.HashData(Encoding.ASCII.GetBytes(verifier))) == ExpectedChallenge;
            Assert.True(VerifiedPkce);
            var now = DateTime.UtcNow;
            var token = new JwtSecurityToken(InvalidIssuer ? "https://invalid.example.test" : Issuer, ClientId,
                [
                    new Claim("sub", Subject), new Claim("nonce", Nonce!),
                    new Claim("tid", tenantId ?? "test-tenant"),
                    new Claim("iat", DateTimeOffset.UtcNow.ToUnixTimeSeconds().ToString(), ClaimValueTypes.Integer64),
                    new Claim("email", Email), new Claim("name", RealName)
                ],
                now.AddMinutes(-1), now.AddMinutes(5),
                new SigningCredentials(Key, SecurityAlgorithms.RsaSha256));
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = JsonContent.Create(new
                {
                    access_token = "test-token",
                    id_token = new JwtSecurityTokenHandler().WriteToken(token),
                    token_type = "Bearer",
                    expires_in = 300
                })
            };
        }
    }
}
