using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using foglalas.Data;

#nullable disable

namespace foglalas.Migrations
{
    /// <summary>
    /// Elektromos autótöltés díja (<see cref="Models.Property.EvChargingPricePerKwh"/>) és a
    /// szálláshely-címkék JSON-je (<see cref="Models.Property.TagsJson"/>) a Properties táblán.
    /// </summary>
    [DbContext(typeof(AppDbContext))]
    [Migration("20261001090000_AddPropertyEvChargingAndTags")]
    public partial class AddPropertyEvChargingAndTags : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "EvChargingPricePerKwh",
                table: "Properties",
                type: "decimal(12,2)",
                precision: 12,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "TagsJson",
                table: "Properties",
                type: "nvarchar(max)",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "EvChargingPricePerKwh",
                table: "Properties");

            migrationBuilder.DropColumn(
                name: "TagsJson",
                table: "Properties");
        }
    }
}
