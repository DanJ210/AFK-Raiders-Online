using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AFKRaiders.Server.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class S6_4DurableLedgerAndCheckpoints : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "PreAdmissionBalanceJson",
                table: "ActiveRaidRecoveries",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PreAdmissionInventoryJson",
                table: "ActiveRaidRecoveries",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PreAdmissionRaiderStateJson",
                table: "ActiveRaidRecoveries",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PreAdmissionRaiderStateType",
                table: "ActiveRaidRecoveries",
                type: "nvarchar(512)",
                maxLength: 512,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "DomainTransactions",
                columns: table => new
                {
                    TransactionId = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    AggregateType = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    AggregateId = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    OperationType = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    RulesVersion = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    Author = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    CommittedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DomainTransactions", x => x.TransactionId);
                });

            migrationBuilder.CreateTable(
                name: "RaidSettlementReceipts",
                columns: table => new
                {
                    SettlementId = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    RaidId = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    RaiderId = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    SettledAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RaidSettlementReceipts", x => x.SettlementId);
                });

            migrationBuilder.CreateTable(
                name: "WorldCheckpoints",
                columns: table => new
                {
                    RaidId = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    InviteHash = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    StateType = table.Column<string>(type: "nvarchar(512)", maxLength: 512, nullable: false),
                    Seed = table.Column<int>(type: "int", nullable: false),
                    StartedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    RulesVersion = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    BalanceExperimentArm = table.Column<int>(type: "int", nullable: false),
                    UseTableBackedLoot = table.Column<bool>(type: "bit", nullable: false),
                    FastPacing = table.Column<bool>(type: "bit", nullable: false),
                    RiskReward = table.Column<bool>(type: "bit", nullable: false),
                    Danger = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    StateJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Revision = table.Column<int>(type: "int", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_WorldCheckpoints", x => x.RaidId);
                });

            migrationBuilder.CreateTable(
                name: "DomainLedgerEntries",
                columns: table => new
                {
                    EntryId = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    RaiderId = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true),
                    AccountId = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true),
                    TransactionId = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: false),
                    Kind = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    AtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    CoinDelta = table.Column<int>(type: "int", nullable: false),
                    FreeSignalDelta = table.Column<int>(type: "int", nullable: false),
                    BankedSignalDelta = table.Column<int>(type: "int", nullable: false),
                    ItemInstanceId = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    Detail = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DomainLedgerEntries", x => x.EntryId);
                    table.ForeignKey(
                        name: "FK_DomainLedgerEntries_DomainTransactions_TransactionId",
                        column: x => x.TransactionId,
                        principalTable: "DomainTransactions",
                        principalColumn: "TransactionId",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.UpdateData(
                table: "StoreMetadata",
                keyColumn: "Id",
                keyValue: 1,
                column: "SchemaVersion",
                value: "s6-4-v1");

            migrationBuilder.CreateIndex(
                name: "IX_DomainLedgerEntries_ItemInstanceId",
                table: "DomainLedgerEntries",
                column: "ItemInstanceId",
                filter: "[ItemInstanceId] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_DomainLedgerEntries_RaiderId_AtUtc",
                table: "DomainLedgerEntries",
                columns: new[] { "RaiderId", "AtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_DomainLedgerEntries_TransactionId",
                table: "DomainLedgerEntries",
                column: "TransactionId");

            migrationBuilder.CreateIndex(
                name: "IX_DomainTransactions_AggregateType_AggregateId_CommittedAtUtc",
                table: "DomainTransactions",
                columns: new[] { "AggregateType", "AggregateId", "CommittedAtUtc" });

            migrationBuilder.CreateIndex(
                name: "IX_RaidSettlementReceipts_RaidId_RaiderId",
                table: "RaidSettlementReceipts",
                columns: new[] { "RaidId", "RaiderId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_WorldCheckpoints_IsActive",
                table: "WorldCheckpoints",
                column: "IsActive",
                unique: true,
                filter: "[IsActive] = 1");

            migrationBuilder.CreateIndex(
                name: "IX_WorldCheckpoints_Revision",
                table: "WorldCheckpoints",
                column: "Revision");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "PreAdmissionBalanceJson",
                table: "ActiveRaidRecoveries");

            migrationBuilder.DropColumn(
                name: "PreAdmissionInventoryJson",
                table: "ActiveRaidRecoveries");

            migrationBuilder.DropColumn(
                name: "PreAdmissionRaiderStateJson",
                table: "ActiveRaidRecoveries");

            migrationBuilder.DropColumn(
                name: "PreAdmissionRaiderStateType",
                table: "ActiveRaidRecoveries");

            migrationBuilder.DropTable(
                name: "DomainLedgerEntries");

            migrationBuilder.DropTable(
                name: "RaidSettlementReceipts");

            migrationBuilder.DropTable(
                name: "WorldCheckpoints");

            migrationBuilder.DropTable(
                name: "DomainTransactions");

            migrationBuilder.UpdateData(
                table: "StoreMetadata",
                keyColumn: "Id",
                keyValue: 1,
                column: "SchemaVersion",
                value: "s6-3-v1");
        }
    }
}
