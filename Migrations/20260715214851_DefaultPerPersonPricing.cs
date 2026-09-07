using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace foglalas.Migrations
{
    /// <inheritdoc />
    public partial class DefaultPerPersonPricing : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("UPDATE [RoomOffers] SET [PriceMode] = 1 WHERE [PriceMode] = 0");
            migrationBuilder.Sql("UPDATE [Apartments] SET [PriceMode] = 1 WHERE [PriceMode] = 0");
            migrationBuilder.AlterColumn<int>(
                name: "PriceMode",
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
                name: "PriceMode",
                table: "RoomOffers",
                type: "int",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "int",
                oldDefaultValue: 1);
        }
    }
}
