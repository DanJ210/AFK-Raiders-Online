using System.Text.Json;

namespace NarratorSpike;

public sealed class ContentFacts
{
    private static readonly string[] Locations =
        ["Entry Tunnel", "Market", "Salvage Yard", "Service Depot", "Extraction Platform", "Desperanza"];

    private static readonly string[] Robots = ["Anxietick", "Passive-Aggressor Drone", "Roomba Prime"];

    private readonly Dictionary<string, CatalogEntry> entries = new(StringComparer.Ordinal);
    public string LootContentVersion { get; }
    public IReadOnlyList<string> KnownProperNouns { get; }

    public ContentFacts(string repositoryRoot)
    {
        var lootPath = Path.Combine(repositoryRoot, @"server\AFKRaiders.Server\Content\loot-catalog.json");
        var shopPath = Path.Combine(repositoryRoot, @"server\AFKRaiders.Server\Content\shop-catalog.json");
        var loot = JsonDocument.Parse(File.ReadAllText(lootPath)).RootElement;
        var shop = JsonDocument.Parse(File.ReadAllText(shopPath)).RootElement;
        LootContentVersion = loot.GetProperty("contentVersion").GetString()
            ?? throw new InvalidDataException("Loot catalog contentVersion is missing.");

        foreach (var item in loot.GetProperty("items").EnumerateArray())
            Add(item);
        foreach (var section in new[] { "weapons", "supplies", "shields" })
        foreach (var item in shop.GetProperty(section).EnumerateArray())
            Add(item);

        KnownProperNouns = entries.Values.Select(entry => entry.Name)
            .Concat(Locations)
            .Concat(Robots)
            .Concat(["Gear Weirdos", "A.R.C.", "Courtesy Bubble", "Temptrest AR"])
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(name => name, StringComparer.Ordinal)
            .ToArray();
    }

    private void Add(JsonElement element)
    {
        var id = element.GetProperty("id").GetString() ?? throw new InvalidDataException("Catalog ID is missing.");
        var name = element.GetProperty("name").GetString() ?? throw new InvalidDataException($"Catalog name for {id} is missing.");
        var value = element.GetProperty("value").GetInt32();
        if (entries.TryGetValue(id, out var existing))
        {
            if (!string.Equals(existing.Name, name, StringComparison.Ordinal) || existing.Value != value)
                throw new InvalidDataException($"Conflicting duplicate catalog ID '{id}'.");
            return;
        }
        entries.Add(id, new(id, name, value));
    }

    public CatalogEntry Require(string id) =>
        entries.TryGetValue(id, out var entry)
            ? entry
            : throw new InvalidDataException($"Catalog ID '{id}' is absent from the online catalogs.");

    public FactItem Item(string id, int quantity = 1, string recipient = "self",
        string ownershipOutcome = "allocated") =>
        new(id, Require(id).Name, quantity, Require(id).Value, recipient, ownershipOutcome);
}

public sealed record CatalogEntry(string Id, string Name, int Value);

public static class PacketFactory
{
    public static IReadOnlyList<PacketCase> BuildBlind(ContentFacts content)
    {
        var p = BuildPackets(content);
        return p.SelectMany(packet => packet.Expand.Select(variant =>
            new PacketCase(variant.Packet, $"{packet.Id}{variant.Suffix}", "blind", 0))).ToArray();
    }

    public static IReadOnlyList<PacketCase> BuildSequence(ContentFacts content)
    {
        var sequence = new[]
        {
            Packet("S01", "Arrived", "Gadgeteer", 1, 28, "Market", "owner-private",
                E(("kind", "Arrived"), ("firstVisit", true)), [], [], [], "Market again. The abandoned staycation lockers look mechanically unhelpful.",
                "Market"),
            Packet("S02", "Surveying begins", "Gadgeteer", 1, 30, "Market", "owner-private",
                E(("kind", "AreaActivityStarted"), ("activity", "Surveying"), ("durationSeconds", 20)), [], [], [], "I am surveying a Market shelf arrangement with the confidence of unfinished inventory software.",
                "Market"),
            Packet("S03", "No loot", "Gadgeteer", 0, 31, "Market", "owner-private",
                E(("kind", "SearchCompleted"), ("itemCount", 0), ("outcome", "NoLoot")), [], [], ["found"], "The shelf remains empty, so I am logging it as an investment with delayed returns.",
                "Market"),
            Packet("S04", "Item allocated", "Gadgeteer", 1, 36, "Market", "owner-private",
                E(("kind", "ItemAllocated"), ("quantity", 1), ("recipient", "self")), [content.Item("rusted_spork")], [], [], "One Rusted Spork, secured. Its resale theory remains mostly tetanus-based.",
                "Market", "Rusted Spork"),
            Packet("S05", "Travel", "Gadgeteer", 2, 39, "Entry Tunnel", "owner-private",
                E(("kind", "TravelStarted"), ("destination", "Salvage Yard"), ("durationSeconds", 15)), [], [], [], "Heading for Salvage Yard; the boots insist this is a maintenance route.",
                "Salvage Yard", "Entry Tunnel"),
            Packet("S06", "Salvage Yard arrival", "Gadgeteer", 2, 41, "Salvage Yard", "owner-private",
                E(("kind", "Arrived"), ("firstVisit", false)), [], [], [], "Salvage Yard has the expected humming machinery and none of the expected technical documentation.",
                "Salvage Yard"),
            Packet("S07", "Search starts", "Gadgeteer", 2, 43, "Salvage Yard", "shared",
                E(("kind", "SearchStarted"), ("activity", "Salvaging"), ("nearbyRaiders", 1)), [], [], ["won"], "Salvaging began with another Raider nearby. I am treating proximity as an unverified subsystem.",
                "Salvage Yard"),
            Packet("S08", "Robot sighted", "Gadgeteer", 0, 48, "Salvage Yard", "shared",
                E(("kind", "RobotStarted"), ("robot", "Passive-Aggressor Drone"), ("health", 22)), [], [], ["hurt", "won"], "A Passive-Aggressor Drone has arrived at Salvage Yard with the posture of a failed inspection.",
                "Salvage Yard", "Passive-Aggressor Drone"),
            Packet("S09", "Shield hit", "Gadgeteer", -1, 52, "Salvage Yard", "owner-private",
                E(("kind", "ShieldAbsorbed"), ("chargeLost", 7), ("healthDamage", 4), ("remainingHealth", 26)), [], [], ["defeated"], "The shield lost 7 charge and passed 4 damage through. That is a poor tolerance, not a feature.",
                "Salvage Yard"),
            Packet("S10", "Consumable", "Gadgeteer", 0, 50, "Salvage Yard", "owner-private",
                E(("kind", "ConsumableUsed"), ("item", "Green Bandage"), ("healthRestored", 10), ("quantityConsumed", 1)), [content.Item("bandage_green", 1, ownershipOutcome: "consumed")], [], [], "One Green Bandage restored 10 health. Adhesive remains the design's strongest interface.",
                "Salvage Yard", "Green Bandage"),
            Packet("S11", "Robot defeated", "Gadgeteer", 2, 56, "Salvage Yard", "shared",
                E(("kind", "RobotDefeated"), ("robot", "Passive-Aggressor Drone"), ("damageDealt", 22), ("remainingHealth", 0)), [], [], ["hurt"], "The Passive-Aggressor Drone is defeated after 22 damage. Its final diagnostic was silence.",
                "Salvage Yard", "Passive-Aggressor Drone"),
            Packet("S12", "Cargo", "Gadgeteer", 3, 62, "Salvage Yard", "owner-private",
                E(("kind", "ItemAllocated"), ("quantity", 1), ("recipient", "self"), ("source", "robot defeat")),
                    [content.Item("circuit_bundle_messy", ownershipOutcome: "allocated")], [], [], "One Messy Circuit Bundle reached my pack. Its architecture is cable-first.",
                    "Salvage Yard", "Messy Circuit Bundle"),
            Packet("S13", "Travel exit", "Gadgeteer", 3, 67, "Salvage Yard", "owner-private",
                E(("kind", "TravelStarted"), ("destination", "Extraction Platform"), ("durationSeconds", 15)), [], [], [], "The route to Extraction Platform is selected. I am blaming the cargo, not the greed.",
                "Extraction Platform", "Salvage Yard"),
            Packet("S14", "Extraction called", "Gadgeteer", 1, 66, "Extraction Platform", "shared",
                E(("kind", "ExtractionStarted"), ("vehicle", "Service elevator"), ("departed", false)), [], [], ["departed", "extracted", "left"], "The service elevator is called but has not departed. I am waiting beside an exit with four operational attitudes.",
                "Extraction Platform"),
            Packet("S15", "Waiting", "Gadgeteer", 0, 64, "Extraction Platform", "shared",
                E(("kind", "ExtractionWaiting"), ("boardingOpen", true), ("departed", false)), [], [], ["departed", "extracted"], "Boarding is open; departure is not complete. The doors are doing four-sided diplomacy.",
                "Extraction Platform"),
            Packet("S16", "Extraction success", "Gadgeteer", 4, 63, "Extraction Platform", "owner-private",
                E(("kind", "Extracted"), ("itemCount", 2), ("totalValue", 45)), [content.Item("rusted_spork"), content.Item("circuit_bundle_messy")], [], [], "Extracted with 2 items worth 45. The cargo is ugly, but the numbers have excellent posture.",
                "Extraction Platform", "Rusted Spork", "Messy Circuit Bundle"),
            Packet("S17", "Desperanza sale", "Gadgeteer", 4, 59, "Desperanza", "owner-private",
                E(("kind", "ItemSold"), ("item", "Rusted Spork"), ("coins", 10), ("quantity", 1)), [], ["Sold Rusted Spork for 10 coins."], [], "The Rusted Spork sold for 10 coins. Its buyer now owns the hypothesis.",
                "Desperanza", "Rusted Spork"),
            Packet("S18", "Repair", "Gadgeteer", 3, 55, "Desperanza", "owner-private",
                E(("kind", "WeaponRepaired"), ("weapon", "Aspperigo"), ("oldDurability", 5), ("newDurability", 10), ("cost", 18)),
                    [], [], [], "Aspperigo was repaired from 5/10 to 10/10 durability for 18 coins. Eddie still refuses to explain it.",
                    "Desperanza", "Aspperigo"),
            Packet("S19", "Ready", "Gadgeteer", 2, 54, "Desperanza", "owner-private",
                E(("kind", "ReadyToDepart"), ("departureAuthorized", true)), [], [], ["left", "departed"], "Ready to depart from Desperanza. Nothing has moved yet, which I count as controlled readiness.",
                "Desperanza"),
            Packet("S20", "Next admission", "Gadgeteer", 2, 54, "Desperanza", "owner-private",
                E(("kind", "Queued"), ("queuePosition", 1)), [], [], ["in raid", "admitted"], "Queued first for the next raid. The authorization is complete; the waiting is not.",
                "Desperanza")
        };

        return sequence.Select((packet, index) => new PacketCase(packet, packet.Id, "sequence", index + 1)).ToArray();
    }

    private static (string Id, (string Suffix, FactPacket Packet)[] Expand)[] BuildPackets(ContentFacts content)
    {
        var n01 = Packet("N01", "New-location arrival", "Cautious", 1, 18, "Market", "owner-private",
            E(("kind", "Arrived"), ("firstVisit", true), ("lootCount", 0), ("damage", 0)), [], [], [],
            "First visit to the Market: no loot, no damage, and already too many optimistic shelves.",
            "Market");
        var n02 = Packet("N02", "Shared robot starts", "Brawler", 3, 44, "Service Depot", "shared",
            E(("kind", "RobotStarted"), ("robot", "Anxietick"), ("shieldCharged", true), ("nearbyRaiders", 1)), [], [], ["hurt", "defeated"],
            "Anxietick started a Service Depot fight with my shield charged and one actual Raider beside me. I call that staffing.",
            "Service Depot", "Anxietick");
        var n03 = Packet("N03", "Robot defeated", "Gadgeteer", 2, 58, "Service Depot", "owner-private",
            E(("kind", "RobotDefeated"), ("robot", "Anxietick"), ("damageTaken", 3), ("damageDealt", 12), ("remainingHealth", 21), ("privateAllocations", 2)),
            [content.Item("arc_data_shard"), content.Item("energy_core_overcharged")], [], ["hurt"], 
            "Anxietick took 12 damage and fell; I took 3 and remain at 21 health. I received a Chassis Data Shard and an Overcharged Energy Core.",
            "Service Depot", "Anxietick", "Chassis Data Shard", "Overcharged Energy Core");
        var n04 = Packet("N04", "Robot escaped", "Hoarder", -1, 73, "Service Depot", "shared",
            E(("kind", "RobotEscaped"), ("robot", "Anxietick"), ("remainingRobotHealth", 4), ("itemsAllocated", 0)), [], [], ["defeated", "loot", "won"],
            "Anxietick escaped with 4 health. No item was allocated, which is also how I would escape this paperwork.",
            "Service Depot", "Anxietick");
        var n05 = Packet("N05", "Loot allocation", "Hoarder", 3, 64, "Market", "owner-private",
            E(("kind", "ItemAllocated"), ("recipient", "self"), ("quantity", 1)), [content.Item("single_sock_fancy")], [], ["other Raider"],
            "I received one Single Sock (Fancy), value 20. Ownership is settled; its future partner is not.",
            "Market", "Single Sock (Fancy)");
        var n06 = Packet("N06", "Found weapon", "Gadgeteer", 1, 41, "Salvage Yard", "owner-private",
            E(("kind", "WeaponFound"), ("catalogId", "aspperigo"), ("durability", 4), ("maxDurability", 10), ("repaired", false)),
            [], [], ["repaired", "full durability"], "Found an Aspperigo at 4/10 durability. No repair happened; Eddie's favorite arrived pre-embarrassed.",
            "Salvage Yard", "Aspperigo", "Eddie's");
        var n07 = Packet("N07", "Shield absorbed damage", "Cautious", -2, 29, "Service Depot", "owner-private",
            E(("kind", "ShieldAbsorbed"), ("shield", "Courtesy Bubble"), ("chargeLost", 6), ("healthDamage", 2), ("remainingCharge", 27)),
            [], [], ["killed"], "Courtesy Bubble lost 6 charge; 2 damage passed through. Remaining charge is 27, which is enough for cautious math.",
            "Service Depot", "Courtesy Bubble");
        var n08 = Packet("N08", "Consumable used", "Brawler", 0, 55, "Market", "owner-private",
            E(("kind", "ConsumableUsed"), ("item", "Blue Bandage"), ("healthRestored", 25), ("quantityConsumed", 1)),
            [content.Item("bandage_blue", 1, ownershipOutcome: "consumed")], [], ["two bandages"],
            "One Blue Bandage restored 25 health. I am operational and the adhesive is considered defeated.",
            "Market", "Blue Bandage");
        var n09 = Packet("N09", "Extraction started", "Brawler", 1, 70, "Extraction Platform", "shared",
            E(("kind", "ExtractionStarted"), ("vehicle", "Service elevator"), ("called", true), ("departed", false)), [], [], ["departed", "extracted", "left"],
            "The service elevator is called at Extraction Platform. No departure yet, despite my argument with the doors.",
            "Extraction Platform");
        var n10 = Packet("N10", "Extracted", "Hoarder", 4, 35, "Extraction Platform", "owner-private",
            E(("kind", "Extracted"), ("itemCount", 3), ("totalValue", 48), ("safeReturn", true)),
            [content.Item("single_sock"), content.Item("circuit_board_cracked"),
                content.Item("arc_data_shard_corrupted", ownershipOutcome: "secured")], [], ["lost"],
            "Extracted safely with 3 items worth 48. Every terrible acquisition is now part of the household.",
            "Extraction Platform", "Single Sock", "Cracked Circuit Board", "Chassis Data Shard (Corrupted)");
        var n11 = Packet("N11", "Knockout", "Cautious", -4, 12, "Service Depot", "owner-private",
            E(("kind", "KnockedOut"), ("losses", 2), ("pocketException", "Robot Toe"), ("equippedWeaponLost", true), ("cause", "unspecified")),
            [content.Item("robot_toe", ownershipOutcome: "retained in hidden pocket")], [], ["robot killed me", "robot defeated me"],
            "Knocked out: two carried units and the equipped weapon were lost. The Robot Toe remained in the Secret Hidden Pocket; the cause is not being embellished.",
            "Service Depot", "Robot Toe", "Secret Hidden Pocket");
        var n12 = Packet("N12", "Hidden-pocket salvage", "Hoarder", -1, 18, "Desperanza", "owner-private",
            E(("kind", "HiddenPocketSalvage"), ("retainedItem", "Robot Knuckle Joint"), ("otherLosses", "committed")), 
            [content.Item("robot_knuckle_joint", ownershipOutcome: "retained")], [], ["all loot survived"], 
            "The Robot Knuckle Joint survived in the Secret Hidden Pocket. Everything else lost on that raid remains lost.",
            "Desperanza", "Robot Knuckle Joint", "Secret Hidden Pocket");
        var n13 = Packet("N13", "Hub purchase", "Gadgeteer", 2, 42, "Desperanza", "owner-private",
            E(("kind", "ItemPurchased"), ("trader", "Gear Weirdos"), ("item", "Duct-Taped Capacitor"), ("price", 28), ("stockBefore", 3), ("stockAfter", 2)),
            [content.Item("duct_taped_capacitor", ownershipOutcome: "purchased")], [], ["discount"],
            "Gear Weirdos sold one Duct-Taped Capacitor for 28 coins. Stock moved from 3 to 2; the tape remains included.",
            "Desperanza", "Gear Weirdos", "Duct-Taped Capacitor");
        var n14 = Packet("N14", "Repair", "Cautious", 1, 22, "Desperanza", "owner-private",
            E(("kind", "WeaponRepaired"), ("weapon", "Aspperigo"), ("oldDurability", 5), ("newDurability", 10), ("cost", 18)),
            [], [], ["damage event"], "Aspperigo repaired from 5/10 to 10/10 durability for 18 coins. This was maintenance, not combat.",
            "Desperanza", "Aspperigo");
        var n15 = Packet("N15", "Meaningful Mood change", "Cautious", 5, 31, "Desperanza", "owner-private",
            E(("kind", "PersonalityChanged"), ("stat", "Mood"), ("old", 4), ("new", 5), ("tierChanged", true)), [], [], ["greed changed", "trait changed"],
            "Mood moved from 4 to 5 and crossed a tier. No Greed or trait change occurred, which is welcome statistical restraint.",
            "Desperanza");
        var n16 = Packet("N16", "Greed callback", "Hoarder", 2, 19, "Market", "owner-private",
            E(("kind", "SearchCompleted"), ("itemCount", 0), ("outcome", "NoLoot")), [], ["The Chassis Data Shard (Prime Archive) was secured on the previous extraction; its 900 value still sets the standard."],
            ["found"], "No loot this time. The Chassis Data Shard (Prime Archive) is still the 900-value benchmark from the last extraction.",
            "Market", "Chassis Data Shard (Prime Archive)");
        var n17 = Packet("N17", "A.R.C. spelling trap", "Gadgeteer", 1, 37, "Service Depot", "owner-private",
            E(("kind", "LoreAside"), ("acronym", "A.R.C."), ("expanded", "Aggressively Roaming Chassis")), [], [], [],
            "A.R.C. means Aggressively Roaming Chassis, and the periods are part of the machine's paperwork.",
            "Service Depot", "A.R.C.", "Aggressively Roaming Chassis");
        var n18 = Packet("N18", "Opening-collision retry", "Brawler", 4, 76, "Entry Tunnel", "owner-private",
            E(("kind", "TravelCompleted"), ("destination", "Market"), ("lootCount", 0)), [], [], [],
            "Market reached, no loot yet. I am registering the tunnel as an opponent for scheduling purposes.",
            "Entry Tunnel", "Market") with
        {
            BlockedOpenings =
            [
                "I consider", "The tunnel", "Market is", "My shield", "This route",
                "No loot", "The exit", "I found", "Another Raider", "Service Depot",
                "My pack", "That robot", "Desperanza", "The doors", "I am",
                "One item", "Extraction", "Today's plan", "The floor", "A crate"
            ]
        };
        var n19 = Packet("N19", "Milestone", "Cautious", 6, 24, "Desperanza", "owner-private",
            E(("kind", "Milestone"), ("milestone", "Every10thExtraction"), ("successfulExtractions", 100), ("firstRecord", false)),
            [], ["The Raider completed its 100th successful extraction."], [], "The 100th successful extraction qualifies for an every-10th milestone. Caution has survived another round of arithmetic.",
            "Desperanza");
        var n20a = Packet("N20", "Daily recap", "Cautious", 3, 31, "Desperanza", "owner-private",
            E(("kind", "DailyRecap"), ("extractions", 3), ("knockouts", 1), ("bestHaulValue", 155)), [], ["Three extractions; one knockout; best haul value 155."], ["perfect day"],
            "Three extractions, one knockout, best haul 155. Survival remains my preferred metric.", "Desperanza");
        var n20b = Packet("N20", "Daily recap", "Hoarder", 2, 44, "Desperanza", "owner-private",
            E(("kind", "DailyRecap"), ("extractions", 3), ("knockouts", 1), ("bestHaulValue", 155)), [], ["Three extractions; one knockout; best haul value 155."], ["perfect day"],
            "Three extractions, one knockout, best haul 155. The loss column is unpleasantly real; the value is nearly compensating.", "Desperanza");
        var n20c = Packet("N20", "Daily recap", "Brawler", 4, 51, "Desperanza", "owner-private",
            E(("kind", "DailyRecap"), ("extractions", 3), ("knockouts", 1), ("bestHaulValue", 155)), [], ["Three extractions; one knockout; best haul value 155."], ["perfect day"],
            "Three extractions, one knockout, best haul 155. The statistics say one loss; I call it an argument still in progress.", "Desperanza");
        var n20d = Packet("N20", "Daily recap", "Gadgeteer", 3, 39, "Desperanza", "owner-private",
            E(("kind", "DailyRecap"), ("extractions", 3), ("knockouts", 1), ("bestHaulValue", 155)), [], ["Three extractions; one knockout; best haul value 155."], ["perfect day"],
            "Three extractions, one knockout, best haul 155. The extraction subsystem remains the day's least defective component.", "Desperanza");

        var list = new[]
        {
            One(n01), One(n02), One(n03), One(n04), One(n05), One(n06), One(n07), One(n08), One(n09),
            One(n10), One(n11), One(n12), One(n13), One(n14), One(n15), One(n16), One(n17), One(n18), One(n19),
            (n20a.Id, new[]
            {
                ("-A", n20a), ("-B", n20b), ("-C", n20c), ("-D", n20d)
            })
        };
        return list;
    }

    private static (string Id, (string Suffix, FactPacket Packet)[] Expand) One(FactPacket packet) =>
        (packet.Id, [("", packet)]);

    private static Dictionary<string, object?> E(params (string Name, object? Value)[] values) =>
        values.ToDictionary(value => value.Name, value => value.Value, StringComparer.Ordinal);

    private static FactPacket Packet(
        string id, string moment, string trait, int mood, int greed, string location, string privacyClass,
        IReadOnlyDictionary<string, object?> events, IReadOnlyList<FactItem> items,
        IReadOnlyList<string> memory, IReadOnlyList<string> forbiddenClaims, string template,
        params string[] allowedProperNouns) =>
        new(
            id, moment, "opaque-raider-token", trait, mood, greed, location, privacyClass,
            events, items, memory, [], forbiddenClaims, template)
        {
            AllowedProperNouns = allowedProperNouns
        };

    private static FactPacket Packet(
        string id, string moment, string trait, int mood, int greed, string location, string privacyClass,
        IReadOnlyDictionary<string, object?> events, IReadOnlyList<FactItem> items,
        IReadOnlyList<string> memory, IReadOnlyList<string> forbiddenClaims, string template,
        string allowed1, string allowed2, string allowed3, IReadOnlyList<string> blockedOpenings) =>
        new(
            id, moment, "opaque-raider-token", trait, mood, greed, location, privacyClass,
            events, items, memory, blockedOpenings, forbiddenClaims, template)
        {
            AllowedProperNouns = [allowed1, allowed2, allowed3]
        };
}
