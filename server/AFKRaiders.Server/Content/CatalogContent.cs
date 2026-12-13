using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using AFKRaiders.Server.Domain;

namespace AFKRaiders.Server.Content;

internal sealed record LootCatalogDocument(
    int SchemaVersion,
    string ContentVersion,
    IReadOnlyList<LootCatalogItem> Items,
    IReadOnlyList<OpportunityDefinition> Opportunities,
    IReadOnlyList<WeightedLootEntry> Pool);

internal sealed record ShopCatalogDocument(
    int SchemaVersion,
    IReadOnlyList<WeaponDefinition> Weapons,
    IReadOnlyList<SupplyDefinition> Supplies,
    IReadOnlyList<ShieldDefinition> Shields);

internal sealed record RobotAttackCatalogDocument(
    int SchemaVersion,
    string ContentVersion,
    IReadOnlyList<RobotAttackProfileDefinition> Profiles);

internal sealed record DeadlineBeatCatalogDocument(
    int SchemaVersion,
    string ContentVersion,
    IReadOnlyList<DeadlineBeatStageContent> Stages,
    IReadOnlyList<string> LandedLines);

internal static class CatalogContent
{
    private static readonly JsonSerializerOptions Options = CreateOptions();

    private static JsonSerializerOptions CreateOptions()
    {
        var resolver = new DefaultJsonTypeInfoResolver();
        resolver.Modifiers.Add(type =>
        {
            foreach (var property in type.Properties)
                property.IsRequired = true;
        });
        return new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
            UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
            RespectRequiredConstructorParameters = true,
            RespectNullableAnnotations = true,
            AllowDuplicateProperties = false,
            TypeInfoResolver = resolver
        };
    }

    internal static Stream OpenBundled(string fileName) =>
        typeof(CatalogContent).Assembly.GetManifestResourceStream($"AFKRaiders.Server.Content.{fileName}")
        ?? throw new InvalidDataException($"Bundled catalog '{fileName}' is missing. Rebuild and redeploy the server.");

    internal static LootCatalog LoadLoot()
    {
        using var stream = OpenBundled("loot-catalog.json");
        return ReadLoot(stream);
    }

    internal static ShopCatalogDocument LoadShop()
    {
        using var stream = OpenBundled("shop-catalog.json");
        return ReadShop(stream);
    }

    internal static DeadlineBeatCatalog LoadDeadlineBeats()
    {
        using var stream = OpenBundled("deadline-beat-catalog.json");
        return ReadDeadlineBeats(stream);
    }

    internal const int MinimumDeadlineStageLines = 8;
    internal const int MinimumDeadlineSharedExitLines = 4;
    internal const int MinimumDeadlineLandedLines = 8;

    internal static DeadlineBeatCatalog ReadDeadlineBeats(Stream stream)
    {
        const string source = "deadline-beat-catalog.json";
        var document = Read<DeadlineBeatCatalogDocument>(stream, source);
        Require(document.SchemaVersion == 1, source, "Unsupported schemaVersion; expected 1.");
        Require(!string.IsNullOrWhiteSpace(document.ContentVersion), source, "ContentVersion cannot be empty.");
        Require(document.Stages is not null, source, "Stages cannot be null.");
        var expectedIds = RaidConditions.DeadlineStages.Skip(1).Select(stage => stage.Id).ToArray();
        Require(document.Stages.Select(stage => stage?.Id).SequenceEqual(expectedIds), source,
            $"Stages must be exactly: {string.Join(", ", expectedIds)}.");
        var seen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var stage in document.Stages)
        {
            Require(!string.IsNullOrWhiteSpace(stage.Fact) && IsSingleLine(stage.Fact), source,
                $"Stage '{stage.Id}' requires a single-line fact.");
            Require(seen.Add(stage.Fact), source, $"Duplicate deadline text '{stage.Fact}'.");
            ValidateDeadlineLines(stage.Lines, MinimumDeadlineStageLines, $"Stage '{stage.Id}' lines", seen, source);
            ValidateDeadlineLines(
                stage.SharedExitLines, MinimumDeadlineSharedExitLines, $"Stage '{stage.Id}' sharedExitLines", seen, source);
        }
        ValidateDeadlineLines(document.LandedLines, MinimumDeadlineLandedLines, "landedLines", seen, source);
        return new DeadlineBeatCatalog(document.ContentVersion, document.Stages, document.LandedLines);
    }

    private static void ValidateDeadlineLines(
        IReadOnlyList<string>? lines, int minimum, string label, HashSet<string> seen, string source)
    {
        Require(lines is not null && lines.Count >= minimum, source, $"{label} requires at least {minimum} entries.");
        foreach (var line in lines)
        {
            Require(!string.IsNullOrWhiteSpace(line) && IsSingleLine(line), source,
                $"{label} cannot contain blank or multiline entries.");
            Require(line.IndexOfAny(['{', '}']) < 0, source, $"{label} cannot contain placeholders.");
            Require(seen.Add(line), source, $"Duplicate deadline text '{line}'.");
        }
    }

    private static bool IsSingleLine(string text) => text.IndexOfAny(['\r', '\n']) < 0;

    internal static RobotAttackCatalog LoadRobotAttacks()
    {
        using var stream = OpenBundled("robot-attack-catalog.json");
        return ReadRobotAttacks(stream);
    }

    internal static RobotAttackCatalog ReadRobotAttacks(Stream stream)
    {
        const string source = "robot-attack-catalog.json";
        var document = Read<RobotAttackCatalogDocument>(stream, source);
        Require(document.SchemaVersion == 1, source,
            "Unsupported schemaVersion; expected 1.");
        try
        {
            return new RobotAttackCatalog(
                document.ContentVersion,
                document.Profiles);
        }
        catch (RobotAttackCatalogValidationException exception)
        {
            throw new InvalidDataException(
                $"{source}: {exception.Message}",
                exception);
        }
    }

    internal static LootCatalog ReadLoot(Stream stream)
    {
        const string source = "loot-catalog.json";
        var document = Read<LootCatalogDocument>(stream, source);
        Require(document.SchemaVersion == 4, source, "Unsupported schemaVersion; expected 4.");
        Require(document.Items is { Count: > 0 } && document.Opportunities is { Count: > 0 },
            source, "Items and opportunities must be nonempty arrays.");
        foreach (var item in document.Items)
        {
            Require(item is not null, source, "Items cannot contain null.");
            Require(!string.IsNullOrWhiteSpace(item.Category), source, $"Item '{item.Id}' requires a category.");
            Require(item.EligibilityCategories is { Count: > 0 }, source,
                $"Item '{item.Id}' requires eligibilityCategories.");
        }
        foreach (var opportunity in document.Opportunities)
        {
            Require(opportunity is not null, source, "Opportunities cannot contain null.");
            Require(opportunity.FixedItemIds is not null, source, $"Opportunity '{opportunity.Id}' requires fixedItemIds.");
            Require(opportunity.FixedItemIds.All(id => !string.IsNullOrWhiteSpace(id)), source,
                $"Opportunity '{opportunity.Id}' contains an empty fixed item reference.");
            Require(opportunity.EligibleCategories is { Count: > 0 }, source,
                $"Opportunity '{opportunity.Id}' requires eligibleCategories.");
        }
        try
        {
            return new LootCatalog(document.ContentVersion, document.Items, document.Opportunities, document.Pool);
        }
        catch (LootCatalogValidationException exception)
        {
            throw new InvalidDataException($"{source}: {exception.Message}", exception);
        }
    }

    internal static ShopCatalogDocument ReadShop(Stream stream)
    {
        const string source = "shop-catalog.json";
        var document = Read<ShopCatalogDocument>(stream, source);
        Require(document.SchemaVersion == 2, source, "Unsupported schemaVersion; expected 2.");
        Require(document.Weapons is { Count: > 0 } && document.Supplies is { Count: > 0 } && document.Shields is { Count: > 0 },
            source, "Weapons, supplies and shields must be nonempty arrays.");
        var ids = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var weapon in document.Weapons)
        {
            Require(weapon is not null, source, "Weapons cannot contain null.");
            ValidateEntry(weapon.Id, weapon.Name, weapon.Flavor, weapon.Value, weapon.Rarity, ids, source);
            Require(weapon.Damage > 0 && weapon.DamageMin > 0 && weapon.DamageMax >= weapon.DamageMin
                && double.IsFinite(weapon.DamageMultiplier) && weapon.DamageMultiplier > 0
                && weapon.DurabilityMax > 0 && weapon.RepairCost >= 0,
                source, $"Weapon '{weapon.Id}' has invalid damage, durability or repair fields.");
        }
        Require(document.Weapons.Any(weapon => string.Equals(weapon.Id, "tea_kettle", StringComparison.OrdinalIgnoreCase)),
            source, "Starter weapon 'tea_kettle' is missing.");
        foreach (var supply in document.Supplies)
        {
            Require(supply is not null, source, "Supplies cannot contain null.");
            ValidateEntry(supply.Id, supply.Name, supply.Flavor, supply.Value, supply.Rarity, ids, source);
            Require(supply.HealAmount >= 0 && supply.ReviveAmount >= 0 && supply.ChargeAmount >= 0,
                source, $"Supply '{supply.Id}' has a negative effect amount.");
            Require(supply.Category switch
            {
                "Medical" => (supply.HealAmount > 0 || supply.ReviveAmount > 0) && supply.ChargeAmount == 0,
                "ShieldRecharger" => supply.ChargeAmount > 0 && supply.HealAmount == 0 && supply.ReviveAmount == 0,
                _ => false
            }, source, $"Supply '{supply.Id}' has an unsupported category or incompatible effects.");
        }
        ShieldDefinition? previous = null;
        var expectedTiers = new[] { ShieldTier.Light, ShieldTier.Medium, ShieldTier.Heavy };
        Require(document.Shields.Count == expectedTiers.Length, source,
            "Shields must define exactly the Light, Medium and Heavy tiers.");
        for (var index = 0; index < document.Shields.Count; index++)
        {
            var shield = document.Shields[index];
            Require(shield is not null, source, "Shields cannot contain null.");
            Require(!string.IsNullOrWhiteSpace(shield.Id) && !string.IsNullOrWhiteSpace(shield.Name)
                && !string.IsNullOrWhiteSpace(shield.Color) && !string.IsNullOrWhiteSpace(shield.Flavor),
                source, "Shield entries require id, name, color and flavor.");
            Require(ids.Add(shield.Id), source, $"Duplicate shop ID '{shield.Id}' (case-insensitive).");
            Require(Enum.TryParse<ShieldTier>(shield.Tier, ignoreCase: false, out var tier) && tier == expectedTiers[index]
                && shield.Tier == tier.ToString(),
                source, $"Shield '{shield.Id}' must be tier '{expectedTiers[index]}' in Light, Medium, Heavy order.");
            Require(shield.MaxCharge > 0 && shield.MitigationPermille is > 0 and < 1000 && shield.Value > 0,
                source, $"Shield '{shield.Id}' has invalid charge, mitigation or value.");
            Require(previous is null || (shield.MaxCharge > previous.MaxCharge
                    && shield.MitigationPermille > previous.MitigationPermille && shield.Value > previous.Value),
                source, $"Shield '{shield.Id}' must strictly improve charge, mitigation and value over the previous tier.");
            previous = shield;
        }
        return document with
        {
            Weapons = Array.AsReadOnly(document.Weapons.ToArray()),
            Supplies = Array.AsReadOnly(document.Supplies.ToArray()),
            Shields = Array.AsReadOnly(document.Shields.ToArray())
        };
    }

    private static void ValidateEntry(string id, string name, string flavor, int value, int rarity,
        HashSet<string> ids, string source)
    {
        Require(!string.IsNullOrWhiteSpace(id) && !string.IsNullOrWhiteSpace(name)
            && !string.IsNullOrWhiteSpace(flavor), source, "Shop entries require id, name and flavor.");
        Require(ids.Add(id), source, $"Duplicate shop ID '{id}' (case-insensitive).");
        Require(value >= 0 && rarity > 0, source, $"Shop entry '{id}' has an invalid value or rarity.");
    }

    internal static T Read<T>(Stream stream, string source)
    {
        try
        {
            return JsonSerializer.Deserialize<T>(stream, Options)
                ?? throw new InvalidDataException($"{source}: Catalog cannot be null.");
        }
        catch (JsonException exception)
        {
            throw new InvalidDataException($"{source}: {exception.Message}", exception);
        }
    }

    private static void Require(
        [System.Diagnostics.CodeAnalysis.DoesNotReturnIf(false)] bool condition, string source, string message)
    {
        if (!condition)
            throw new InvalidDataException($"{source}: {message}");
    }
}
