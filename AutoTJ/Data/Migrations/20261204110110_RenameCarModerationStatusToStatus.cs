using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AutoTJ.Data.Migrations
{
    /// <inheritdoc />
    public partial class RenameCarModerationStatusToStatus : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "ModerationStatus",
                table: "Cars",
                newName: "Status");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "Status",
                table: "Cars",
                newName: "ModerationStatus");
        }
    }
}
