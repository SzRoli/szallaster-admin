using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace foglalas.Migrations
{
    /// <inheritdoc />
    public partial class AddBookingNumber : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "BookingNumber",
                table: "Bookings",
                type: "varchar(6)",
                unicode: false,
                maxLength: 6,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Bookings_BookingNumber",
                table: "Bookings",
                column: "BookingNumber",
                unique: true,
                filter: "[BookingNumber] IS NOT NULL");

            // A meglévő foglalások is kapnak 6 jegyű, egyedi, véletlen azonosítót
            // (100000–999999). Soronként osztjuk ki, mindig egy még szabad számmal —
            // az egyedi index miatt ütközés esetén sem futhat hibára.
            migrationBuilder.Sql(@"
DECLARE @id int, @num varchar(6);
WHILE EXISTS (SELECT 1 FROM Bookings WHERE BookingNumber IS NULL)
BEGIN
    SELECT TOP 1 @id = Id FROM Bookings WHERE BookingNumber IS NULL ORDER BY Id;
    SET @num = CAST(100000 + ABS(CHECKSUM(NEWID())) % 900000 AS varchar(6));
    IF NOT EXISTS (SELECT 1 FROM Bookings WHERE BookingNumber = @num)
        UPDATE Bookings SET BookingNumber = @num WHERE Id = @id;
END");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Bookings_BookingNumber",
                table: "Bookings");

            migrationBuilder.DropColumn(
                name: "BookingNumber",
                table: "Bookings");
        }
    }
}
