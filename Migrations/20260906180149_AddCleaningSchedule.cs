using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace foglalas.Migrations
{
    /// <inheritdoc />
    public partial class AddCleaningSchedule : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "CleanerNotifiedAtUtc",
                table: "Bookings",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "CleaningOffsetMinutes",
                table: "Bookings",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "CleaningTiming",
                table: "Bookings",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "CleanerNotifyMinutesBefore",
                table: "AvailabilityRules",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "CleaningOffsetMinutes",
                table: "AvailabilityRules",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "CleaningTiming",
                table: "AvailabilityRules",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "CleanerToken",
                table: "Apartments",
                type: "nvarchar(64)",
                maxLength: 64,
                nullable: true);

            // A meglévő naptár-szabályok is a modellbeli alapértelmezést kapják (2 óra),
            // különben az oszlop 0-val jönne létre, ami "ne küldj emlékeztetőt"-et jelent.
            // Levél így is csak oda megy, ahol ki van töltve a takarító e-mail címe.
            migrationBuilder.Sql("UPDATE AvailabilityRules SET CleanerNotifyMinutesBefore = 120;");

            migrationBuilder.CreateIndex(
                name: "IX_Apartments_CleanerToken",
                table: "Apartments",
                column: "CleanerToken",
                unique: true,
                filter: "[CleanerToken] IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Apartments_CleanerToken",
                table: "Apartments");

            migrationBuilder.DropColumn(
                name: "CleanerNotifiedAtUtc",
                table: "Bookings");

            migrationBuilder.DropColumn(
                name: "CleaningOffsetMinutes",
                table: "Bookings");

            migrationBuilder.DropColumn(
                name: "CleaningTiming",
                table: "Bookings");

            migrationBuilder.DropColumn(
                name: "CleanerNotifyMinutesBefore",
                table: "AvailabilityRules");

            migrationBuilder.DropColumn(
                name: "CleaningOffsetMinutes",
                table: "AvailabilityRules");

            migrationBuilder.DropColumn(
                name: "CleaningTiming",
                table: "AvailabilityRules");

            migrationBuilder.DropColumn(
                name: "CleanerToken",
                table: "Apartments");
        }
    }
}
