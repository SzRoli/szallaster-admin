using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace foglalas.Migrations
{
    /// <inheritdoc />
    public partial class ApartmentLayoutAndAutomaticCapacity : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "MaxGuestsOverride",
                table: "Apartments");

            migrationBuilder.AddColumn<string>(
                name: "LayoutDescription",
                table: "Apartments",
                type: "nvarchar(max)",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "LayoutDescription",
                table: "Apartments");

            migrationBuilder.AddColumn<int>(
                name: "MaxGuestsOverride",
                table: "Apartments",
                type: "int",
                nullable: true);
        }
    }
}
