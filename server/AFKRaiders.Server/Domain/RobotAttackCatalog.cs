namespace AFKRaiders.Server.Domain;

public sealed record RobotAttackDefinition(
    string Id,
    string Name,
    int Weight,
    int RawDamage);

public sealed record RobotAttackProfileDefinition(
    string RobotId,
    IReadOnlyList<RobotAttackDefinition> Attacks);

public sealed record RobotAttackSelection(
    string AttackId,
    string Name,
    int RawDamage);

public sealed class RobotAttackCatalogValidationException(string message)
    : Exception(message);

public sealed class RobotAttackCatalog
{
    public const string DefaultContentVersion = "desperanza-robot-attacks-v1";

    private static readonly IReadOnlyDictionary<string, int> ExpectedRawDamage =
        new Dictionary<string, int>(StringComparer.Ordinal)
        {
            ["anxietick"] = 8,
            ["passive_aggressor"] = 12,
            ["roomba_prime"] = 18
        };

    private readonly IReadOnlyDictionary<
        string,
        RobotAttackProfileDefinition> profilesByRobot;

    public string ContentVersion { get; }
    public IReadOnlyList<RobotAttackProfileDefinition> Profiles { get; }

    public static RobotAttackCatalog Default { get; } =
        Content.CatalogContent.LoadRobotAttacks();

    public RobotAttackCatalog(
        string contentVersion,
        IEnumerable<RobotAttackProfileDefinition> profiles)
    {
        if (string.IsNullOrWhiteSpace(contentVersion))
            throw new RobotAttackCatalogValidationException(
                "ContentVersion cannot be empty.");

        ContentVersion = contentVersion;
        Profiles = profiles?.ToArray()
            ?? throw new RobotAttackCatalogValidationException(
                "Profiles collection cannot be null.");
        Validate();
        profilesByRobot = Profiles.ToDictionary(
            profile => profile.RobotId,
            CloneProfile,
            StringComparer.Ordinal);
    }

    public RobotAttackProfileDefinition GetProfile(string robotId)
    {
        if (!profilesByRobot.TryGetValue(robotId, out var profile))
            throw new RobotAttackCatalogValidationException(
                $"Robot attack profile '{robotId}' is missing.");
        return CloneProfile(profile);
    }

    public bool HasProfile(string robotId) =>
        profilesByRobot.ContainsKey(robotId);

    internal static RobotAttackProfileDefinition ValidatePinnedProfile(
        string robotId,
        IReadOnlyList<RobotAttackDefinition>? attacks)
    {
        if (attacks is null || attacks.Count == 0)
            throw new RobotAttackCatalogValidationException(
                $"Pinned attack profile for robot '{robotId}' is empty.");
        var profile = new RobotAttackProfileDefinition(robotId, attacks);
        ValidateProfile(profile);
        return CloneProfile(profile);
    }

    internal static void ValidatePinnedSelections(
        RobotAttackProfileDefinition profile,
        int roundsResolved,
        IReadOnlyDictionary<int, RobotAttackSelection>? selections)
    {
        if (selections is null || selections.Count != roundsResolved)
            throw new RobotAttackCatalogValidationException(
                $"Pinned attack selections for robot '{profile.RobotId}' do not match {roundsResolved} resolved rounds.");
        var attacksById = profile.Attacks.ToDictionary(
            attack => attack.Id,
            StringComparer.Ordinal);
        for (var round = 1; round <= roundsResolved; round++)
        {
            if (!selections.TryGetValue(round, out var selection) ||
                selection is null ||
                !attacksById.TryGetValue(
                    selection.AttackId,
                    out var attack) ||
                !string.Equals(
                    selection.Name,
                    attack.Name,
                    StringComparison.Ordinal) ||
                selection.RawDamage != attack.RawDamage)
            {
                throw new RobotAttackCatalogValidationException(
                    $"Pinned attack selection for robot '{profile.RobotId}' round {round} is invalid.");
            }
        }
    }

    public RobotAttackSelection Select(
        int seed,
        string raidId,
        string robotId,
        int round) =>
        Select(
            seed,
            raidId,
            robotId,
            round,
            GetProfile(robotId));

    public static RobotAttackSelection Select(
        int seed,
        string raidId,
        string robotId,
        int round,
        RobotAttackProfileDefinition profile)
    {
        var key = FormattableString.Invariant(
            $"robot-attack-v1:{raidId.Length}:{raidId}:{robotId.Length}:{robotId}:{round}");
        var weighted = RaidConditions.Roll(seed, key) * profile.Attacks.Sum(attack => attack.Weight);
        foreach (var attack in profile.Attacks)
        {
            if (weighted < attack.Weight)
                return new RobotAttackSelection(
                    attack.Id,
                    attack.Name,
                    attack.RawDamage);
            weighted -= attack.Weight;
        }
        var fallback = profile.Attacks[^1];
        return new RobotAttackSelection(
            fallback.Id,
            fallback.Name,
            fallback.RawDamage);
    }

    private void Validate()
    {
        if (Profiles.Count != ExpectedRawDamage.Count)
            throw new RobotAttackCatalogValidationException(
                "Catalog must define exactly the three served robot profiles.");

        var profileIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (var profile in Profiles)
        {
            if (profile is null || !profileIds.Add(profile.RobotId))
                throw new RobotAttackCatalogValidationException(
                    $"Unsupported or duplicate robot profile '{profile?.RobotId}'.");
            ValidateProfile(profile);
        }
        if (!ExpectedRawDamage.Keys.All(profileIds.Contains))
            throw new RobotAttackCatalogValidationException(
                "Catalog is missing a served robot profile.");
    }

    private static void ValidateProfile(
        RobotAttackProfileDefinition profile)
    {
        if (!ExpectedRawDamage.TryGetValue(
                profile.RobotId,
                out var expectedRawDamage))
            throw new RobotAttackCatalogValidationException(
                $"Unsupported robot profile '{profile.RobotId}'.");
        if (profile.Attacks is not { Count: >= 2 and <= 3 })
            throw new RobotAttackCatalogValidationException(
                $"Robot '{profile.RobotId}' must define 2-3 attacks.");

        var attackIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (var attack in profile.Attacks)
        {
            if (attack is null ||
                string.IsNullOrWhiteSpace(attack.Id) ||
                string.IsNullOrWhiteSpace(attack.Name) ||
                !attackIds.Add(attack.Id) ||
                attack.Weight <= 0 ||
                attack.RawDamage != expectedRawDamage)
            {
                throw new RobotAttackCatalogValidationException(
                    $"Robot '{profile.RobotId}' has an invalid attack entry.");
            }
        }
    }

    private static RobotAttackProfileDefinition CloneProfile(
        RobotAttackProfileDefinition profile) =>
        profile with
        {
            Attacks = profile.Attacks
                .Select(attack => attack with { })
                .ToArray()
        };
}
