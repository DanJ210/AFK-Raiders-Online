using AFKRaiders.Server.Persistence;
using Microsoft.EntityFrameworkCore;

const string confirmation = "RESET_ALPHA_GAME_STATE";
var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__AfkRaidersSql");
if (string.IsNullOrWhiteSpace(connectionString))
{
    Console.Error.WriteLine(
        "ConnectionStrings__AfkRaidersSql is required. The command never guesses a server or database.");
    return 2;
}

var confirmed = Argument(args, "--confirm") == confirmation;
var keepAccountsValue = Argument(args, "--keep-accounts");
if (!confirmed || !bool.TryParse(keepAccountsValue, out var keepAccounts))
{
    Console.Error.WriteLine(
        $"Usage: dotnet run --project tools/AFKRaiders.AlphaReset -- --confirm {confirmation} --keep-accounts <true|false>");
    return 2;
}

var options = new DbContextOptionsBuilder<AfkDbContext>()
    .UseAzureSql(connectionString, sql => sql.UseCompatibilityLevel(160))
    .Options;
await using var database = new AfkDbContext(options);
await AlphaResetOperations.ResetGameStateAsync(database, keepAccounts);
Console.WriteLine(keepAccounts
    ? "Alpha game state reset completed; provider identities/accounts were retained."
    : "Alpha game state and accounts reset completed.");
return 0;

static string? Argument(string[] arguments, string name)
{
    var index = Array.IndexOf(arguments, name);
    return index >= 0 && index + 1 < arguments.Length
        ? arguments[index + 1]
        : null;
}
