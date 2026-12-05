using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using AFKRaiders.Server.Domain;
using AFKRaiders.Server.Identity;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Protocols;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Tokens;

namespace AFKRaiders.Server.Tests;

public sealed class OidcIdentityTests
{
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
        using var response = await client.GetAsync("/api/dev/handler");
        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadAsStringAsync();
        Assert.DoesNotContain(FakeProvider.Email, body);
        Assert.DoesNotContain(FakeProvider.RealName, body);
        using var document = JsonDocument.Parse(body);
        return document.RootElement.GetProperty("playerId").GetString();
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
        Assert.Equal($"https://localhost/signin-{provider.ToLowerInvariant()}", query["redirect_uri"].ToString());
        return (query["state"].ToString(), query["nonce"].ToString(), query["code_challenge"].ToString());
    }

    private static async Task<string?> SessionState(HttpClient client)
    {
        using var response = await client.GetAsync("/api/auth/session");
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("state").GetString();
    }

    private static async Task<HttpResponseMessage> SendAsync(HttpClient client, string path, object? body)
    {
        using var csrfResponse = await client.GetAsync("/api/auth/csrf");
        csrfResponse.EnsureSuccessStatusCode();
        var token = (await csrfResponse.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("token").GetString();
        using var request = new HttpRequestMessage(HttpMethod.Post, path);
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

    private sealed class OidcFactory : WebApplicationFactory<Program>
    {
        public FakeProvider Microsoft { get; } = new("Microsoft");
        public FakeProvider Google { get; } = new("Google");
        public FakeProvider Provider(string name) => name == "Microsoft" ? Microsoft : Google;

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Development");
            foreach (var name in new[] { "Microsoft", "Google" })
            {
                builder.UseSetting($"Identity:{name}:ClientId", FakeProvider.ClientId);
                builder.UseSetting($"Identity:{name}:ClientSecret", "test-only-secret");
            }
            builder.ConfigureServices(services =>
            {
                foreach (var fake in new[] { Microsoft, Google })
                {
                    services.PostConfigure<OpenIdConnectOptions>(fake.ProviderName, options =>
                    {
                        options.Configuration = new OpenIdConnectConfiguration
                        {
                            Issuer = fake.Issuer,
                            AuthorizationEndpoint = $"{fake.Issuer}/authorize",
                            TokenEndpoint = $"{fake.Issuer}/token",
                            SigningKeys = { fake.Key }
                        };
                        options.ConfigurationManager = new StaticConfigurationManager<OpenIdConnectConfiguration>(options.Configuration);
                        options.Backchannel = new HttpClient(fake);
                        options.TokenValidationParameters.IssuerValidator = null;
                        options.TokenValidationParameters.ValidIssuer = fake.Issuer;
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

    private sealed class FakeProvider(string name) : HttpMessageHandler
    {
        public const string ClientId = "test-client";
        public const string Subject = "same-test-subject";
        public const string Email = "private@example.test";
        public const string RealName = "Private Provider Name";
        private readonly RSA rsa = RSA.Create(2048);
        public string ProviderName { get; } = name;
        public string Issuer => $"https://{ProviderName.ToLowerInvariant()}.example.test";
        public RsaSecurityKey Key => new(rsa) { KeyId = "test-key" };
        public string? Nonce { get; set; }
        public string? ExpectedChallenge { get; set; }
        public bool InvalidIssuer { get; set; }
        public bool VerifiedPkce { get; private set; }
        public Claim[] PendingClaims { get; set; } = [];
        public AuthenticationToken[] SavedTokens { get; set; } = [];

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
