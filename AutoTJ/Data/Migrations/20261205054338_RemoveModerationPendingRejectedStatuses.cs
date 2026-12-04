using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AutoTJ.Data.Migrations
{
    /// <inheritdoc />
    public partial class RemoveModerationPendingRejectedStatuses : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Статусы Pending/Rejected ушли вместе с модерацией: объявления теперь
            // публикуются автоматически, поэтому существующие записи с этими
            // значениями переводим в Published, чтобы не терять данные объявлений
            // и не ломать чтение столбца enum'ом, в котором этих значений больше нет.
            migrationBuilder.Sql(
                "UPDATE [Cars] SET [Status] = 'Published' WHERE [Status] IN ('Pending', 'Rejected');");

            migrationBuilder.AlterColumn<string>(
                name: "Status",
                table: "Cars",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "Published",
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldDefaultValue: "Pending");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "Status",
                table: "Cars",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "Pending",
                oldClrType: typeof(string),
                oldType: "nvarchar(max)",
                oldDefaultValue: "Published");
        }
    }
}
