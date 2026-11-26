using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace foglalas.Migrations
{
    /// <inheritdoc />
    public partial class AddPricingChildFreeAgeAndFreeChildren : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // FIGYELEM: ez a migráció szándékosan nem AddColumn-t hív, hanem védett SQL-t.
            // A két oszlop az éles adatbázisban (foglalas_roland) már kézzel létrejött —
            // a mezők a modellben és a snapshotban is benne voltak, csak migráció nem
            // tartozott hozzájuk. Így friss adatbázison létrejönnek, a meglévőkön pedig
            // nem történik semmi, tehát az induláskori Migrate() sehol nem hasal el.
            migrationBuilder.Sql(@"
IF COL_LENGTH('Properties', 'FreeChildAgeLimit') IS NULL
    ALTER TABLE [Properties] ADD [FreeChildAgeLimit] int NULL;");

            migrationBuilder.Sql(@"
IF COL_LENGTH('Bookings', 'FreeChildren') IS NULL
    ALTER TABLE [Bookings] ADD [FreeChildren] int NOT NULL DEFAULT 0;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
IF COL_LENGTH('Properties', 'FreeChildAgeLimit') IS NOT NULL
    ALTER TABLE [Properties] DROP COLUMN [FreeChildAgeLimit];");

            // A FreeChildren oszlophoz alapérték-megkötés (DEFAULT 0) tartozik, azt előbb
            // el kell dobni — a neve generált, ezért a rendszertáblából kérdezzük ki.
            migrationBuilder.Sql(@"
IF COL_LENGTH('Bookings', 'FreeChildren') IS NOT NULL
BEGIN
    DECLARE @df sysname = (
        SELECT dc.name FROM sys.default_constraints dc
        JOIN sys.columns c ON c.object_id = dc.parent_object_id AND c.column_id = dc.parent_column_id
        WHERE dc.parent_object_id = OBJECT_ID('Bookings') AND c.name = 'FreeChildren');
    IF @df IS NOT NULL EXEC('ALTER TABLE [Bookings] DROP CONSTRAINT [' + @df + ']');
    ALTER TABLE [Bookings] DROP COLUMN [FreeChildren];
END");
        }
    }
}
