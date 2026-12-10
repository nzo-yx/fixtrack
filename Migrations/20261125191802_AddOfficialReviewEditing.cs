using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FixTrack.Migrations
{
    /// <inheritdoc />
    public partial class AddOfficialReviewEditing : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "OfficialReviewEditedAt",
                table: "Reports",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "OfficialReviewEditedByUserId",
                table: "Reports",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "OfficialReviewNotes",
                table: "Reports",
                type: "nvarchar(2000)",
                maxLength: 2000,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "OfficialReviewEditedAt",
                table: "Reports");

            migrationBuilder.DropColumn(
                name: "OfficialReviewEditedByUserId",
                table: "Reports");

            migrationBuilder.DropColumn(
                name: "OfficialReviewNotes",
                table: "Reports");
        }
    }
}
