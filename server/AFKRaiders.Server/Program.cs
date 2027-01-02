using AFKRaiders.Server.AI;
using AFKRaiders.Server.Domain;
using AFKRaiders.Server.Hosting;
using AFKRaiders.Server.Identity;
using AFKRaiders.Server.Persistence;
using AFKRaiders.Server.Realtime;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.FileProviders;
using System.Net;
using System.Threading.Channels;

var builder = WebApplication.CreateBuilder(args);
var publishedWebRoot = Path.Combine(AppContext.BaseDirectory, "wwwroot");
if (Directory.Exists(publishedWebRoot))
{
    builder.Environment.WebRootPath = publishedWebRoot;
    builder.Environment.WebRootFileProvider = new PhysicalFileProvider(publishedWebRoot);
}
var gameplayRuntime = new InMemoryGameplayRuntimePolicy(builder.Environment, builder.Configuration);
builder.Services.AddSingleton(gameplayRuntime);
var trustedProxies = builder.Configuration.GetSection("Identity:TrustedProxies").GetChildren().ToArray();
var trustedProxyNetworks = builder.Configuration.GetSection("Identity:TrustedProxyNetworks").GetChildren().ToArray();
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedProto;
    options.ForwardLimit = 1;
    options.KnownProxies.Clear();
    options.KnownIPNetworks.Clear();
    foreach (var value in trustedProxies)
    {
        if (!IPAddress.TryParse(value.Value, out var address))
            throw new InvalidOperationException("Identity:TrustedProxies contains an invalid IP address.");
        options.KnownProxies.Add(address);
    }
    foreach (var value in trustedProxyNetworks)
    {
        if (!System.Net.IPNetwork.TryParse(value.Value, out var network) || network.PrefixLength == 0)
            throw new InvalidOperationException("Identity:TrustedProxyNetworks contains an invalid or unrestricted network.");
        options.KnownIPNetworks.Add(network);
    }
});

var narrativeChannel = Channel.CreateBounded<NarrativeEnrichmentRequest>(new BoundedChannelOptions(8)
{
    FullMode = BoundedChannelFullMode.Wait
});
builder.Services.AddSingleton(narrativeChannel);
builder.Services.AddSingleton(narrativeChannel.Reader);
builder.Services.AddSingleton(narrativeChannel.Writer);

builder.Services.AddSingleton(TimeProvider.System);
var connectionStringName = builder.Configuration["Persistence:ConnectionStringName"] ?? "AfkRaidersSql";
var persistenceConnectionString = builder.Configuration.GetConnectionString(connectionStringName);
var sqlPersistenceEnabled = !string.IsNullOrWhiteSpace(persistenceConnectionString);
if (gameplayRuntime.RequiresDurablePersistence && !sqlPersistenceEnabled)
{
    throw new InvalidOperationException(
        $"Gameplay mode {gameplayRuntime.Mode} requires a durable ConnectionStrings:{connectionStringName} configuration outside Development and LiveTesting.");
}
if (sqlPersistenceEnabled)
{
    builder.Services.AddDbContextFactory<AfkDbContext>(options =>
    {
        options.UseSqlServer(
            persistenceConnectionString!,
            sql => sql.UseCompatibilityLevel(160));
    });
    builder.Services.AddScoped(sp =>
        sp.GetRequiredService<IDbContextFactory<AfkDbContext>>().CreateDbContext());
    builder.Services.AddSingleton<IGameStateStore, SqlGameStateStore>();
    builder.Services.AddSingleton<IRevocableTicketStore, SqlTicketStore>();
    builder.Services.AddDataProtection()
        .SetApplicationName("AFK-Raiders-Online")
        .PersistKeysToDbContext<AfkDbContext>();
}
else
{
    builder.Services.AddSingleton<IGameStateStore, InMemoryGameStateStore>();
    builder.Services.AddSingleton<IRevocableTicketStore, InMemoryTicketStore>();
    builder.Services.AddDataProtection()
        .SetApplicationName("AFK-Raiders-Online");
}
var identity = new IdentityConfiguration(builder);
builder.Services.AddSingleton<IAuthorizationHandler, GameplayAccessAuthorizationHandler>();
builder.Services.AddAuthorization(options =>
    options.AddPolicy(InMemoryGameplayRuntimePolicy.GameplayPolicy, policy =>
        policy.AddRequirements(new GameplayAccessRequirement())));

builder.Services.AddSingleton<INarrativeGenerator>(sp =>
{
    var configuredPath = builder.Configuration["AI:ModelPath"];
    var modelPath = string.IsNullOrWhiteSpace(configuredPath)
        ? Environment.GetEnvironmentVariable("AFK_AI_MODEL_PATH")
        : configuredPath;
    var logger = sp.GetRequiredService<ILogger<OnnxGenAiNarrativeGenerator>>();
    return new OnnxGenAiNarrativeGenerator(modelPath, logger);
});

builder.Services.AddSingleton<IRaidNarrator>(sp =>
{
    var writer = sp.GetRequiredService<ChannelWriter<NarrativeEnrichmentRequest>>();
    return new TemplateRaidNarrator(writer);
});
builder.Services.AddSingleton(new AFKRaiders.Server.Content.DiaryAsideSelector(
    builder.Configuration.GetValue("DiaryVariety:NewPoolEnabled", false),
    AFKRaiders.Server.Content.AsidePoolContent.Default,
    builder.Configuration.GetValue("DiaryVariety:NewPoolLegacyWeight", 8)));
var lifeOptions = new LifeDecisionOptions(
    builder.Configuration.GetValue("Life:Enabled", false),
    builder.Configuration.GetValue("Life:Below10Retreat", false));
var runtimeRulesVersion = RaidSimulation.RulesVersionFor(
    BalanceExperimentArm.Arm3Baseline,
    lifeOptions);

// Validate bundled gameplay and narration catalogs before accepting requests.
builder.Services.AddSingleton<ILootCatalog>(LootCatalog.Default);
_ = RobotAttackCatalog.Default;
_ = ShopCatalog.GetStarterWeapon();
_ = AFKRaiders.Server.Content.NarrationContent.Default;
_ = AFKRaiders.Server.Content.AsidePoolContent.Default;
if (lifeOptions.Enabled)
    _ = AFKRaiders.Server.Content.LifeDecisionContent.Default;
var activityContent = AFKRaiders.Server.Content.ActivityContent.LoadBundled(
    builder.Configuration.GetValue("Activities:GameplayEffectsEnabled", false));
builder.Services.AddSingleton(activityContent);
var activitySelector = new AFKRaiders.Server.Content.ActivitySelector(
    activityContent,
    builder.Configuration.GetValue("Activities:Enabled", false));
builder.Services.AddSingleton(activitySelector);
var diaryPacingOptions = new DiaryPacingOptions(
    builder.Configuration.GetValue("DiaryVariety:Pacing:OrdinaryReleaseThreshold", 1.00),
    builder.Configuration.GetValue("DiaryVariety:Pacing:OrdinaryMinimumGapSeconds", 120),
    builder.Configuration.GetValue("DiaryVariety:Pacing:QuietGapMinimumSeconds", 120),
    builder.Configuration.GetValue("DiaryVariety:Pacing:QuietGapMaximumSeconds", 180),
    builder.Configuration.GetValue("DiaryVariety:Pacing:HardSilenceCapSeconds", 240),
    builder.Configuration.GetValue("DiaryVariety:Pacing:BigFollowUpMinimumSeconds", 8),
    builder.Configuration.GetValue("DiaryVariety:Pacing:BigFollowUpMaximumSeconds", 15),
    builder.Configuration.GetValue("DiaryVariety:Pacing:BurstWindowSeconds", 45),
    builder.Configuration.GetValue("DiaryVariety:Pacing:MaximumBurstEntries", 1),
    builder.Configuration.GetValue("DiaryVariety:Pacing:FastMinimumGapSeconds", 30),
    builder.Configuration.GetValue("DiaryVariety:Pacing:HomeSilenceCapSeconds", 180),
    builder.Configuration.GetValue("DiaryVariety:Pacing:MergeWindowSeconds", 45),
    builder.Configuration.GetValue("DiaryVariety:Pacing:FillerMinimumGapSeconds", 360),
    builder.Configuration.GetValue("DiaryVariety:Pacing:FillerMaximumGapSeconds", 600));
builder.Services.AddSingleton<RaidCoordinator>(sp => new RaidCoordinator(
    sp.GetRequiredService<TimeProvider>(),
    sp.GetRequiredService<IRaidNarrator>(),
    sp.GetRequiredService<ILootCatalog>(),
    sp.GetRequiredService<INarrativeGenerator>(),
    fastPacing: false,
    nextSeed: null,
    traderSeed: null,
    nextId: null,
    BalanceExperimentArm.Arm3Baseline,
    sp.GetRequiredService<AFKRaiders.Server.Content.DiaryAsideSelector>(),
    builder.Configuration.GetValue("DiaryVariety:PacingEnabled", true),
    stateStore: sp.GetRequiredService<IGameStateStore>(),
    liveRaiderCapacity: builder.Configuration.GetValue("Alpha:LiveRaiderCap", 200),
    canParticipateAutonomously: gameplayRuntime.CanAccess,
    diaryPacingOptions: diaryPacingOptions,
    logger: sp.GetRequiredService<ILogger<RaidCoordinator>>(),
    worldRaidCapacity: gameplayRuntime.WorldRaidCapacity,
    lastCallCanteenVisitCost:
        builder.Configuration.GetValue("Activities:LastCallCanteenVisitCost", 5),
    activitySelector: activitySelector,
    lifeOptions: lifeOptions));
builder.Services.AddHostedService<NarrativeEnrichmentWorker>();
builder.Services.AddHostedService<PrivateEventRetentionClock>();
builder.Services.AddSignalR();
if (gameplayRuntime.IsGameplayEnabled)
{
    builder.Services.AddHostedService<RaidClock>();
}
builder.Services.AddCors(options =>
    options.AddDefaultPolicy(policy =>
        policy.SetIsOriginAllowed(origin =>
                Uri.TryCreate(origin, UriKind.Absolute, out var uri)
                && uri.IsLoopback
                && uri.Scheme is "http" or "https")
            .AllowAnyHeader()
            .AllowAnyMethod()
            .AllowCredentials()));

var app = builder.Build();
if (identity.IncompleteProviders.Count > 0)
    app.Logger.LogWarning(
        "Identity providers disabled because required settings are incomplete: {Providers}.",
        string.Join(", ", identity.IncompleteProviders));
app.Use(async (context, next) =>
{
    if (context.Request.Method == "GET" && context.Request.Path.Equals("/api/auth/providers"))
        app.Logger.LogInformation(
            "Identity ingress: RemoteIpAddress={RemoteIpAddress}; XForwardedProtoPresent={XForwardedProtoPresent}",
            context.Connection.RemoteIpAddress, context.Request.Headers.ContainsKey("X-Forwarded-Proto"));
    await next();
});
if (trustedProxies.Length > 0 || trustedProxyNetworks.Length > 0)
    app.UseForwardedHeaders();
app.Use(async (context, next) =>
{
    if (identity.IsDisabledProviderPath(context.Request.Path))
    {
        context.Response.StatusCode = StatusCodes.Status404NotFound;
        return;
    }
    await next();
});
app.UseDefaultFiles();
app.UseStaticFiles();
app.Use(async (context, next) =>
{
    await next();

    if (context.Response.HasStarted
        || context.Request.Method is not ("GET" or "HEAD")
        || context.Request.Path.StartsWithSegments("/api")
        || context.Request.Path.StartsWithSegments("/hubs")
        || context.Request.Path.Equals("/signin-microsoft")
        || context.Request.Path.Equals("/signin-google"))
    {
        return;
    }

    var webRoot = app.Environment.WebRootPath
        ?? Path.Combine(app.Environment.ContentRootPath, "wwwroot");
    var indexPath = Path.Combine(webRoot, "index.html");
    if (context.Response.StatusCode == StatusCodes.Status404NotFound && File.Exists(indexPath))
    {
        context.Response.StatusCode = StatusCodes.Status200OK;
        context.Response.ContentType = "text/html; charset=utf-8";
        await context.Response.SendFileAsync(indexPath, context.RequestAborted);
    }
});

app.MapGet("/health", () => Results.Ok(new
{
    service = "AFK Raiders Online",
    environment = app.Environment.EnvironmentName,
    rulesVersion = runtimeRulesVersion,
    privateJournalSchema = "s6-5-v1",
    statePersistence = sqlPersistenceEnabled ? "SqlServer" : "InMemory",
    liveRaiderCap = builder.Configuration.GetValue("Alpha:LiveRaiderCap", 200),
    worldRaidCapacity = gameplayRuntime.WorldRaidCapacity,
    gameplayEndpointsEnabled = gameplayRuntime.IsGameplayEnabled,
    gameplayMode = gameplayRuntime.Mode.ToString()
}));

if (gameplayRuntime.IsDevelopment)
{
    app.UseCors();
}

app.UseAuthentication();
app.UseAuthorization();
app.Use(async (context, next) =>
{
    if ((context.Request.Path.StartsWithSegments("/api") || context.Request.Path.StartsWithSegments("/hubs"))
        && !IdentityConfiguration.IsAllowedOrigin(context.Request, builder.Configuration))
    {
        context.Response.StatusCode = StatusCodes.Status403Forbidden;
        await context.Response.WriteAsJsonAsync(new { error = "CrossOriginRequestDenied" });
        return;
    }
    if (!context.Request.IsHttps
        && (context.Request.Path.StartsWithSegments("/api/auth")
            || (context.Request.Method is not ("GET" or "HEAD" or "OPTIONS")
                && (context.Request.Path.StartsWithSegments("/api") || context.Request.Path.StartsWithSegments("/hubs")))))
    {
        context.Response.StatusCode = StatusCodes.Status400BadRequest;
        await context.Response.WriteAsJsonAsync(new { error = "HttpsRequired" });
        return;
    }
    if (context.Request.Method is not ("GET" or "HEAD" or "OPTIONS")
        && (context.Request.Path.StartsWithSegments("/api") || context.Request.Path.StartsWithSegments("/hubs")))
    {
        try
        {
            await context.RequestServices.GetRequiredService<IAntiforgery>().ValidateRequestAsync(context);
        }
        catch (AntiforgeryValidationException)
        {
            context.Response.StatusCode = StatusCodes.Status400BadRequest;
            await context.Response.WriteAsJsonAsync(new { error = "InvalidAntiforgeryToken" });
            return;
        }
    }
    await next();
});
app.UseRateLimiter();
identity.Map(app);

if (gameplayRuntime.IsGameplayEnabled)
{
    app.MapGet("/api/gameplay/status", (INarrativeGenerator generator) =>
    {
        var ai = gameplayRuntime.IncludeTechnicalDiagnostics
            ? new
            {
                generator = generator.Name,
                available = generator.IsAvailable,
                mode = generator.IsAvailable ? "Live SLM (ONNX GenAI)" : "Offline (Template Fallback)"
            }
            : null;
        return Results.Ok(new
        {
            rulesVersion = runtimeRulesVersion,
            narrationVersion = AFKRaiders.Server.Content.NarrationContent.Default.ContentVersion,
            ai
        });
    }).RequireAuthorization(InMemoryGameplayRuntimePolicy.GameplayPolicy);
    if (gameplayRuntime.IncludeTechnicalDiagnostics)
    {
        app.MapGet("/api/dev/status", (INarrativeGenerator generator) => Results.Ok(new
        {
            rulesVersion = runtimeRulesVersion,
            narrationVersion = AFKRaiders.Server.Content.NarrationContent.Default.ContentVersion,
            ai = new
            {
                generator = generator.Name,
                available = generator.IsAvailable,
                mode = generator.IsAvailable ? "Live SLM (ONNX GenAI)" : "Offline (Template Fallback)"
            }
        })).RequireAuthorization(InMemoryGameplayRuntimePolicy.GameplayPolicy);
        app.MapGet("/api/dev/catalog", (ILootCatalog catalog) => Results.Ok(new
        {
            version = catalog.ContentVersion,
            items = catalog.Items,
            pool = catalog.Pool,
            opportunities = catalog.Opportunities
        })).RequireAuthorization(InMemoryGameplayRuntimePolicy.GameplayPolicy);
    }
    app.MapGet("/api/dev/handler", (HttpRequest request, RaidCoordinator raids) =>
    {
        try
        {
            var projection = ExecuteForIdentity(
                request, raids, raids.GetHandlerProjection);
            return Results.Ok(RaidCoordinator.ProjectHandlerForJsonTransport(
                projection,
                gameplayRuntime.IncludeTechnicalDiagnostics));
        }
        catch (RaidAccessException)
        {
            return Results.Unauthorized();
        }
    }).RequireAuthorization(
        IdentityConfiguration.AccountPolicy,
        InMemoryGameplayRuntimePolicy.GameplayPolicy);
    app.MapPost("/api/dev/handler/discharge", (DischargeRequest request, HttpRequest httpRequest, RaidCoordinator raids) =>
    {
        try
        {
            var response = ExecuteForIdentity(
                httpRequest,
                raids,
                token => raids.Discharge(token, request));
            return Results.Ok(response);
        }
        catch (RaidAccessException)
        {
            return Results.Unauthorized();
        }
        catch (RaidCommandException exception)
        {
            return Results.BadRequest(new { error = exception.Reason });
        }
    }).RequireAuthorization(
        IdentityConfiguration.AccountPolicy,
        InMemoryGameplayRuntimePolicy.GameplayPolicy);
    app.MapGet("/api/dev/handler/comms", (HttpRequest request, RaidCoordinator raids, long? sinceSequence, int? limit) =>
    {
        try
        {
            var response = ExecuteForIdentity(
                request,
                raids,
                token => raids.GetHandlerComms(
                    token, sinceSequence, limit ?? 200));
            return Results.Ok(RaidCoordinator.ProjectCommsForJsonTransport(
                response,
                gameplayRuntime.IncludeTechnicalDiagnostics));
        }
        catch (RaidAccessException)
        {
            return Results.Unauthorized();
        }
    }).RequireAuthorization(
        IdentityConfiguration.AccountPolicy,
        InMemoryGameplayRuntimePolicy.GameplayPolicy);
    app.MapPut("/api/dev/handler/duty", (SetDutyRequest request, HttpRequest httpRequest, RaidCoordinator raids) =>
    {
        try
        {
            var projection = ExecuteForIdentity(
                httpRequest,
                raids,
                token => raids.SetDuty(token, request.Enabled));
            return Results.Ok(
                RaidCoordinator.ProjectHandlerForJsonTransport(
                    projection,
                    gameplayRuntime.IncludeTechnicalDiagnostics));
        }
        catch (RaidAccessException)
        {
            return Results.Unauthorized();
        }
    }).RequireAuthorization(
        IdentityConfiguration.AccountPolicy,
        InMemoryGameplayRuntimePolicy.GameplayPolicy);
    app.MapPost("/api/dev/handler/ready-up", (ReadyUpRequest request, HttpRequest httpRequest, RaidCoordinator raids) =>
    {
        try
        {
            var projection = ExecuteForIdentity(
                httpRequest,
                raids,
                token => raids.ReadyUp(token, request));
            return Results.Ok(
                RaidCoordinator.ProjectHandlerForJsonTransport(
                    projection,
                    gameplayRuntime.IncludeTechnicalDiagnostics));
        }
        catch (RaidAccessException)
        {
            return Results.Unauthorized();
        }
        catch (RaidCommandException exception)
        {
            return Results.BadRequest(new { error = exception.Reason });
        }
    }).RequireAuthorization(
        IdentityConfiguration.AccountPolicy,
        InMemoryGameplayRuntimePolicy.GameplayPolicy);
    app.MapPost("/api/dev/handler/item/appraise", (AppraiseItemRequest request, HttpRequest httpRequest, RaidCoordinator raids) =>
    {
        try
        {
            return Results.Ok(ExecuteForIdentity(httpRequest, raids, token => raids.AppraiseItem(token, request.CatalogId, request.ItemName)));
        }
        catch (RaidAccessException)
        {
            return Results.Unauthorized();
        }
        catch (RaidCommandException exception)
        {
            return Results.BadRequest(new { error = exception.Reason });
        }
    }).RequireAuthorization(
        IdentityConfiguration.AccountPolicy,
        InMemoryGameplayRuntimePolicy.GameplayPolicy);
    app.MapPost("/api/dev/handler/support/action", (HandlerSupportActionRequest request, HttpRequest httpRequest, RaidCoordinator raids) =>
    {
        try
        {
            return Results.Ok(ExecuteForIdentity(httpRequest, raids, token => raids.ExecuteSupportAction(token, request)));
        }
        catch (RaidAccessException)
        {
            return Results.Unauthorized();
        }
        catch (RaidCommandException exception)
        {
            return Results.BadRequest(new { error = exception.Reason });
        }
    }).RequireAuthorization(
        IdentityConfiguration.AccountPolicy,
        InMemoryGameplayRuntimePolicy.GameplayPolicy);
    app.MapPost("/api/dev/handler/pocket/designate", (DesignateHiddenPocketRequest request, HttpRequest httpRequest, RaidCoordinator raids) =>
    {
        try
        {
            return Results.Ok(ExecuteForIdentity(httpRequest, raids, token => raids.DesignateHiddenPocket(token, request)));
        }
        catch (RaidAccessException)
        {
            return Results.Unauthorized();
        }
        catch (RaidCommandException exception)
        {
            return Results.BadRequest(new { error = exception.Reason });
        }
    }).RequireAuthorization(
        IdentityConfiguration.AccountPolicy,
        InMemoryGameplayRuntimePolicy.GameplayPolicy);

    app.MapGet("/api/raids/{raidId}", (string raidId, HttpRequest request, RaidCoordinator raids) =>
    {
        try
        {
            return Results.Ok(ExecuteForIdentity(
                request,
                raids,
                token => raids.GetProjectionForJsonTransport(
                    raidId,
                    token,
                    gameplayRuntime.IncludeTechnicalDiagnostics)));
        }
        catch (RaidAccessException)
        {
            return Results.Unauthorized();
        }
    }).RequireAuthorization(
        IdentityConfiguration.AccountPolicy,
        InMemoryGameplayRuntimePolicy.GameplayPolicy);

    app.MapHub<RaidHub>("/hubs/raid").RequireAuthorization(
        IdentityConfiguration.AccountPolicy,
        InMemoryGameplayRuntimePolicy.GameplayPolicy);
}

app.Run();

static T ExecuteForIdentity<T>(HttpRequest request, RaidCoordinator raids, Func<string, T> action)
{
    var accountId = request.HttpContext.User.FindFirst(IdentityClaims.AccountId)?.Value;
    var generation = IdentityClaims.Generation(request.HttpContext.User);
    return accountId is null || generation is null
        ? throw new RaidAccessException("Unauthorized")
        : raids.ExecuteForIdentity(accountId, generation.Value, action);
}
public sealed record SetDutyRequest(bool Enabled);
public sealed record AppraiseItemRequest(string CatalogId, string? ItemName = null);

public partial class Program;
