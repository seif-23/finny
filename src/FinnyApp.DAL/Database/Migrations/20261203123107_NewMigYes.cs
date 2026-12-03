using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FinnyApp.DAL.Database.Migrations
{
    /// <inheritdoc />
    public partial class NewMigYes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "RewardAmount",
                table: "TaskTable",
                newName: "FinAmount");

            migrationBuilder.RenameColumn(
                name: "TaskAmountToFinish",
                table: "GoalTable",
                newName: "FinTarget");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "FinAmount",
                table: "TaskTable",
                newName: "RewardAmount");

            migrationBuilder.RenameColumn(
                name: "FinTarget",
                table: "GoalTable",
                newName: "TaskAmountToFinish");
        }
    }
}
