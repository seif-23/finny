using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FinnyApp.DAL.Migrations
{
    /// <inheritdoc />
    public partial class AssignedTasksBackend : Migration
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
                    Price = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    RiskLevel = table.Column<decimal>(type: "decimal(18,2)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AssetTable", x => x.ID);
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
                name: "HoldingTable",
                columns: table => new
                {
                    ID = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ChildID = table.Column<int>(type: "int", nullable: false),
                    AssetID = table.Column<int>(type: "int", nullable: false),
                    Quantity = table.Column<decimal>(type: "decimal(18,2)", nullable: false),
                    AverageCost = table.Column<decimal>(type: "decimal(18,2)", nullable: false)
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

            migrationBuilder.CreateIndex(
                name: "IX_HoldingTable_AssetID",
                table: "HoldingTable",
                column: "AssetID");

            migrationBuilder.CreateIndex(
                name: "IX_HoldingTable_ChildID",
                table: "HoldingTable",
                column: "ChildID");

            migrationBuilder.CreateIndex(
                name: "IX_JarTable_ChildID",
                table: "JarTable",
                column: "ChildID");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "HoldingTable");

            migrationBuilder.DropTable(
                name: "JarTable");

            migrationBuilder.DropTable(
                name: "AssetTable");
        }
    }
}
