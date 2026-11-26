using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace foglalas.Migrations
{
    /// <inheritdoc />
    public partial class RatePlanDateRangeOccupancyAndDayFlags : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // A meglévő szabályok tartalma (elnevezés, ár) egy korábbi művelet miatt már
            // üresre/nullázva állt, mielőtt ez a migráció elkészült volna — nincs mit átmenteni
            // belőlük, és az új, létszám szerinti ártábla modellje amúgy sem vezethető le
            // egyértelműen a régi, létszámtól független éjszakai árból (az a fogalom korábban
            // nem is létezett). A maradék (üres) sorokat ezért töröljük — a partnerek az új
            // felületen veszik fel újra a szabályaikat.
            migrationBuilder.Sql("DELETE FROM RatePlans;");

            migrationBuilder.DropColumn(name: "AllYear", table: "RatePlans");
            migrationBuilder.DropColumn(name: "FridayPrice", table: "RatePlans");
            migrationBuilder.DropColumn(name: "HolidayPrice", table: "RatePlans");
            migrationBuilder.DropColumn(name: "IsActive", table: "RatePlans");
            migrationBuilder.DropColumn(name: "Name", table: "RatePlans");
            migrationBuilder.DropColumn(name: "PostHolidayPrice", table: "RatePlans");
            migrationBuilder.DropColumn(name: "PreHolidayPrice", table: "RatePlans");
            migrationBuilder.DropColumn(name: "SaturdayPrice", table: "RatePlans");
            migrationBuilder.DropColumn(name: "SeasonLabel", table: "RatePlans");
            migrationBuilder.DropColumn(name: "SundayPrice", table: "RatePlans");
            migrationBuilder.DropColumn(name: "WeekdayPrice", table: "RatePlans");
            migrationBuilder.DropColumn(name: "MonthFrom", table: "RatePlans");
            migrationBuilder.DropColumn(name: "MonthTo", table: "RatePlans");

            migrationBuilder.AddColumn<int>(
                name: "Days",
                table: "RatePlans",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<DateOnly>(
                name: "StartDate",
                table: "RatePlans",
                type: "date",
                nullable: false,
                defaultValue: new DateOnly(1, 1, 1));

            migrationBuilder.AddColumn<DateOnly>(
                name: "EndDate",
                table: "RatePlans",
                type: "date",
                nullable: false,
                defaultValue: new DateOnly(1, 1, 1));

            migrationBuilder.AddColumn<int>(
                name: "MinOccupancy",
                table: "RatePlans",
                type: "int",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddColumn<int>(
                name: "MaxOccupancy",
                table: "RatePlans",
                type: "int",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.CreateTable(
                name: "RatePlanOccupancyPrices",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RatePlanId = table.Column<int>(type: "int", nullable: false),
                    GuestCount = table.Column<int>(type: "int", nullable: false),
                    Price = table.Column<decimal>(type: "decimal(12,2)", precision: 12, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RatePlanOccupancyPrices", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RatePlanOccupancyPrices_RatePlans_RatePlanId",
                        column: x => x.RatePlanId,
                        principalTable: "RatePlans",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_RatePlanOccupancyPrices_RatePlanId",
                table: "RatePlanOccupancyPrices",
                column: "RatePlanId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Szerkezeti visszaállítás — a napi/létszám-adatok tartalmát nem állítja vissza.
            migrationBuilder.DropTable(
                name: "RatePlanOccupancyPrices");

            migrationBuilder.DropColumn(name: "Days", table: "RatePlans");
            migrationBuilder.DropColumn(name: "EndDate", table: "RatePlans");
            migrationBuilder.DropColumn(name: "StartDate", table: "RatePlans");
            migrationBuilder.DropColumn(name: "MinOccupancy", table: "RatePlans");
            migrationBuilder.DropColumn(name: "MaxOccupancy", table: "RatePlans");

            migrationBuilder.AddColumn<bool>(
                name: "AllYear",
                table: "RatePlans",
                type: "bit",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsActive",
                table: "RatePlans",
                type: "bit",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<int>(
                name: "MonthFrom",
                table: "RatePlans",
                type: "int",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddColumn<int>(
                name: "MonthTo",
                table: "RatePlans",
                type: "int",
                nullable: false,
                defaultValue: 12);

            migrationBuilder.AddColumn<string>(
                name: "Name",
                table: "RatePlans",
                type: "nvarchar(150)",
                maxLength: 150,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "SeasonLabel",
                table: "RatePlans",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "WeekdayPrice",
                table: "RatePlans",
                type: "decimal(12,2)",
                precision: 12,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "FridayPrice",
                table: "RatePlans",
                type: "decimal(12,2)",
                precision: 12,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "SaturdayPrice",
                table: "RatePlans",
                type: "decimal(12,2)",
                precision: 12,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "SundayPrice",
                table: "RatePlans",
                type: "decimal(12,2)",
                precision: 12,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "HolidayPrice",
                table: "RatePlans",
                type: "decimal(12,2)",
                precision: 12,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "PreHolidayPrice",
                table: "RatePlans",
                type: "decimal(12,2)",
                precision: 12,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "PostHolidayPrice",
                table: "RatePlans",
                type: "decimal(12,2)",
                precision: 12,
                scale: 2,
                nullable: true);
        }
    }
}
