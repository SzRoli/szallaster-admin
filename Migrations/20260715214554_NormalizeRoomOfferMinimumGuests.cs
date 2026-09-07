using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace foglalas.Migrations
{
    /// <inheritdoc />
    public partial class NormalizeRoomOfferMinimumGuests : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("UPDATE [RoomOffers] SET [MinimumGuests] = 1 WHERE [MinimumGuests] < 1");
            migrationBuilder.AlterColumn<int>(
                name: "MinimumGuests",
                table: "RoomOffers",
                type: "int",
                nullable: false,
                defaultValue: 1,
                oldClrType: typeof(int),
                oldType: "int");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<int>(
                name: "MinimumGuests",
                table: "RoomOffers",
                type: "int",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "int",
                oldDefaultValue: 1);
        }
    }
}
