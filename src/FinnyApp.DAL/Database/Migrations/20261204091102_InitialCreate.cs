using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FinnyApp.DAL.Database.Migrations
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AssetTable",
                columns: table => new
                {
                    ID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Symbol = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Price = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    RiskLevel = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AssetTable", x => x.ID);
                });

            migrationBuilder.CreateTable(
                name: "ParentTable",
                columns: table => new
                {
                    ID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Email = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Password = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ParentTable", x => x.ID);
                });

            migrationBuilder.CreateTable(
                name: "AssetPriceHistoryTable",
                columns: table => new
                {
                    ID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    AssetID = table.Column<int>(type: "int", nullable: false),
                    Price = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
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
                name: "ChildTable",
                columns: table => new
                {
                    ID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ParentID = table.Column<int>(type: "int", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    PIN = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                    Finnies = table.Column<int>(type: "int", nullable: false, defaultValue: 0),
                    ExperiencePoints = table.Column<int>(type: "int", nullable: false),
                    Level = table.Column<int>(type: "int", nullable: false),
                    CurrentStreak = table.Column<int>(type: "int", nullable: false),
                    LastApprovedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ChildTable", x => x.ID);
                    table.ForeignKey(
                        name: "FK_ChildTable_ParentTable_ParentID",
                        column: x => x.ParentID,
                        principalTable: "ParentTable",
                        principalColumn: "ID",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "RewardTable",
                columns: table => new
                {
                    ID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ParentID = table.Column<int>(type: "int", nullable: false),
                    Title = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    FinniesCost = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RewardTable", x => x.ID);
                    table.ForeignKey(
                        name: "FK_RewardTable_ParentTable_ParentID",
                        column: x => x.ParentID,
                        principalTable: "ParentTable",
                        principalColumn: "ID",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "TaskTable",
                columns: table => new
                {
                    ID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ParentID = table.Column<int>(type: "int", nullable: false),
                    Title = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Description = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    RewardAmount = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TaskTable", x => x.ID);
                    table.ForeignKey(
                        name: "FK_TaskTable_ParentTable_ParentID",
                        column: x => x.ParentID,
                        principalTable: "ParentTable",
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

            migrationBuilder.CreateTable(
                name: "GoalTable",
                columns: table => new
                {
                    ID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ParentID = table.Column<int>(type: "int", nullable: false),
                    ChildID = table.Column<int>(type: "int", nullable: true),
                    Title = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    TaskAmountToFinish = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_GoalTable", x => x.ID);
                    table.ForeignKey(
                        name: "FK_GoalTable_ChildTable_ChildID",
                        column: x => x.ChildID,
                        principalTable: "ChildTable",
                        principalColumn: "ID");
                    table.ForeignKey(
                        name: "FK_GoalTable_ParentTable_ParentID",
                        column: x => x.ParentID,
                        principalTable: "ParentTable",
                        principalColumn: "ID",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "HoldingTable",
                columns: table => new
                {
                    ID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ChildID = table.Column<int>(type: "int", nullable: false),
                    AssetID = table.Column<int>(type: "int", nullable: false),
                    Quantity = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    AverageCost = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HoldingTable", x => x.ID);
                    table.ForeignKey(
                        name: "FK_HoldingTable_AssetTable_AssetID",
                        column: x => x.AssetID,
                        principalTable: "AssetTable",
                        principalColumn: "ID",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_HoldingTable_ChildTable_ChildID",
                        column: x => x.ChildID,
                        principalTable: "ChildTable",
                        principalColumn: "ID",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "JarTable",
                columns: table => new
                {
                    ID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ChildID = table.Column<int>(type: "int", nullable: false),
                    Type = table.Column<int>(type: "int", nullable: false),
                    Balance = table.Column<int>(type: "int", nullable: false),
                    Percentage = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_JarTable", x => x.ID);
                    table.ForeignKey(
                        name: "FK_JarTable_ChildTable_ChildID",
                        column: x => x.ChildID,
                        principalTable: "ChildTable",
                        principalColumn: "ID",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ChildRewardSelectionTable",
                columns: table => new
                {
                    ID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ChildID = table.Column<int>(type: "int", nullable: false),
                    RewardID = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ChildRewardSelectionTable", x => x.ID);
                    table.ForeignKey(
                        name: "FK_ChildRewardSelectionTable_ChildTable_ChildID",
                        column: x => x.ChildID,
                        principalTable: "ChildTable",
                        principalColumn: "ID",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ChildRewardSelectionTable_RewardTable_RewardID",
                        column: x => x.RewardID,
                        principalTable: "RewardTable",
                        principalColumn: "ID",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "ChildTaskProgressTable",
                columns: table => new
                {
                    ID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TaskID = table.Column<int>(type: "int", nullable: false),
                    ChildID = table.Column<int>(type: "int", nullable: false),
                    Status = table.Column<int>(type: "int", nullable: false),
                    CompletedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                    ReviewedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ChildTaskProgressTable", x => x.ID);
                    table.ForeignKey(
                        name: "FK_ChildTaskProgressTable_ChildTable_ChildID",
                        column: x => x.ChildID,
                        principalTable: "ChildTable",
                        principalColumn: "ID",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ChildTaskProgressTable_TaskTable_TaskID",
                        column: x => x.TaskID,
                        principalTable: "TaskTable",
                        principalColumn: "ID",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "FinniesTransactionTable",
                columns: table => new
                {
                    ID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ChildID = table.Column<int>(type: "int", nullable: false),
                    TaskID = table.Column<int>(type: "int", nullable: true),
                    Amount = table.Column<int>(type: "int", nullable: false),
                    Description = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_FinniesTransactionTable", x => x.ID);
                    table.ForeignKey(
                        name: "FK_FinniesTransactionTable_ChildTable_ChildID",
                        column: x => x.ChildID,
                        principalTable: "ChildTable",
                        principalColumn: "ID",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_FinniesTransactionTable_TaskTable_TaskID",
                        column: x => x.TaskID,
                        principalTable: "TaskTable",
                        principalColumn: "ID");
                });

            migrationBuilder.CreateTable(
                name: "ChildGoalProgressTable",
                columns: table => new
                {
                    ID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ChildID = table.Column<int>(type: "int", nullable: false),
                    GoalID = table.Column<int>(type: "int", nullable: false),
                    TasksProgress = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ChildGoalProgressTable", x => x.ID);
                    table.ForeignKey(
                        name: "FK_ChildGoalProgressTable_ChildTable_ChildID",
                        column: x => x.ChildID,
                        principalTable: "ChildTable",
                        principalColumn: "ID",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ChildGoalProgressTable_GoalTable_GoalID",
                        column: x => x.GoalID,
                        principalTable: "GoalTable",
                        principalColumn: "ID",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AssetPriceHistoryTable_AssetID_RecordedAt",
                table: "AssetPriceHistoryTable",
                columns: new[] { "AssetID", "RecordedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_ChildBadgeTable_ChildID_Code",
                table: "ChildBadgeTable",
                columns: new[] { "ChildID", "Code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ChildGoalProgressTable_ChildID_GoalID",
                table: "ChildGoalProgressTable",
                columns: new[] { "ChildID", "GoalID" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ChildGoalProgressTable_GoalID",
                table: "ChildGoalProgressTable",
                column: "GoalID");

            migrationBuilder.CreateIndex(
                name: "IX_ChildRewardSelectionTable_ChildID",
                table: "ChildRewardSelectionTable",
                column: "ChildID");

            migrationBuilder.CreateIndex(
                name: "IX_ChildRewardSelectionTable_RewardID",
                table: "ChildRewardSelectionTable",
                column: "RewardID");

            migrationBuilder.CreateIndex(
                name: "IX_ChildTable_ParentID",
                table: "ChildTable",
                column: "ParentID");

            migrationBuilder.CreateIndex(
                name: "IX_ChildTaskProgressTable_ChildID",
                table: "ChildTaskProgressTable",
                column: "ChildID");

            migrationBuilder.CreateIndex(
                name: "IX_ChildTaskProgressTable_TaskID",
                table: "ChildTaskProgressTable",
                column: "TaskID");

            migrationBuilder.CreateIndex(
                name: "IX_FinniesTransactionTable_ChildID",
                table: "FinniesTransactionTable",
                column: "ChildID");

            migrationBuilder.CreateIndex(
                name: "IX_FinniesTransactionTable_TaskID",
                table: "FinniesTransactionTable",
                column: "TaskID");

            migrationBuilder.CreateIndex(
                name: "IX_GoalTable_ChildID",
                table: "GoalTable",
                column: "ChildID");

            migrationBuilder.CreateIndex(
                name: "IX_GoalTable_ParentID",
                table: "GoalTable",
                column: "ParentID");

            migrationBuilder.CreateIndex(
                name: "IX_HoldingTable_AssetID",
                table: "HoldingTable",
                column: "AssetID");

            migrationBuilder.CreateIndex(
                name: "IX_HoldingTable_ChildID_AssetID",
                table: "HoldingTable",
                columns: new[] { "ChildID", "AssetID" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_JarTable_ChildID_Type",
                table: "JarTable",
                columns: new[] { "ChildID", "Type" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_ParentTable_Email",
                table: "ParentTable",
                column: "Email",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_RewardTable_ParentID",
                table: "RewardTable",
                column: "ParentID");

            migrationBuilder.CreateIndex(
                name: "IX_TaskTable_ParentID",
                table: "TaskTable",
                column: "ParentID");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AssetPriceHistoryTable");

            migrationBuilder.DropTable(
                name: "ChildBadgeTable");

            migrationBuilder.DropTable(
                name: "ChildGoalProgressTable");

            migrationBuilder.DropTable(
                name: "ChildRewardSelectionTable");

            migrationBuilder.DropTable(
                name: "ChildTaskProgressTable");

            migrationBuilder.DropTable(
                name: "FinniesTransactionTable");

            migrationBuilder.DropTable(
                name: "HoldingTable");

            migrationBuilder.DropTable(
                name: "JarTable");

            migrationBuilder.DropTable(
                name: "GoalTable");

            migrationBuilder.DropTable(
                name: "RewardTable");

            migrationBuilder.DropTable(
                name: "TaskTable");

            migrationBuilder.DropTable(
                name: "AssetTable");

            migrationBuilder.DropTable(
                name: "ChildTable");

            migrationBuilder.DropTable(
                name: "ParentTable");
        }
    }
}
