using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace foglalas.Migrations
{
    /// <inheritdoc />
    public partial class MoveGapFillToRatePlan : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AllowGapFill",
                table: "AvailabilityRules");

            migrationBuilder.AddColumn<bool>(
                name: "AllowGapFill",
                table: "RatePlans",
                type: "bit",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AllowGapFill",
                table: "RatePlans");

            migrationBuilder.AddColumn<bool>(
                name: "AllowGapFill",
                table: "AvailabilityRules",
                type: "bit",
                nullable: false,
                defaultValue: false);
        }
    }
}
