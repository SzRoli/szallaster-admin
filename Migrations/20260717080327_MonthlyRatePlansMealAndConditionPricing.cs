using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace foglalas.Migrations
{
    /// <inheritdoc />
    public partial class MonthlyRatePlansMealAndConditionPricing : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "AllYear",
                table: "RatePlans",
                type: "bit",
                nullable: false,
                defaultValue: false);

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

            // A meglévő dátum-tartományos szabályok átvezetése hónap-alapúra:
            // közel egy éves (vagy hosszabb) tartomány = egész éves alap szabály,
            // rövidebb tartomány = a kezdő- és záróhónap közötti szezonális szabály.
            migrationBuilder.Sql("""
                UPDATE RatePlans SET
                    AllYear   = CASE WHEN DATEDIFF(day, StartDate, EndDate) >= 360 THEN 1 ELSE 0 END,
                    MonthFrom = MONTH(StartDate),
                    MonthTo   = MONTH(EndDate);
                """);

            // All Inclusive (8-as bit) kivezetése: aki eddig All Inclusive-ot kínált,
            // annál a Teljes ellátás (4-es bit) kapcsolódik be helyette.
            migrationBuilder.Sql("""
                UPDATE Apartments
                SET MealOptions = (MealOptions & ~8) | 4
                WHERE (MealOptions & 8) <> 0;
                """);

            migrationBuilder.DropIndex(
                name: "IX_RatePlans_PropertyId_StartDate",
                table: "RatePlans");

            migrationBuilder.DropColumn(
                name: "EndDate",
                table: "RatePlans");

            migrationBuilder.DropColumn(
                name: "StartDate",
                table: "RatePlans");

            migrationBuilder.AddColumn<string>(
                name: "ConditionPricesJson",
                table: "Properties",
                type: "nvarchar(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "MealPricesJson",
                table: "Properties",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Scope",
                table: "Amenities",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.UpdateData(
                table: "Amenities",
                keyColumn: "Id",
                keyValue: 1,
                column: "Scope",
                value: 2);

            migrationBuilder.UpdateData(
                table: "Amenities",
                keyColumn: "Id",
                keyValue: 2,
                column: "Scope",
                value: 1);

            migrationBuilder.UpdateData(
                table: "Amenities",
                keyColumn: "Id",
                keyValue: 3,
                column: "Scope",
                value: 1);

            migrationBuilder.UpdateData(
                table: "Amenities",
                keyColumn: "Id",
                keyValue: 4,
                column: "Scope",
                value: 1);

            migrationBuilder.UpdateData(
                table: "Amenities",
                keyColumn: "Id",
                keyValue: 5,
                column: "Scope",
                value: 1);

            migrationBuilder.UpdateData(
                table: "Amenities",
                keyColumn: "Id",
                keyValue: 6,
                column: "Scope",
                value: 1);

            migrationBuilder.UpdateData(
                table: "Amenities",
                keyColumn: "Id",
                keyValue: 7,
                column: "Scope",
                value: 0);

            migrationBuilder.UpdateData(
                table: "Amenities",
                keyColumn: "Id",
                keyValue: 8,
                column: "Scope",
                value: 2);

            migrationBuilder.UpdateData(
                table: "Amenities",
                keyColumn: "Id",
                keyValue: 9,
                column: "Scope",
                value: 1);

            migrationBuilder.UpdateData(
                table: "Amenities",
                keyColumn: "Id",
                keyValue: 10,
                column: "Scope",
                value: 1);

            migrationBuilder.UpdateData(
                table: "Amenities",
                keyColumn: "Id",
                keyValue: 11,
                column: "Scope",
                value: 1);

            migrationBuilder.UpdateData(
                table: "Amenities",
                keyColumn: "Id",
                keyValue: 12,
                column: "Scope",
                value: 1);

            migrationBuilder.UpdateData(
                table: "Amenities",
                keyColumn: "Id",
                keyValue: 13,
                column: "Scope",
                value: 0);

            migrationBuilder.UpdateData(
                table: "Amenities",
                keyColumn: "Id",
                keyValue: 14,
                column: "Scope",
                value: 0);

            migrationBuilder.UpdateData(
                table: "Amenities",
                keyColumn: "Id",
                keyValue: 15,
                column: "Scope",
                value: 0);

            migrationBuilder.UpdateData(
                table: "Amenities",
                keyColumn: "Id",
                keyValue: 16,
                column: "Scope",
                value: 0);

            migrationBuilder.UpdateData(
                table: "Amenities",
                keyColumn: "Id",
                keyValue: 17,
                column: "Scope",
                value: 0);

            migrationBuilder.UpdateData(
                table: "Amenities",
                keyColumn: "Id",
                keyValue: 18,
                column: "Scope",
                value: 0);

            migrationBuilder.UpdateData(
                table: "Amenities",
                keyColumn: "Id",
                keyValue: 19,
                column: "Scope",
                value: 0);

            migrationBuilder.UpdateData(
                table: "Amenities",
                keyColumn: "Id",
                keyValue: 20,
                column: "Scope",
                value: 1);

            migrationBuilder.UpdateData(
                table: "Amenities",
                keyColumn: "Id",
                keyValue: 21,
                column: "Scope",
                value: 0);

            migrationBuilder.UpdateData(
                table: "Amenities",
                keyColumn: "Id",
                keyValue: 22,
                column: "Scope",
                value: 0);

            migrationBuilder.UpdateData(
                table: "Amenities",
                keyColumn: "Id",
                keyValue: 23,
                column: "Scope",
                value: 2);

            migrationBuilder.UpdateData(
                table: "Amenities",
                keyColumn: "Id",
                keyValue: 24,
                column: "Scope",
                value: 1);

            migrationBuilder.UpdateData(
                table: "Amenities",
                keyColumn: "Id",
                keyValue: 25,
                column: "Scope",
                value: 0);

            migrationBuilder.UpdateData(
                table: "Amenities",
                keyColumn: "Id",
                keyValue: 26,
                column: "Scope",
                value: 1);

            migrationBuilder.UpdateData(
                table: "Amenities",
                keyColumn: "Id",
                keyValue: 27,
                column: "Scope",
                value: 1);

            migrationBuilder.UpdateData(
                table: "Amenities",
                keyColumn: "Id",
                keyValue: 28,
                column: "Scope",
                value: 1);

            migrationBuilder.UpdateData(
                table: "Amenities",
                keyColumn: "Id",
                keyValue: 29,
                column: "Scope",
                value: 1);

            migrationBuilder.UpdateData(
                table: "Amenities",
                keyColumn: "Id",
                keyValue: 30,
                column: "Scope",
                value: 1);

            migrationBuilder.UpdateData(
                table: "Amenities",
                keyColumn: "Id",
                keyValue: 31,
                column: "Scope",
                value: 1);

            migrationBuilder.UpdateData(
                table: "Amenities",
                keyColumn: "Id",
                keyValue: 32,
                column: "Scope",
                value: 1);

            migrationBuilder.UpdateData(
                table: "Amenities",
                keyColumn: "Id",
                keyValue: 33,
                column: "Scope",
                value: 1);

            migrationBuilder.UpdateData(
                table: "Amenities",
                keyColumn: "Id",
                keyValue: 34,
                column: "Scope",
                value: 1);

            migrationBuilder.UpdateData(
                table: "Amenities",
                keyColumn: "Id",
                keyValue: 35,
                column: "Scope",
                value: 0);

            migrationBuilder.UpdateData(
                table: "Amenities",
                keyColumn: "Id",
                keyValue: 36,
                column: "Scope",
                value: 0);

            migrationBuilder.UpdateData(
                table: "Amenities",
                keyColumn: "Id",
                keyValue: 37,
                column: "Scope",
                value: 0);

            migrationBuilder.UpdateData(
                table: "Amenities",
                keyColumn: "Id",
                keyValue: 38,
                column: "Scope",
                value: 0);

            migrationBuilder.UpdateData(
                table: "Amenities",
                keyColumn: "Id",
                keyValue: 39,
                column: "Scope",
                value: 0);

            migrationBuilder.CreateIndex(
                name: "IX_RatePlans_PropertyId",
                table: "RatePlans",
                column: "PropertyId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_RatePlans_PropertyId",
                table: "RatePlans");

            migrationBuilder.DropColumn(
                name: "AllYear",
                table: "RatePlans");

            migrationBuilder.DropColumn(
                name: "MonthFrom",
                table: "RatePlans");

            migrationBuilder.DropColumn(
                name: "MonthTo",
                table: "RatePlans");

            migrationBuilder.DropColumn(
                name: "ConditionPricesJson",
                table: "Properties");

            migrationBuilder.DropColumn(
                name: "MealPricesJson",
                table: "Properties");

            migrationBuilder.DropColumn(
                name: "Scope",
                table: "Amenities");

            migrationBuilder.AddColumn<DateOnly>(
                name: "EndDate",
                table: "RatePlans",
                type: "date",
                nullable: false,
                defaultValue: new DateOnly(1, 1, 1));

            migrationBuilder.AddColumn<DateOnly>(
                name: "StartDate",
                table: "RatePlans",
                type: "date",
                nullable: false,
                defaultValue: new DateOnly(1, 1, 1));

            migrationBuilder.CreateIndex(
                name: "IX_RatePlans_PropertyId_StartDate",
                table: "RatePlans",
                columns: new[] { "PropertyId", "StartDate" });
        }
    }
}
