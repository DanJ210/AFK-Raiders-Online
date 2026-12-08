using Microsoft.AspNetCore.DataProtection.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace AFKRaiders.Server.Persistence;

public sealed class AfkDbContext(DbContextOptions<AfkDbContext> options)
    : DbContext(options), IDataProtectionKeyContext
{
    public DbSet<AccountStateEntity> Accounts => Set<AccountStateEntity>();
    public DbSet<RaiderStateEntity> RaiderStates => Set<RaiderStateEntity>();
    public DbSet<InventoryStateEntity> InventoryStates => Set<InventoryStateEntity>();
    public DbSet<BalanceStateEntity> BalanceStates => Set<BalanceStateEntity>();
    public DbSet<RequestReceiptEntity> RequestReceipts => Set<RequestReceiptEntity>();
    public DbSet<SharedStockStateEntity> SharedStockStates => Set<SharedStockStateEntity>();
    public DbSet<SessionTicketEntity> SessionTickets => Set<SessionTicketEntity>();
    public DbSet<ActiveRaidRecoveryEntity> ActiveRaidRecoveries => Set<ActiveRaidRecoveryEntity>();
    public DbSet<WorldCheckpointEntity> WorldCheckpoints => Set<WorldCheckpointEntity>();
    public DbSet<DomainTransactionEntity> DomainTransactions => Set<DomainTransactionEntity>();
    public DbSet<DomainLedgerEntryEntity> DomainLedgerEntries => Set<DomainLedgerEntryEntity>();
    public DbSet<RaidSettlementReceiptEntity> RaidSettlementReceipts => Set<RaidSettlementReceiptEntity>();
    public DbSet<PrivateEventCursorEntity> PrivateEventCursors => Set<PrivateEventCursorEntity>();
    public DbSet<PrivateEventOutboxEntity> PrivateEventOutbox => Set<PrivateEventOutboxEntity>();
    public DbSet<StoreMetadataEntity> StoreMetadata => Set<StoreMetadataEntity>();
    public DbSet<DataProtectionKey> DataProtectionKeys => Set<DataProtectionKey>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<AccountStateEntity>(entity =>
        {
            entity.HasKey(e => e.AccountId);
            entity.Property(e => e.AccountId).HasMaxLength(128);
            entity.Property(e => e.Slot).HasMaxLength(128).IsRequired();
            entity.Property(e => e.AccessTokenHash).HasMaxLength(64).IsRequired();
            entity.Property(e => e.RaiderId).HasMaxLength(128).IsRequired();
            entity.Property(e => e.LegacyRaidId).HasMaxLength(128);
            entity.Property(e => e.LegacyPlayerId).HasMaxLength(128);
            entity.Property(e => e.ProviderIssuer).HasMaxLength(512);
            entity.Property(e => e.ProviderSubjectHash).HasMaxLength(64);
            entity.HasIndex(e => e.Slot).IsUnique();
            entity.HasIndex(e => e.AccessTokenHash).IsUnique();
            entity.HasIndex(e => e.RaiderId).IsUnique();
            entity.Property(e => e.ProviderIdentityHash).HasMaxLength(64);
            entity.HasIndex(e => e.ProviderIdentityHash)
                .IsUnique()
                .HasFilter("[ProviderIdentityHash] IS NOT NULL");
            entity.Property(e => e.RowVersion).IsRowVersion();
        });
        modelBuilder.Entity<RaiderStateEntity>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).ValueGeneratedOnAdd();
            entity.Property(e => e.StateType).HasMaxLength(512);
            entity.Property(e => e.StateTypeHash).HasMaxLength(64).IsRequired();
            entity.Property(e => e.RaiderId).HasMaxLength(128);
            entity.Property(e => e.Slot).HasMaxLength(128);
            entity.Property(e => e.CurrentRaidId).HasMaxLength(128);
            entity.Property(e => e.StateJson).HasColumnType("nvarchar(max)").IsRequired();
            entity.HasIndex(e => new { e.StateTypeHash, e.RaiderId }).IsUnique();
            entity.HasIndex(e => e.Slot);
            entity.Property(e => e.RowVersion).IsRowVersion();
        });
        modelBuilder.Entity<InventoryStateEntity>(entity =>
        {
            entity.HasKey(e => e.RaiderId);
            entity.Property(e => e.RaiderId).HasMaxLength(128);
            entity.Property(e => e.StateJson).HasColumnType("nvarchar(max)").IsRequired();
            entity.Property(e => e.RowVersion).IsRowVersion();
        });
        modelBuilder.Entity<BalanceStateEntity>(entity =>
        {
            entity.HasKey(e => e.RaiderId);
            entity.Property(e => e.RaiderId).HasMaxLength(128);
            entity.ToTable(table => table.HasCheckConstraint(
                "CK_BalanceState_NonNegative",
                "[Coins] >= 0 AND [FreeSignal] >= 0 AND [BankedSignal] >= 0"));
            entity.Property(e => e.RowVersion).IsRowVersion();
        });
        modelBuilder.Entity<RequestReceiptEntity>(entity =>
        {
            entity.HasKey(e => new { e.AccountId, e.RequestKind, e.RequestId });
            entity.Property(e => e.AccountId).HasMaxLength(128);
            entity.Property(e => e.RequestKind).HasMaxLength(128);
            entity.Property(e => e.RequestId).HasMaxLength(128);
            entity.Property(e => e.ResultJson).HasColumnType("nvarchar(max)").IsRequired();
            entity.Property(e => e.RowVersion).IsRowVersion();
        });
        modelBuilder.Entity<SharedStockStateEntity>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).ValueGeneratedOnAdd();
            entity.Property(e => e.StockType).HasMaxLength(512);
            entity.Property(e => e.KeyType).HasMaxLength(512);
            entity.Property(e => e.KeyJson).HasMaxLength(512);
            entity.Property(e => e.KeyHash).HasMaxLength(64).IsRequired();
            entity.Property(e => e.IsolationNamespace).HasMaxLength(128);
            entity.Property(e => e.StateJson).HasColumnType("nvarchar(max)").IsRequired();
            entity.HasIndex(e => e.KeyHash).IsUnique();
            entity.Property(e => e.RowVersion).IsRowVersion();
        });
        modelBuilder.Entity<SessionTicketEntity>(entity =>
        {
            entity.HasKey(e => e.Key);
            entity.Property(e => e.Key).HasMaxLength(128);
            entity.Property(e => e.AccountId).HasMaxLength(128);
            entity.Property(e => e.SessionId).HasMaxLength(128);
            entity.Property(e => e.Ticket).IsRequired();
            entity.HasIndex(e => e.AccountId);
            entity.HasIndex(e => new { e.AccountId, e.SessionId });
            entity.HasIndex(e => e.ExpiresAtUtc);
            entity.Property(e => e.RowVersion).IsRowVersion();
        });
        modelBuilder.Entity<ActiveRaidRecoveryEntity>(entity =>
        {
            entity.HasKey(e => e.RaiderId);
            entity.Property(e => e.RaiderId).HasMaxLength(128);
            entity.Property(e => e.RaidId).HasMaxLength(128).IsRequired();
            entity.Property(e => e.RecoveryToken).HasMaxLength(128).IsRequired();
            entity.Property(e => e.PreAdmissionRaiderStateType).HasMaxLength(512);
            entity.Property(e => e.PreAdmissionRaiderStateJson).HasColumnType("nvarchar(max)");
            entity.Property(e => e.PreAdmissionInventoryJson).HasColumnType("nvarchar(max)");
            entity.Property(e => e.PreAdmissionBalanceJson).HasColumnType("nvarchar(max)");
            entity.HasIndex(e => e.RecoveryToken).IsUnique();
            entity.Property(e => e.RowVersion).IsRowVersion();
        });
        modelBuilder.Entity<WorldCheckpointEntity>(entity =>
        {
            entity.HasKey(e => e.RaidId);
            entity.Property(e => e.RaidId).HasMaxLength(128);
            entity.Property(e => e.InviteHash).HasMaxLength(64);
            entity.Property(e => e.StateType).HasMaxLength(512).IsRequired();
            entity.Property(e => e.RulesVersion).HasMaxLength(128).IsRequired();
            entity.Property(e => e.BalanceExperimentArm).IsRequired();
            entity.Property(e => e.Danger).HasMaxLength(64).IsRequired();
            entity.Property(e => e.StateJson).HasColumnType("nvarchar(max)").IsRequired();
            entity.HasIndex(e => e.IsActive)
                .IsUnique()
                .HasFilter("[IsActive] = 1");
            entity.HasIndex(e => e.Revision);
            entity.Property(e => e.RowVersion).IsRowVersion();
        });
        modelBuilder.Entity<DomainTransactionEntity>(entity =>
        {
            entity.HasKey(e => e.TransactionId);
            entity.Property(e => e.TransactionId).HasMaxLength(256);
            entity.Property(e => e.AggregateType).HasMaxLength(128).IsRequired();
            entity.Property(e => e.AggregateId).HasMaxLength(256).IsRequired();
            entity.Property(e => e.OperationType).HasMaxLength(128).IsRequired();
            entity.Property(e => e.RulesVersion).HasMaxLength(128).IsRequired();
            entity.Property(e => e.Author).HasMaxLength(128).IsRequired();
            entity.HasIndex(e => new { e.AggregateType, e.AggregateId, e.CommittedAtUtc });
        });
        modelBuilder.Entity<DomainLedgerEntryEntity>(entity =>
        {
            entity.HasKey(e => e.EntryId);
            entity.Property(e => e.EntryId).HasMaxLength(256);
            entity.Property(e => e.RaiderId).HasMaxLength(128);
            entity.Property(e => e.AccountId).HasMaxLength(128);
            entity.Property(e => e.TransactionId).HasMaxLength(256).IsRequired();
            entity.Property(e => e.Kind).HasMaxLength(128).IsRequired();
            entity.Property(e => e.ItemInstanceId).HasMaxLength(256);
            entity.Property(e => e.Detail).HasColumnType("nvarchar(max)");
            entity.HasIndex(e => new { e.RaiderId, e.AtUtc });
            entity.HasIndex(e => e.TransactionId);
            entity.HasIndex(e => e.ItemInstanceId)
                .HasFilter("[ItemInstanceId] IS NOT NULL");
            entity.HasOne<DomainTransactionEntity>()
                .WithMany()
                .HasForeignKey(e => e.TransactionId)
                .OnDelete(DeleteBehavior.Restrict);
        });
        modelBuilder.Entity<RaidSettlementReceiptEntity>(entity =>
        {
            entity.HasKey(e => e.SettlementId);
            entity.Property(e => e.SettlementId).HasMaxLength(256);
            entity.Property(e => e.RaidId).HasMaxLength(128).IsRequired();
            entity.Property(e => e.RaiderId).HasMaxLength(128).IsRequired();
            entity.HasIndex(e => new { e.RaidId, e.RaiderId }).IsUnique();
            entity.Property(e => e.RowVersion).IsRowVersion();
        });
        modelBuilder.Entity<PrivateEventCursorEntity>(entity =>
        {
            entity.HasKey(e => e.AccountId);
            entity.Property(e => e.AccountId).HasMaxLength(128);
            entity.Property(e => e.RaiderId).HasMaxLength(128).IsRequired();
            entity.HasIndex(e => e.RaiderId).IsUnique();
            entity.Property(e => e.RowVersion).IsRowVersion();
            entity.HasOne<AccountStateEntity>()
                .WithMany()
                .HasForeignKey(e => e.AccountId)
                .OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<PrivateEventOutboxEntity>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Id).ValueGeneratedOnAdd();
            entity.Property(e => e.AccountId).HasMaxLength(128).IsRequired();
            entity.Property(e => e.SourceEventId).HasMaxLength(512).IsRequired();
            entity.Property(e => e.Payload).HasColumnType("varbinary(max)").IsRequired();
            entity.HasIndex(e => new { e.AccountId, e.Sequence }).IsUnique();
            entity.HasIndex(e => new { e.AccountId, e.SourceEventId }).IsUnique();
            entity.HasIndex(e => e.ExpiresAtUtc);
            entity.Property(e => e.RowVersion).IsRowVersion();
            entity.HasOne<AccountStateEntity>()
                .WithMany()
                .HasForeignKey(e => e.AccountId)
                .OnDelete(DeleteBehavior.Cascade);
        });
        modelBuilder.Entity<StoreMetadataEntity>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.SchemaVersion).HasMaxLength(128).IsRequired();
            entity.Property(e => e.RowVersion).IsRowVersion();
            entity.HasData(new StoreMetadataEntity
            {
                Id = 1,
                SchemaVersion = "s6-5-v1"
            });
        });
    }
}

public sealed class AccountStateEntity
{
    public string AccountId { get; set; } = string.Empty;
    public string Slot { get; set; } = string.Empty;
    public string AccessTokenHash { get; set; } = string.Empty;
    public string RaiderId { get; set; } = string.Empty;
    public string? LegacyRaidId { get; set; }
    public string? LegacyPlayerId { get; set; }
    public string? ProviderIssuer { get; set; }
    public string? ProviderSubjectHash { get; set; }
    public string? ProviderIdentityHash { get; set; }
    public DateTimeOffset? AgeConfirmedAt { get; set; }
    public DateTimeOffset? DeletedAt { get; set; }
    public long SessionGeneration { get; set; }
    public byte[] RowVersion { get; set; } = [];
}

public sealed class RaiderStateEntity
{
    public long Id { get; set; }
    public string StateType { get; set; } = string.Empty;
    public string StateTypeHash { get; set; } = string.Empty;
    public string RaiderId { get; set; } = string.Empty;
    public string Slot { get; set; } = string.Empty;
    public bool IsHome { get; set; }
    public string? CurrentRaidId { get; set; }
    public string StateJson { get; set; } = string.Empty;
    public byte[] RowVersion { get; set; } = [];
}

public sealed class InventoryStateEntity
{
    public string RaiderId { get; set; } = string.Empty;
    public string StateJson { get; set; } = string.Empty;
    public byte[] RowVersion { get; set; } = [];
}

public sealed class BalanceStateEntity
{
    public string RaiderId { get; set; } = string.Empty;
    public int Coins { get; set; }
    public int FreeSignal { get; set; }
    public int BankedSignal { get; set; }
    public int SignalMax { get; set; }
    public DateTimeOffset LastSignalRegenAt { get; set; }
    public byte[] RowVersion { get; set; } = [];
}

public sealed class RequestReceiptEntity
{
    public string AccountId { get; set; } = string.Empty;
    public string RequestKind { get; set; } = string.Empty;
    public string RequestId { get; set; } = string.Empty;
    public string ResultJson { get; set; } = string.Empty;
    public byte[] RowVersion { get; set; } = [];
}

public sealed class SharedStockStateEntity
{
    public long Id { get; set; }
    public string StockType { get; set; } = string.Empty;
    public string KeyType { get; set; } = string.Empty;
    public string KeyJson { get; set; } = string.Empty;
    public string KeyHash { get; set; } = string.Empty;
    public string? IsolationNamespace { get; set; }
    public string StateJson { get; set; } = string.Empty;
    public byte[] RowVersion { get; set; } = [];
}

public sealed class SessionTicketEntity
{
    public string Key { get; set; } = string.Empty;
    public string? AccountId { get; set; }
    public string? SessionId { get; set; }
    public byte[] Ticket { get; set; } = [];
    public DateTimeOffset CreatedAtUtc { get; set; }
    public DateTimeOffset LastSeenAtUtc { get; set; }
    public DateTimeOffset ExpiresAtUtc { get; set; }
    public byte[] RowVersion { get; set; } = [];
}

public sealed class ActiveRaidRecoveryEntity
{
    public string RaiderId { get; set; } = string.Empty;
    public string RaidId { get; set; } = string.Empty;
    public string RecoveryToken { get; set; } = string.Empty;
    public DateTimeOffset StartedAtUtc { get; set; }
    public bool DutyEnabled { get; set; } = true;
    public string? PreAdmissionRaiderStateType { get; set; }
    public string? PreAdmissionRaiderStateJson { get; set; }
    public string? PreAdmissionInventoryJson { get; set; }
    public string? PreAdmissionBalanceJson { get; set; }
    public byte[] RowVersion { get; set; } = [];
}

public sealed class WorldCheckpointEntity
{
    public string RaidId { get; set; } = string.Empty;
    public string? InviteHash { get; set; }
    public string StateType { get; set; } = string.Empty;
    public int Seed { get; set; }
    public DateTimeOffset StartedAtUtc { get; set; }
    public string RulesVersion { get; set; } = string.Empty;
    public int BalanceExperimentArm { get; set; }
    public bool UseTableBackedLoot { get; set; }
    public bool FastPacing { get; set; }
    public bool RiskReward { get; set; }
    public string Danger { get; set; } = string.Empty;
    public string StateJson { get; set; } = string.Empty;
    public int Revision { get; set; }
    public bool IsActive { get; set; }
    public byte[] RowVersion { get; set; } = [];
}

public sealed class DomainTransactionEntity
{
    public string TransactionId { get; set; } = string.Empty;
    public string AggregateType { get; set; } = string.Empty;
    public string AggregateId { get; set; } = string.Empty;
    public string OperationType { get; set; } = string.Empty;
    public string RulesVersion { get; set; } = string.Empty;
    public string Author { get; set; } = string.Empty;
    public DateTimeOffset CommittedAtUtc { get; set; }
}

public sealed class DomainLedgerEntryEntity
{
    public string EntryId { get; set; } = string.Empty;
    public string? RaiderId { get; set; }
    public string? AccountId { get; set; }
    public string TransactionId { get; set; } = string.Empty;
    public string Kind { get; set; } = string.Empty;
    public DateTimeOffset AtUtc { get; set; }
    public int CoinDelta { get; set; }
    public int FreeSignalDelta { get; set; }
    public int BankedSignalDelta { get; set; }
    public string? ItemInstanceId { get; set; }
    public string? Detail { get; set; }
}

public sealed class RaidSettlementReceiptEntity
{
    public string SettlementId { get; set; } = string.Empty;
    public string RaidId { get; set; } = string.Empty;
    public string RaiderId { get; set; } = string.Empty;
    public DateTimeOffset SettledAtUtc { get; set; }
    public byte[] RowVersion { get; set; } = [];
}

public sealed class PrivateEventCursorEntity
{
    public string AccountId { get; set; } = string.Empty;
    public string RaiderId { get; set; } = string.Empty;
    public long LastSequence { get; set; }
    public long RetentionFloorSequence { get; set; }
    public DateTimeOffset? LastPrunedAtUtc { get; set; }
    public byte[] RowVersion { get; set; } = [];
}

public sealed class PrivateEventOutboxEntity
{
    public long Id { get; set; }
    public string AccountId { get; set; } = string.Empty;
    public long Sequence { get; set; }
    public string SourceEventId { get; set; } = string.Empty;
    public DateTimeOffset OccurredAtUtc { get; set; }
    public DateTimeOffset ExpiresAtUtc { get; set; }
    public byte[] Payload { get; set; } = [];
    public byte[] RowVersion { get; set; } = [];
}

public sealed class StoreMetadataEntity
{
    public int Id { get; set; }
    public string SchemaVersion { get; set; } = string.Empty;
    public byte[] RowVersion { get; set; } = [];
}

public sealed class AfkDbContextFactory : IDesignTimeDbContextFactory<AfkDbContext>
{
    public AfkDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("AFK_SQL_MIGRATION_CONNECTION")
            ?? "Server=(localdb)\\mssqllocaldb;Database=afk_raiders_migrations;Trusted_Connection=True;TrustServerCertificate=true;";
        var options = new DbContextOptionsBuilder<AfkDbContext>()
            .UseSqlServer(connectionString, sql => sql.UseCompatibilityLevel(160))
            .Options;
        return new AfkDbContext(options);
    }
}
