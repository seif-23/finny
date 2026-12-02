using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FinnyApp.DAL.Migrations
{
    /// <inheritdoc />
    public partial class AddUniqueTaskAssignmentIndex : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_ChildTaskProgressTable_TaskID",
                table: "ChildTaskProgressTable");

            migrationBuilder.CreateIndex(
                name: "IX_ChildTaskProgressTable_TaskID_ChildID",
                table: "ChildTaskProgressTable",
                columns: new[] { "TaskID", "ChildID" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_ChildTaskProgressTable_TaskID_ChildID",
                table: "ChildTaskProgressTable");

            migrationBuilder.CreateIndex(
                name: "IX_ChildTaskProgressTable_TaskID",
                table: "ChildTaskProgressTable",
                column: "TaskID");
        }
    }
}
