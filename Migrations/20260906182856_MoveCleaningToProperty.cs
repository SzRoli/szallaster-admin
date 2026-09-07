using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace foglalas.Migrations
{
    /// <inheritdoc />
    public partial class MoveCleaningToProperty : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "CleanerEmail",
                table: "Properties",
                type: "nvarchar(256)",
                maxLength: 256,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CleanerName",
                table: "Properties",
                type: "nvarchar(150)",
                maxLength: 150,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "CleanerNotifyMinutesBefore",
                table: "Properties",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "CleanerPhone",
                table: "Properties",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "CleaningOffsetMinutes",
                table: "Properties",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "CleaningTiming",
                table: "Properties",
                type: "int",
                nullable: false,
                defaultValue: 0);

            // A takarító elérhetősége eddig a (szobánként automatikusan létrehozott) naptár-
            // szabályon élt. Szálláshelyenként az első olyan egység szabályából emeljük fel,
            // ahol van kitöltött kontakt — utána a régi oszlopok eldobhatók.
            migrationBuilder.Sql("""
                UPDATE p
                SET p.CleanerName = x.CleanerName,
                    p.CleanerPhone = x.CleanerPhone,
                    p.CleanerEmail = x.CleanerEmail
                FROM Properties p
                CROSS APPLY (
                    SELECT TOP 1 r.CleanerName, r.CleanerPhone, r.CleanerEmail
                    FROM Apartments a
                    JOIN AvailabilityRules r ON r.Id = a.AvailabilityRuleId
                    WHERE a.PropertyId = p.Id
                      AND (NULLIF(LTRIM(RTRIM(r.CleanerName)), '') IS NOT NULL
                        OR NULLIF(LTRIM(RTRIM(r.CleanerPhone)), '') IS NOT NULL
                        OR NULLIF(LTRIM(RTRIM(r.CleanerEmail)), '') IS NOT NULL)
                    ORDER BY a.Id
                ) x;
                """);

            // A meglévő szálláshelyek is a modellbeli alapértelmezést kapják (2 óra),
            // különben az oszlop 0-val jönne létre, ami "ne küldj emlékeztetőt"-et jelent.
            // Levél így is csak oda megy, ahol ki van töltve a takarító e-mail címe.
            migrationBuilder.Sql("UPDATE Properties SET CleanerNotifyMinutesBefore = 120;");

            migrationBuilder.DropColumn(
                name: "CleanerEmail",
                table: "AvailabilityRules");

            migrationBuilder.DropColumn(
                name: "CleanerName",
                table: "AvailabilityRules");

            migrationBuilder.DropColumn(
                name: "CleanerNotifyMinutesBefore",
                table: "AvailabilityRules");

            migrationBuilder.DropColumn(
                name: "CleanerPhone",
                table: "AvailabilityRules");

            migrationBuilder.DropColumn(
                name: "CleaningMinutes",
                table: "AvailabilityRules");

            migrationBuilder.DropColumn(
                name: "CleaningOffsetMinutes",
                table: "AvailabilityRules");

            migrationBuilder.DropColumn(
                name: "CleaningTiming",
                table: "AvailabilityRules");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "CleanerEmail",
                table: "Properties");

            migrationBuilder.DropColumn(
                name: "CleanerName",
                table: "Properties");

            migrationBuilder.DropColumn(
                name: "CleanerNotifyMinutesBefore",
                table: "Properties");

            migrationBuilder.DropColumn(
                name: "CleanerPhone",
                table: "Properties");

            migrationBuilder.DropColumn(
                name: "CleaningOffsetMinutes",
                table: "Properties");

            migrationBuilder.DropColumn(
                name: "CleaningTiming",
                table: "Properties");

            migrationBuilder.AddColumn<string>(
                name: "CleanerEmail",
                table: "AvailabilityRules",
                type: "nvarchar(256)",
                maxLength: 256,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "CleanerName",
                table: "AvailabilityRules",
                type: "nvarchar(150)",
                maxLength: 150,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "CleanerNotifyMinutesBefore",
                table: "AvailabilityRules",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "CleanerPhone",
                table: "AvailabilityRules",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "CleaningMinutes",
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
        }
    }
}
