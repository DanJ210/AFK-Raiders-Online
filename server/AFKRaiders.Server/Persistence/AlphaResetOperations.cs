using Microsoft.EntityFrameworkCore;

namespace AFKRaiders.Server.Persistence;

public static class AlphaResetOperations
{
    public static async Task ResetGameStateAsync(
        AfkDbContext database,
        bool keepAccounts,
        CancellationToken cancellationToken = default)
    {
        await using var transaction = await database.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            await database.Database.ExecuteSqlRawAsync(
                """
                DELETE FROM [SessionTickets];
                DELETE FROM [ActiveRaidRecoveries];
                DELETE FROM [PrivateEventOutbox];
                DELETE FROM [PrivateEventCursors];
                DELETE FROM [DomainLedgerEntries];
                DELETE FROM [RaidSettlementReceipts];
                DELETE FROM [DomainTransactions];
                DELETE FROM [WorldCheckpoints];
                DELETE FROM [RequestReceipts];
                DELETE FROM [SharedStockStates];
                DELETE FROM [BalanceStates];
                DELETE FROM [InventoryStates];
                DELETE FROM [RaiderStates];
                """,
                cancellationToken);
            if (!keepAccounts)
                await database.Database.ExecuteSqlRawAsync(
                    "DELETE FROM [Accounts];", cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            throw;
        }
    }
}
