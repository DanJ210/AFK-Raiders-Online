using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Threading.RateLimiting;
using AFKRaiders.Server.Domain;
using AFKRaiders.Server.Hosting;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OpenIdConnect;
using Microsoft.AspNetCore.Authorization;
using Microsoft.IdentityModel.Protocols.OpenIdConnect;
using Microsoft.IdentityModel.Validators;

namespace AFKRaiders.Server.Identity;

internal sealed class IdentityConfiguration
{
    internal static readonly string[] DevelopmentObservationSlots =
        ["raider-003", "raider-004", "raider-005", "raider-006", "raider-007"];
    public const string AccountPolicy = "ActiveAccount";
    public const string CookieScheme = CookieAuthenticationDefaults.AuthenticationScheme;
    public const string PendingScheme = "PendingIdentity";
    public const string SignInRateLimit = "IdentitySignIn";
    private readonly IConfiguration configuration;
    private readonly List<string> incompleteProviders = [];

    public IdentityConfiguration(WebApplicationBuilder builder)
    {
        configuration = builder.Configuration;
        DevelopmentEnabled = builder.Environment.IsDevelopment()
            && configuration.GetValue("Identity:DevelopmentSignInEnabled", false);
        MicrosoftEnabled = Configured("Microsoft");
        GoogleEnabled = Configured("Google");

        builder.Services.AddAntiforgery(options =>
        {
            options.HeaderName = "X-CSRF-TOKEN";
            options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
            options.Cookie.HttpOnly = true;
            options.Cookie.SameSite = SameSiteMode.Lax;
        });
        builder.Services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.AddPolicy(SignInRateLimit, context =>
                RateLimitPartition.GetFixedWindowLimiter(
                    context.Connection.RemoteIpAddress?.ToString() ?? "unknown",
                    _ => new FixedWindowRateLimiterOptions
                    {
                        PermitLimit = 20,
                        Window = TimeSpan.FromMinutes(1),
                        QueueLimit = 0,
                        AutoReplenishment = true
                    }));
        });
        builder.Services.AddSingleton<IdentityConnections>();
        builder.Services.AddHostedService<DeletedAccountCleanup>();
        builder.Services.AddAuthorization(options =>
            options.AddPolicy(AccountPolicy, policy => policy.RequireAuthenticatedUser()
                .RequireClaim(IdentityClaims.AccountId).RequireClaim(IdentityClaims.SessionId)));
        var authentication = builder.Services.AddAuthentication(CookieScheme)
            .AddCookie(CookieScheme, options =>
            {
                options.Cookie.Name = "__Host-afk-session";
                options.Cookie.Path = "/";
                options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
                options.Cookie.HttpOnly = true;
                options.Cookie.SameSite = SameSiteMode.Lax;
                options.ExpireTimeSpan = TimeSpan.FromDays(14);
                options.SlidingExpiration = true;
                options.Events.OnRedirectToLogin = context =>
                {
                    context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                    return Task.CompletedTask;
                };
                options.Events.OnRedirectToAccessDenied = context =>
                {
                    context.Response.StatusCode = StatusCodes.Status403Forbidden;
                    return Task.CompletedTask;
                };
                options.Events.OnValidatePrincipal = context =>
                {
                    var accountId = context.Principal?.FindFirstValue(IdentityClaims.AccountId);
                    var generation = IdentityClaims.Generation(context.Principal);
                    if (accountId is not null && generation is not null)
                    {
                        try
                        {
                            context.HttpContext.RequestServices.GetRequiredService<RaidCoordinator>()
                                .GetIdentityAccessToken(accountId, generation.Value);
                        }
                        catch (RaidAccessException)
                        {
                            context.RejectPrincipal();
                        }
                    }
                    else context.RejectPrincipal();
                    return Task.CompletedTask;
                };
            })
            .AddCookie(PendingScheme, options =>
            {
                options.Cookie.Name = "__Host-afk-pending";
                options.Cookie.Path = "/";
                options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
                options.Cookie.HttpOnly = true;
                options.Cookie.SameSite = SameSiteMode.Lax;
                options.ExpireTimeSpan = TimeSpan.FromMinutes(10);
                options.SlidingExpiration = false;
            });
        builder.Services.AddOptions<CookieAuthenticationOptions>(CookieScheme)
            .Configure<IRevocableTicketStore, TimeProvider>((options, store, clock) =>
            {
                options.SessionStore = store;
                options.TimeProvider = clock;
            });
        builder.Services.AddOptions<CookieAuthenticationOptions>(PendingScheme)
            .Configure<IRevocableTicketStore, TimeProvider>((options, store, clock) =>
            {
                options.SessionStore = store;
                options.TimeProvider = clock;
            });
        if (MicrosoftEnabled) AddProvider(authentication, "Microsoft", "https://login.microsoftonline.com/common/v2.0");
        if (GoogleEnabled) AddProvider(authentication, "Google", "https://accounts.google.com");
    }

    public bool DevelopmentEnabled { get; }
    public bool MicrosoftEnabled { get; }
    public bool GoogleEnabled { get; }
    public IReadOnlyList<string> IncompleteProviders => incompleteProviders;

    public bool IsDisabledProviderPath(PathString path) =>
        (!MicrosoftEnabled && (path.Equals("/api/auth/signin/microsoft") || path.Equals("/signin-microsoft")))
        || (!GoogleEnabled && (path.Equals("/api/auth/signin/google") || path.Equals("/signin-google")));

    public static bool IsAllowedOrigin(HttpRequest request, IConfiguration configuration)
    {
        var header = request.Headers.Origin.ToString();
        if (string.IsNullOrEmpty(header)) return true;
        if (!Uri.TryCreate(header, UriKind.Absolute, out var origin)
            || origin.AbsolutePath != "/" || !string.IsNullOrEmpty(origin.UserInfo)
            || !string.IsNullOrEmpty(origin.Query) || !string.IsNullOrEmpty(origin.Fragment))
            return false;
        var configured = configuration["Identity:PublicOrigin"];
        var expected = string.IsNullOrWhiteSpace(configured)
            ? $"{request.Scheme}://{request.Host}"
            : configured.TrimEnd('/');
        return string.Equals(origin.GetLeftPart(UriPartial.Authority), expected, StringComparison.OrdinalIgnoreCase);
    }

    private bool Configured(string provider)
    {
        var id = configuration[$"Identity:{provider}:ClientId"];
        var secret = configuration[$"Identity:{provider}:ClientSecret"];
        if (string.IsNullOrWhiteSpace(id) != string.IsNullOrWhiteSpace(secret))
        {
            incompleteProviders.Add(provider);
            return false;
        }
        return !string.IsNullOrWhiteSpace(id);
    }

    private void AddProvider(AuthenticationBuilder authentication, string provider, string authority)
    {
        authentication.AddOpenIdConnect(provider, options =>
        {
            options.Authority = authority;
            options.ClientId = configuration[$"Identity:{provider}:ClientId"]!;
            options.ClientSecret = configuration[$"Identity:{provider}:ClientSecret"]!;
            options.CallbackPath = $"/signin-{provider.ToLowerInvariant()}";
            options.SignInScheme = PendingScheme;
            options.ResponseType = OpenIdConnectResponseType.Code;
            options.UsePkce = true;
            options.SaveTokens = false;
            options.GetClaimsFromUserInfoEndpoint = false;
            options.MapInboundClaims = false;
            options.Scope.Clear();
            options.Scope.Add("openid");
            options.CorrelationCookie.SecurePolicy = CookieSecurePolicy.Always;
            options.NonceCookie.SecurePolicy = CookieSecurePolicy.Always;
            if (provider == "Microsoft")
                options.TokenValidationParameters.IssuerValidator = AadIssuerValidator.GetAadIssuerValidator(authority).Validate;
            options.Events.OnRedirectToIdentityProvider = context =>
            {
                var publicOrigin = configuration["Identity:PublicOrigin"];
                if (!string.IsNullOrWhiteSpace(publicOrigin))
                {
                    if (!Uri.TryCreate(publicOrigin, UriKind.Absolute, out var origin)
                        || origin.Scheme != Uri.UriSchemeHttps || origin.AbsolutePath != "/"
                        || !string.IsNullOrEmpty(origin.Query) || !string.IsNullOrEmpty(origin.Fragment))
                        throw new InvalidOperationException("Identity:PublicOrigin must be an HTTPS origin.");
                    context.ProtocolMessage.RedirectUri = origin.GetLeftPart(UriPartial.Authority) + options.CallbackPath;
                }
                return Task.CompletedTask;
            };
            options.Events.OnTokenValidated = context =>
            {
                var subject = context.Principal?.FindFirstValue("sub");
                var issuer = context.SecurityToken.Issuer;
                if (string.IsNullOrWhiteSpace(subject) || string.IsNullOrWhiteSpace(issuer))
                {
                    context.Fail("The provider identity is incomplete.");
                    return Task.CompletedTask;
                }
                var hash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(subject)));
                context.Principal = ProviderPrincipal(issuer, hash, null);
                context.Properties ??= new AuthenticationProperties();
                context.Properties.IsPersistent = true;
                context.Properties.AllowRefresh = true;
                return Task.CompletedTask;
            };
            options.Events.OnRemoteFailure = async context =>
            {
                context.HttpContext.RequestServices.GetRequiredService<ILogger<IdentityConfiguration>>()
                    .LogWarning("Sign-in failed for identity provider {Provider}.", provider);
                context.HandleResponse();
                context.Response.StatusCode = StatusCodes.Status400BadRequest;
                await context.Response.WriteAsJsonAsync(new { error = "IdentityProviderSignInFailed" });
            };
        });
    }

    private static ClaimsPrincipal ProviderPrincipal(string issuer, string subjectHash, string? developmentSlot)
    {
        var claims = new List<Claim>
        {
            new(IdentityClaims.Issuer, issuer),
            new(IdentityClaims.SubjectHash, subjectHash),
            new(IdentityClaims.SessionId, IdentityClaims.NewSessionId())
        };
        if (developmentSlot is not null) claims.Add(new(IdentityClaims.DevelopmentSlot, developmentSlot));
        return IdentityClaims.Principal(claims.ToArray());
    }

    private static ClaimsPrincipal AccountPrincipal(AccountRecord account) => IdentityClaims.Principal(
        new Claim(IdentityClaims.AccountId, account.AccountId),
        new Claim(IdentityClaims.SessionId, IdentityClaims.NewSessionId()),
        new Claim(IdentityClaims.SessionGeneration, account.SessionGeneration.ToString(System.Globalization.CultureInfo.InvariantCulture)));

    private static string DevelopmentSubjectHash(string slot) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(slot)));

    private static bool IsAllowedDevelopmentSlot(string? slot) =>
        slot is "raider-one" or "raider-two"
        || slot is not null && DevelopmentObservationSlots.Contains(slot, StringComparer.Ordinal);

    public void Map(WebApplication app)
    {
        app.MapGet("/api/auth/providers", () => Results.Ok(new
        {
            microsoft = MicrosoftEnabled,
            google = GoogleEnabled,
            development = DevelopmentEnabled
        }));
        app.MapGet("/api/auth/csrf", (HttpContext context, IAntiforgery antiforgery) =>
            Results.Ok(new { token = antiforgery.GetAndStoreTokens(context).RequestToken }));
        app.MapGet("/api/auth/session", async (
            HttpContext context,
            RaidCoordinator coordinator,
            InMemoryGameplayRuntimePolicy gameplayRuntime) =>
        {
            var accountId = context.User.FindFirstValue(IdentityClaims.AccountId);
            var generation = IdentityClaims.Generation(context.User);
            if (accountId is not null && generation is not null)
            {
                try
                {
                    var gameplayAccessEnabled = gameplayRuntime.CanAccess(accountId);
                    return Results.Ok(new
                    {
                        state = "authenticated",
                        accountId,
                        gameplayMode = gameplayRuntime.Mode.ToString(),
                        gameplayAccessEnabled,
                        projection = coordinator.ExecuteForIdentity<System.Text.Json.JsonElement?>(
                            accountId, generation.Value,
                            token => gameplayAccessEnabled
                                ? RaidCoordinator.ProjectHandlerForJsonTransport(
                                    coordinator.GetHandlerProjection(token),
                                    gameplayRuntime.IncludeTechnicalDiagnostics)
                                : null)
                    });
                }
                catch (RaidAccessException)
                {
                    return Results.Unauthorized();
                }
            }
            var pending = await context.AuthenticateAsync(PendingScheme);
            var issuer = pending.Principal?.FindFirstValue(IdentityClaims.Issuer);
            var subject = pending.Principal?.FindFirstValue(IdentityClaims.SubjectHash);
            if (issuer is null || subject is null) return Results.Ok(new { state = "anonymous" });
            var account = coordinator.FindIdentityAccount(issuer, subject);
            return Results.Ok(new
            {
                state = account is null
                    ? coordinator.IdentityCapacityFull() ? "capacity-full" : "age-required"
                    : account.DeletedAt is not null ? "recovery-required" : "complete-signin"
            });
        });
        app.MapPost("/api/auth/signin/{provider}", async (string provider, HttpContext context,
            IdentityConnections connections) =>
        {
            var scheme = provider.ToLowerInvariant() switch
            {
                "microsoft" when MicrosoftEnabled => "Microsoft",
                "google" when GoogleEnabled => "Google",
                _ => null
            };
            if (scheme is null) return Results.NotFound();
            var oldSession = context.User.FindFirstValue(IdentityClaims.SessionId);
            await context.SignOutAsync(CookieScheme);
            await context.SignOutAsync(PendingScheme);
            if (oldSession is not null) connections.AbortSession(oldSession);
            return Results.Challenge(new AuthenticationProperties { RedirectUri = "/" }, [scheme]);
        }).RequireRateLimiting(SignInRateLimit);
        app.MapPost("/api/auth/development", async (DevelopmentSignInRequest request,
            HttpContext context, RaidCoordinator coordinator) =>
        {
            if (!DevelopmentEnabled) return Results.NotFound();
            if (!IsAllowedDevelopmentSlot(request.Slot))
                return Results.BadRequest(new { error = "InvalidDevelopmentIdentity" });
            if ((await context.AuthenticateAsync(PendingScheme)).Succeeded)
                return Results.Conflict(new { error = "PendingSignInExists" });
            var hash = DevelopmentSubjectHash(request.Slot);
            var principal = ProviderPrincipal("development", hash, request.Slot);
            var oldSession = context.User.FindFirstValue(IdentityClaims.SessionId);
            await context.SignOutAsync(CookieScheme);
            if (oldSession is not null)
                context.RequestServices.GetRequiredService<IdentityConnections>().AbortSession(oldSession);
            await context.SignInAsync(PendingScheme, principal);
            return Results.Ok(new { success = true });
        }).RequireRateLimiting(SignInRateLimit);
        app.MapPost("/api/auth/development/observation-cohort", (RaidCoordinator coordinator) =>
        {
            if (!DevelopmentEnabled) return Results.NotFound();
            try
            {
                var slots = DevelopmentObservationSlots
                    .Select(slot => coordinator.CreateIdentityAccount(
                        "development", DevelopmentSubjectHash(slot), slot).Slot)
                    .ToArray();
                return Results.Ok(new { slots });
            }
            catch (RaidCommandException exception)
            {
                return Results.Conflict(new { error = exception.Reason });
            }
        }).RequireRateLimiting(SignInRateLimit);
        app.MapPost("/api/auth/finish", async (HttpContext context, RaidCoordinator coordinator) =>
        {
            if (context.User.HasClaim(claim => claim.Type == IdentityClaims.AccountId))
                return Results.Conflict(new { error = "AlreadySignedIn" });
            var pending = await context.AuthenticateAsync(PendingScheme);
            var issuer = pending.Principal?.FindFirstValue(IdentityClaims.Issuer);
            var subject = pending.Principal?.FindFirstValue(IdentityClaims.SubjectHash);
            if (issuer is null || subject is null) return Results.Unauthorized();
            var account = coordinator.FindIdentityAccount(issuer, subject);
            if (account is null || account.DeletedAt is not null || account.AgeConfirmedAt is null)
                return Results.Conflict(new { error = "SignInNotReady" });
            account = coordinator.CreateIdentityAccount(issuer, subject);
            await RotateAsync(context, AccountPrincipal(account));
            return Results.Ok(new { success = true });
        }).RequireRateLimiting(SignInRateLimit);
        app.MapPost("/api/auth/confirm-age", async (AgeConfirmationRequest request,
            HttpContext context, RaidCoordinator coordinator) =>
        {
            if (!request.Confirmed) return Results.BadRequest(new { error = "AgeConfirmationRequired" });
            if (context.User.HasClaim(claim => claim.Type == IdentityClaims.AccountId))
                return Results.Conflict(new { error = "AlreadySignedIn" });
            var pending = await context.AuthenticateAsync(PendingScheme);
            var issuer = pending.Principal?.FindFirstValue(IdentityClaims.Issuer);
            var subject = pending.Principal?.FindFirstValue(IdentityClaims.SubjectHash);
            if (issuer is null || subject is null) return Results.Unauthorized();
            var existing = coordinator.FindIdentityAccount(issuer, subject);
            if (existing?.DeletedAt is not null) return Results.Conflict(new { error = "RecoveryRequired" });
            try
            {
                var account = coordinator.CreateIdentityAccount(issuer, subject,
                    pending.Principal?.FindFirstValue(IdentityClaims.DevelopmentSlot));
                await RotateAsync(context, AccountPrincipal(account));
                return Results.Ok(new { success = true });
            }
            catch (RaidCommandException exception)
            {
                return Results.Conflict(new { error = exception.Reason });
            }
        }).RequireRateLimiting(SignInRateLimit);
        app.MapPost("/api/auth/recover", async (HttpContext context, RaidCoordinator coordinator) =>
        {
            if (context.User.HasClaim(claim => claim.Type == IdentityClaims.AccountId))
                return Results.Conflict(new { error = "AlreadySignedIn" });
            var pending = await context.AuthenticateAsync(PendingScheme);
            var issuer = pending.Principal?.FindFirstValue(IdentityClaims.Issuer);
            var subject = pending.Principal?.FindFirstValue(IdentityClaims.SubjectHash);
            if (issuer is null || subject is null) return Results.Unauthorized();
            try
            {
                var account = coordinator.RecoverIdentityAccount(issuer, subject);
                await RotateAsync(context, AccountPrincipal(account));
                return Results.Ok(new { success = true });
            }
            catch (RaidCommandException exception)
            {
                return Results.Conflict(new { error = exception.Reason });
            }
        }).RequireRateLimiting(SignInRateLimit);
        app.MapPost("/api/auth/signout", async (HttpContext context, IdentityConnections connections) =>
        {
            var session = context.User.FindFirstValue(IdentityClaims.SessionId);
            await context.SignOutAsync(CookieScheme);
            await context.SignOutAsync(PendingScheme);
            if (session is not null) connections.AbortSession(session);
            return Results.Ok(new { success = true });
        });
        app.MapPost("/api/auth/sessions/revoke-all", async (HttpContext context, IRevocableTicketStore tickets,
            IdentityConnections connections, RaidCoordinator coordinator) =>
        {
            var accountId = context.User.FindFirstValue(IdentityClaims.AccountId)!;
            var generation = IdentityClaims.Generation(context.User);
            if (generation is null) return Results.Unauthorized();
            try
            {
                coordinator.RevokeIdentitySessions(accountId, generation.Value);
            }
            catch (RaidAccessException)
            {
                return Results.Unauthorized();
            }
            tickets.RevokeAccount(accountId);
            connections.AbortAccount(accountId);
            await context.SignOutAsync(CookieScheme);
            await context.SignOutAsync(PendingScheme);
            return Results.Ok(new { success = true });
        }).RequireAuthorization(AccountPolicy);
        app.MapDelete("/api/auth/account", async (HttpContext context, RaidCoordinator coordinator,
            IRevocableTicketStore tickets, IdentityConnections connections) =>
        {
            var accountId = context.User.FindFirstValue(IdentityClaims.AccountId)!;
            var generation = IdentityClaims.Generation(context.User);
            if (generation is null) return Results.Unauthorized();
            try
            {
                coordinator.DeleteIdentityAccount(accountId, generation.Value);
            }
            catch (RaidAccessException)
            {
                return Results.Unauthorized();
            }
            tickets.RevokeAccount(accountId);
            connections.AbortAccount(accountId);
            await context.SignOutAsync(CookieScheme);
            await context.SignOutAsync(PendingScheme);
            return Results.Ok(new { success = true });
        }).RequireAuthorization(AccountPolicy);
    }

    private static async Task RotateAsync(HttpContext context, ClaimsPrincipal principal)
    {
        await context.SignOutAsync(PendingScheme);
        await context.SignInAsync(CookieScheme, principal,
            new AuthenticationProperties { IsPersistent = true, AllowRefresh = true });
    }
}

internal sealed record DevelopmentSignInRequest(string Slot);
internal sealed record AgeConfirmationRequest(bool Confirmed);
