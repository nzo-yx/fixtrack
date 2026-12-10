using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FixTrack.Migrations
{
    /// <inheritdoc />
    public partial class AddMaintenanceVerification : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "ConfirmedHazardLevel",
                table: "Reports",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "HazardLevelConfirmedAt",
                table: "Reports",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "HazardLevelConfirmedByUserId",
                table: "Reports",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "RecommendedHazardLevel",
                table: "Reports",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "VerificationFindings",
                table: "Reports",
                type: "nvarchar(2000)",
                maxLength: 2000,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "VerifiedAt",
                table: "Reports",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "VerifiedByUserId",
                table: "Reports",
                type: "nvarchar(max)",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ConfirmedHazardLevel",
                table: "Reports");

            migrationBuilder.DropColumn(
                name: "HazardLevelConfirmedAt",
                table: "Reports");

            migrationBuilder.DropColumn(
                name: "HazardLevelConfirmedByUserId",
                table: "Reports");

            migrationBuilder.DropColumn(
                name: "RecommendedHazardLevel",
                table: "Reports");

            migrationBuilder.DropColumn(
                name: "VerificationFindings",
                table: "Reports");

            migrationBuilder.DropColumn(
                name: "VerifiedAt",
                table: "Reports");

            migrationBuilder.DropColumn(
                name: "VerifiedByUserId",
                table: "Reports");
        }
    }
}
