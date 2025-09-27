using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CharityMain.Migrations
{
    /// <inheritdoc />
    public partial class AddNGOEnhancedProfileFields : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Category",
                table: "Opportunities",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsUrgent",
                table: "Opportunities",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "CoverImagePath",
                table: "NGOs",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "FacebookUrl",
                table: "NGOs",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "FoundingYear",
                table: "NGOs",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "InstagramUrl",
                table: "NGOs",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "LinkedInUrl",
                table: "NGOs",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "TotalProjectsCompleted",
                table: "NGOs",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "TotalVolunteersServed",
                table: "NGOs",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "TwitterUrl",
                table: "NGOs",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Category",
                table: "Opportunities");

            migrationBuilder.DropColumn(
                name: "IsUrgent",
                table: "Opportunities");

            migrationBuilder.DropColumn(
                name: "CoverImagePath",
                table: "NGOs");

            migrationBuilder.DropColumn(
                name: "FacebookUrl",
                table: "NGOs");

            migrationBuilder.DropColumn(
                name: "FoundingYear",
                table: "NGOs");

            migrationBuilder.DropColumn(
                name: "InstagramUrl",
                table: "NGOs");

            migrationBuilder.DropColumn(
                name: "LinkedInUrl",
                table: "NGOs");

            migrationBuilder.DropColumn(
                name: "TotalProjectsCompleted",
                table: "NGOs");

            migrationBuilder.DropColumn(
                name: "TotalVolunteersServed",
                table: "NGOs");

            migrationBuilder.DropColumn(
                name: "TwitterUrl",
                table: "NGOs");
        }
    }
}
