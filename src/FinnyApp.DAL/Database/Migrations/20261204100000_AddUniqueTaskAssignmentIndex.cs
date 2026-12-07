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
            // A task can be assigned to several children, but only once per child.
            // This fails if ChildTaskProgressTable already holds duplicate (TaskID, ChildID) rows.
            // Check first with:
            //   SELECT TaskID, ChildID, COUNT(*) FROM ChildTaskProgressTable GROUP BY TaskID, ChildID HAVING COUNT(*) > 1;
            // and clean those rows by hand - they are deliberately not deleted automatically.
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
