using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FixTrack.Migrations
{
    /// <inheritdoc />
    public partial class AddRepairCompletionReview : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "CompletionNotes",
                table: "Reports",
                type: "nvarchar(2000)",
                maxLength: 2000,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "CompletionSubmittedAt",
                table: "Reports",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CompletionSubmittedByUserId",
                table: "Reports",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ResolutionReviewNotes",
                table: "Reports",
                type: "nvarchar(2000)",
                maxLength: 2000,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "ResolutionReviewedAt",
                table: "Reports",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ResolutionReviewedByUserId",
                table: "Reports",
                type: "nvarchar(max)",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CompletionNotes",
                table: "Reports");

            migrationBuilder.DropColumn(
                name: "CompletionSubmittedAt",
                table: "Reports");

            migrationBuilder.DropColumn(
                name: "CompletionSubmittedByUserId",
                table: "Reports");

            migrationBuilder.DropColumn(
                name: "ResolutionReviewNotes",
                table: "Reports");

            migrationBuilder.DropColumn(
                name: "ResolutionReviewedAt",
                table: "Reports");

            migrationBuilder.DropColumn(
                name: "ResolutionReviewedByUserId",
                table: "Reports");
        }
    }
}
