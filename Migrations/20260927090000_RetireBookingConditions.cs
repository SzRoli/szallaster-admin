using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using foglalas.Data;

#nullable disable

namespace foglalas.Migrations
{
    /// <summary>
    /// Adat-migráció: a kivezetett foglalási feltételek (ingyenes lemondás = 1,
    /// azonnali fizetés = 32, helyszíni fizetés = 64) levétele a szobákról.
    /// A modell nem változik, ezért nincs hozzá snapshot-módosítás.
    /// </summary>
    [DbContext(typeof(AppDbContext))]
    [Migration("20260927090000_RetireBookingConditions")]
    public partial class RetireBookingConditions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("UPDATE [Apartments] SET [Conditions] = [Conditions] & ~97 WHERE [Conditions] & 97 <> 0;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // A levett feltételek nem állíthatók vissza.
        }
    }
}
