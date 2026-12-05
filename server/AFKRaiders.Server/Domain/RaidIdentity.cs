namespace AFKRaiders.Server.Domain;

internal static class RaidIdentity
{
    public static bool IsValidSlot(string? slot) =>
        slot is "raider-one" or "raider-two"
        || slot is not null
        && slot.StartsWith("raider-", StringComparison.Ordinal)
        && slot.Length > "raider-".Length
        && slot["raider-".Length..].All(char.IsAsciiDigit);

    public static string DisplayName(string slot) => slot switch
    {
        "raider-one" => "Mira \"Refund\" Malone",
        "raider-two" => "Dev \"Wet Socks\" Kowalski",
        _ => $"Desperanza Raider {int.Parse(slot["raider-".Length..]):000}"
    };
}
