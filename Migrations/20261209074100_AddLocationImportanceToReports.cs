using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FixTrack.Migrations
{
    /// <inheritdoc />
    public partial class AddLocationImportanceToReports : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "LocationImportance",
                table: "Reports",
                type: "int",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "LocationImportance",
                table: "Reports");
        }
    }
}
