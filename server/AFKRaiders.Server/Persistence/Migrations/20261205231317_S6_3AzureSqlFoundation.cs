using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AFKRaiders.Server.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class S6_3AzureSqlFoundation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Accounts",
                columns: table => new
                {
                    AccountId = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    Slot = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    AccessTokenHash = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    RaiderId = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    LegacyRaidId = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true),
                    LegacyPlayerId = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true),
                    ProviderIssuer = table.Column<string>(type: "nvarchar(512)", maxLength: 512, nullable: true),
                    ProviderSubjectHash = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    ProviderIdentityHash = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true),
                    AgeConfirmedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    DeletedAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    SessionGeneration = table.Column<long>(type: "bigint", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Accounts", x => x.AccountId);
                });

            migrationBuilder.CreateTable(
                name: "ActiveRaidRecoveries",
                columns: table => new
                {
                    RaiderId = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    RaidId = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    RecoveryToken = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    StartedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    DutyEnabled = table.Column<bool>(type: "bit", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ActiveRaidRecoveries", x => x.RaiderId);
                });

            migrationBuilder.CreateTable(
                name: "BalanceStates",
                columns: table => new
                {
                    RaiderId = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    Coins = table.Column<int>(type: "int", nullable: false),
                    FreeSignal = table.Column<int>(type: "int", nullable: false),
                    BankedSignal = table.Column<int>(type: "int", nullable: false),
                    SignalMax = table.Column<int>(type: "int", nullable: false),
                    LastSignalRegenAt = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BalanceStates", x => x.RaiderId);
                    table.CheckConstraint("CK_BalanceState_NonNegative", "[Coins] >= 0 AND [FreeSignal] >= 0 AND [BankedSignal] >= 0");
                });

            migrationBuilder.CreateTable(
                name: "DataProtectionKeys",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    FriendlyName = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Xml = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_DataProtectionKeys", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "InventoryStates",
                columns: table => new
                {
                    RaiderId = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    StateJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_InventoryStates", x => x.RaiderId);
                });

            migrationBuilder.CreateTable(
                name: "RaiderStates",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    StateType = table.Column<string>(type: "nvarchar(512)", maxLength: 512, nullable: false),
                    StateTypeHash = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    RaiderId = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    Slot = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    IsHome = table.Column<bool>(type: "bit", nullable: false),
                    CurrentRaidId = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true),
                    StateJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RaiderStates", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "RequestReceipts",
                columns: table => new
                {
                    AccountId = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    RequestKind = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    RequestId = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    ResultJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RequestReceipts", x => new { x.AccountId, x.RequestKind, x.RequestId });
                });

            migrationBuilder.CreateTable(
                name: "SessionTickets",
                columns: table => new
                {
                    Key = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    AccountId = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true),
                    SessionId = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: true),
                    Ticket = table.Column<byte[]>(type: "varbinary(max)", nullable: false),
                    CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    LastSeenAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    ExpiresAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SessionTickets", x => x.Key);
                });

            migrationBuilder.CreateTable(
                name: "SharedStockStates",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    StockType = table.Column<string>(type: "nvarchar(512)", maxLength: 512, nullable: false),
                    KeyType = table.Column<string>(type: "nvarchar(512)", maxLength: 512, nullable: false),
                    KeyJson = table.Column<string>(type: "nvarchar(512)", maxLength: 512, nullable: false),
                    KeyHash = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                    StateJson = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_SharedStockStates", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "StoreMetadata",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SchemaVersion = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_StoreMetadata", x => x.Id);
                });

            migrationBuilder.InsertData(
                table: "StoreMetadata",
                columns: new[] { "Id", "SchemaVersion" },
                values: new object[] { 1, "s6-3-v1" });

            migrationBuilder.CreateIndex(
                name: "IX_Accounts_AccessTokenHash",
                table: "Accounts",
                column: "AccessTokenHash",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Accounts_ProviderIdentityHash",
                table: "Accounts",
                column: "ProviderIdentityHash",
                unique: true,
                filter: "[ProviderIdentityHash] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_Accounts_RaiderId",
                table: "Accounts",
                column: "RaiderId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Accounts_Slot",
                table: "Accounts",
                column: "Slot",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ActiveRaidRecoveries_RecoveryToken",
                table: "ActiveRaidRecoveries",
                column: "RecoveryToken",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_RaiderStates_Slot",
                table: "RaiderStates",
                column: "Slot");

            migrationBuilder.CreateIndex(
                name: "IX_RaiderStates_StateTypeHash_RaiderId",
                table: "RaiderStates",
                columns: new[] { "StateTypeHash", "RaiderId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_SessionTickets_AccountId",
                table: "SessionTickets",
                column: "AccountId");

            migrationBuilder.CreateIndex(
                name: "IX_SessionTickets_AccountId_SessionId",
                table: "SessionTickets",
                columns: new[] { "AccountId", "SessionId" });

            migrationBuilder.CreateIndex(
                name: "IX_SessionTickets_ExpiresAtUtc",
                table: "SessionTickets",
                column: "ExpiresAtUtc");

            migrationBuilder.CreateIndex(
                name: "IX_SharedStockStates_KeyHash",
                table: "SharedStockStates",
                column: "KeyHash",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Accounts");

            migrationBuilder.DropTable(
                name: "ActiveRaidRecoveries");

            migrationBuilder.DropTable(
                name: "BalanceStates");

            migrationBuilder.DropTable(
                name: "DataProtectionKeys");

            migrationBuilder.DropTable(
                name: "InventoryStates");

            migrationBuilder.DropTable(
                name: "RaiderStates");

            migrationBuilder.DropTable(
                name: "RequestReceipts");

            migrationBuilder.DropTable(
                name: "SessionTickets");

            migrationBuilder.DropTable(
                name: "SharedStockStates");

            migrationBuilder.DropTable(
                name: "StoreMetadata");
        }
    }
}
