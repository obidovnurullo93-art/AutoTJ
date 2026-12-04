using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AutoTJ.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddCarModerationStatus : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ModerationStatus",
                table: "Cars",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "Pending");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ModerationStatus",
                table: "Cars");
        }
    }
}
