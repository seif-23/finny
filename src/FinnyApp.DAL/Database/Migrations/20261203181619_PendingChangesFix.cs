using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FinnyApp.DAL.Migrations
{
    /// <inheritdoc />
    public partial class PendingChangesFix : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_HoldingTable_ChildID",
                table: "HoldingTable");

            migrationBuilder.DropIndex(
                name: "IX_ChildGoalProgressTable_ChildID",
                table: "ChildGoalProgressTable");

            migrationBuilder.AddColumn<int>(
                name: "ChildID",
                table: "GoalTable",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "CurrentStreak",
                table: "ChildTable",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "ExperiencePoints",
                table: "ChildTable",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<DateTime>(
                name: "LastApprovedAt",
                table: "ChildTable",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Level",
                table: "ChildTable",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateTable(
                name: "AssetPriceHistoryTable",
                columns: table => new
                {
                    ID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    AssetID = table.Column<int>(type: "int", nullable: false),
                    Price = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    RecordedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AssetPriceHistoryTable", x => x.ID);
                    table.ForeignKey(
                        name: "FK_AssetPriceHistoryTable_AssetTable_AssetID",
                        column: x => x.AssetID,
                        principalTable: "AssetTable",
                        principalColumn: "ID",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ChildBadgeTable",
                columns: table => new
                {
                    ID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ChildID = table.Column<int>(type: "int", nullable: false),
                    Code = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: false),
                    AwardedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ChildBadgeTable", x => x.ID);
                    table.ForeignKey(
                        name: "FK_ChildBadgeTable_ChildTable_ChildID",
                        column: x => x.ChildID,
                        principalTable: "ChildTable",
                        principalColumn: "ID",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_HoldingTable_ChildID_AssetID",
                table: "HoldingTable",
                columns: new[] { "ChildID", "AssetID" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_GoalTable_ChildID",
                table: "GoalTable",
                column: "ChildID");

            migrationBuilder.CreateIndex(
                name: "IX_ChildGoalProgressTable_ChildID_GoalID",
                table: "ChildGoalProgressTable",
                columns: new[] { "ChildID", "GoalID" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AssetPriceHistoryTable_AssetID_RecordedAt",
                table: "AssetPriceHistoryTable",
                columns: new[] { "AssetID", "RecordedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_ChildBadgeTable_ChildID_Code",
                table: "ChildBadgeTable",
                columns: new[] { "ChildID", "Code" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_GoalTable_ChildTable_ChildID",
                table: "GoalTable",
                column: "ChildID",
                principalTable: "ChildTable",
                principalColumn: "ID");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_GoalTable_ChildTable_ChildID",
                table: "GoalTable");

            migrationBuilder.DropTable(
                name: "AssetPriceHistoryTable");

            migrationBuilder.DropTable(
                name: "ChildBadgeTable");

            migrationBuilder.DropIndex(
                name: "IX_HoldingTable_ChildID_AssetID",
                table: "HoldingTable");

            migrationBuilder.DropIndex(
                name: "IX_GoalTable_ChildID",
                table: "GoalTable");

            migrationBuilder.DropIndex(
                name: "IX_ChildGoalProgressTable_ChildID_GoalID",
                table: "ChildGoalProgressTable");

            migrationBuilder.DropColumn(
                name: "ChildID",
                table: "GoalTable");

            migrationBuilder.DropColumn(
                name: "CurrentStreak",
                table: "ChildTable");

            migrationBuilder.DropColumn(
                name: "ExperiencePoints",
                table: "ChildTable");

            migrationBuilder.DropColumn(
                name: "LastApprovedAt",
                table: "ChildTable");

            migrationBuilder.DropColumn(
                name: "Level",
                table: "ChildTable");

            migrationBuilder.CreateIndex(
                name: "IX_HoldingTable_ChildID",
                table: "HoldingTable",
                column: "ChildID");

            migrationBuilder.CreateIndex(
                name: "IX_ChildGoalProgressTable_ChildID",
                table: "ChildGoalProgressTable",
                column: "ChildID");
        }
    }
}
