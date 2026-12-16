using Microsoft.AspNetCore.Authorization;
using AFKRaiders.Server.Identity;

namespace AFKRaiders.Server.Hosting;

public enum GameplayGateMode
{
    Off,
    AllowList,
    Everyone
}

public sealed class InMemoryGameplayRuntimePolicy
{
    public const string LiveTestingEnvironmentName = "LiveTesting";
    public const string GameplayPolicy = "GameplayAccess";
    private readonly IConfiguration configuration;
    private readonly int worldRaidCapacity;

    public InMemoryGameplayRuntimePolicy(IHostEnvironment environment, IConfiguration configuration)
    {
        this.configuration = configuration;
        EnvironmentName = environment.EnvironmentName;
        IsDevelopment = environment.IsDevelopment();
        IsLiveTesting = environment.IsEnvironment(LiveTestingEnvironmentName)
            && configuration.GetValue("LiveTesting:Enabled", false)
            && !environment.IsProduction();
        ConfiguredMode = ParseMode(configuration["Gameplay:Mode"]);
        Mode = IsDevelopment || IsLiveTesting ? GameplayGateMode.Everyone : ConfiguredMode;
        IsGameplayEnabled = IsDevelopment || IsLiveTesting || Mode != GameplayGateMode.Off;
        worldRaidCapacity = IsLiveTesting
            ? configuration.GetValue("LiveTesting:WorldRaidCapacity", 200)
            : 2;
        if (worldRaidCapacity < 1)
            throw new InvalidOperationException(
                "LiveTesting:WorldRaidCapacity must be at least 1.");
        _ = AllowedAccountIds();
    }

    public string EnvironmentName { get; }
    public bool IsDevelopment { get; }
    public bool IsLiveTesting { get; }
    public bool IsGameplayEnabled { get; }
    public bool RequiresDurablePersistence =>
        IsGameplayEnabled && !IsDevelopment && !IsLiveTesting;
    public bool IncludeTechnicalDiagnostics =>
        IsDevelopment || IsLiveTesting;
    public GameplayGateMode Mode { get; }
    public GameplayGateMode ConfiguredMode { get; }
    public int WorldRaidCapacity => worldRaidCapacity;

    public bool CanAccess(string? accountId) =>
        IsDevelopment || IsLiveTesting || Mode switch
        {
            GameplayGateMode.Off => false,
            GameplayGateMode.Everyone => !string.IsNullOrWhiteSpace(accountId),
            GameplayGateMode.AllowList => !string.IsNullOrWhiteSpace(accountId)
                && AllowedAccountIds().Contains(accountId),
            _ => false
        };

    public IReadOnlySet<string> AllowedAccountIds()
    {
        var values = new HashSet<string>(StringComparer.Ordinal);
        var scalar = configuration["Gameplay:AllowedAccountIds"];
        if (!string.IsNullOrWhiteSpace(scalar))
        {
            foreach (var value in scalar.Split([',', ';'],
                         StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
                values.Add(value);
        }
        foreach (var child in configuration.GetSection("Gameplay:AllowedAccountIds").GetChildren())
        {
            if (!string.IsNullOrWhiteSpace(child.Value))
                values.Add(child.Value.Trim());
        }
        var invalid = values.FirstOrDefault(value =>
            value.Length != 40
            || !value.StartsWith("account:", StringComparison.Ordinal)
            || value[8..].Any(character => !char.IsAsciiHexDigit(character)));
        if (invalid is not null)
            throw new InvalidOperationException(
                "Gameplay:AllowedAccountIds must contain only internal account IDs.");
        return values;
    }

    private static GameplayGateMode ParseMode(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return GameplayGateMode.Off;
        if (Enum.TryParse<GameplayGateMode>(value, ignoreCase: true, out var mode)
            && Enum.IsDefined(mode))
            return mode;
        throw new InvalidOperationException(
            "Gameplay:Mode must be Off, AllowList, or Everyone.");
    }
}

public sealed class GameplayAccessRequirement : IAuthorizationRequirement;

public sealed class GameplayAccessAuthorizationHandler(
    InMemoryGameplayRuntimePolicy gameplayRuntime) : AuthorizationHandler<GameplayAccessRequirement>
{
    protected override Task HandleRequirementAsync(
        AuthorizationHandlerContext context,
        GameplayAccessRequirement requirement)
    {
        var accountId = context.User.FindFirst(IdentityClaims.AccountId)?.Value;
        if (gameplayRuntime.CanAccess(accountId))
            context.Succeed(requirement);
        return Task.CompletedTask;
    }
}
