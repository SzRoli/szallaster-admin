using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace foglalas.Migrations
{
    /// <inheritdoc />
    public partial class PerAccommodationRulesAndRoomPricing : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "PriceDeltaPerNight",
                table: "RoomOffers");

            migrationBuilder.AddColumn<int>(
                name: "BathroomCount",
                table: "Apartments",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "BedroomCount",
                table: "Apartments",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "HouseRules",
                table: "Apartments",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "LivingRoomCount",
                table: "Apartments",
                type: "int",
                nullable: false,
                defaultValue: 0);

            // A korábbi globális házirendet megőrizzük az adott partner meglévő szállásain.
            migrationBuilder.Sql("UPDATE a SET HouseRules = p.HouseRules FROM Apartments a INNER JOIN Partners p ON p.Id = a.PartnerId WHERE a.HouseRules IS NULL AND p.HouseRules IS NOT NULL");

            migrationBuilder.DropColumn(
                name: "HouseRules",
                table: "Partners");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "BathroomCount",
                table: "Apartments");

            migrationBuilder.DropColumn(
                name: "BedroomCount",
                table: "Apartments");

            migrationBuilder.DropColumn(
                name: "HouseRules",
                table: "Apartments");

            migrationBuilder.DropColumn(
                name: "LivingRoomCount",
                table: "Apartments");

            migrationBuilder.AddColumn<decimal>(
                name: "PriceDeltaPerNight",
                table: "RoomOffers",
                type: "decimal(12,2)",
                precision: 12,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<string>(
                name: "HouseRules",
                table: "Partners",
                type: "nvarchar(max)",
                nullable: true);
        }
    }
}
