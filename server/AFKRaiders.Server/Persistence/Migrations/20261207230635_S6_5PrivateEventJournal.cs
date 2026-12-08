using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AFKRaiders.Server.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class S6_5PrivateEventJournal : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "IsolationNamespace",
                table: "SharedStockStates",
                type: "nvarchar(128)",
                maxLength: 128,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "PrivateEventCursors",
                columns: table => new
                {
                    AccountId = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    RaiderId = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    LastSequence = table.Column<long>(type: "bigint", nullable: false),
                    RetentionFloorSequence = table.Column<long>(type: "bigint", nullable: false),
                    LastPrunedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PrivateEventCursors", x => x.AccountId);
                    table.ForeignKey(
                        name: "FK_PrivateEventCursors_Accounts_AccountId",
                        column: x => x.AccountId,
                        principalTable: "Accounts",
                        principalColumn: "AccountId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "PrivateEventOutbox",
                columns: table => new
                {
                    Id = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    AccountId = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                    Sequence = table.Column<long>(type: "bigint", nullable: false),
                    SourceEventId = table.Column<string>(type: "nvarchar(512)", maxLength: 512, nullable: false),
                    OccurredAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    ExpiresAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                    Payload = table.Column<byte[]>(type: "varbinary(max)", nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PrivateEventOutbox", x => x.Id);
                    table.ForeignKey(
                        name: "FK_PrivateEventOutbox_Accounts_AccountId",
                        column: x => x.AccountId,
                        principalTable: "Accounts",
                        principalColumn: "AccountId",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.Sql("""
                INSERT INTO [PrivateEventCursors]
                    ([AccountId], [RaiderId], [LastSequence], [RetentionFloorSequence], [LastPrunedAtUtc])
                SELECT [AccountId], [RaiderId], 0, 0, NULL
                FROM [Accounts];
                """);

            migrationBuilder.UpdateData(
                table: "StoreMetadata",
                keyColumn: "Id",
                keyValue: 1,
                column: "SchemaVersion",
                value: "s6-5-v1");

            migrationBuilder.CreateIndex(
                name: "IX_PrivateEventCursors_RaiderId",
                table: "PrivateEventCursors",
                column: "RaiderId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PrivateEventOutbox_AccountId_Sequence",
                table: "PrivateEventOutbox",
                columns: new[] { "AccountId", "Sequence" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PrivateEventOutbox_AccountId_SourceEventId",
                table: "PrivateEventOutbox",
                columns: new[] { "AccountId", "SourceEventId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PrivateEventOutbox_ExpiresAtUtc",
                table: "PrivateEventOutbox",
                column: "ExpiresAtUtc");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "PrivateEventCursors");

            migrationBuilder.DropTable(
                name: "PrivateEventOutbox");

            migrationBuilder.DropColumn(
                name: "IsolationNamespace",
                table: "SharedStockStates");

            migrationBuilder.UpdateData(
                table: "StoreMetadata",
                keyColumn: "Id",
                keyValue: 1,
                column: "SchemaVersion",
                value: "s6-4-v1");
        }
    }
}
