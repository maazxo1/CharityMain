using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CharityMain.Migrations
{
    /// <inheritdoc />
    public partial class AddMissingNGOColumns : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ApprovedAt",
                table: "NGOs");

            migrationBuilder.DropColumn(
                name: "ApprovedBy",
                table: "NGOs");

            migrationBuilder.DropColumn(
                name: "RejectedAt",
                table: "NGOs");

            migrationBuilder.DropColumn(
                name: "RejectedBy",
                table: "NGOs");

            migrationBuilder.DropColumn(
                name: "RejectionReason",
                table: "NGOs");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "ApprovedAt",
                table: "NGOs",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ApprovedBy",
                table: "NGOs",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "RejectedAt",
                table: "NGOs",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "RejectedBy",
                table: "NGOs",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "RejectionReason",
                table: "NGOs",
                type: "nvarchar(max)",
                nullable: true);
        }
    }
}
