using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace foglalas.Migrations
{
    /// <inheritdoc />
    public partial class RemoveRoomCountAndSizeSqm : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "SizeSqm",
                table: "Apartments");

            migrationBuilder.RenameColumn(
                name: "RoomCount",
                table: "Apartments",
                newName: "UnitCount");

            migrationBuilder.AddColumn<int>(
                name: "OfferId",
                table: "Bookings",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "OfferLabel",
                table: "Bookings",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Units",
                table: "Bookings",
                type: "int",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.CreateTable(
                name: "RoomOffers",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ApartmentId = table.Column<int>(type: "int", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    Meals = table.Column<int>(type: "int", nullable: false),
                    FlexibleReschedule = table.Column<bool>(type: "bit", nullable: false),
                    RefundableDaysBefore = table.Column<int>(type: "int", nullable: true),
                    PriceDeltaPerNight = table.Column<decimal>(type: "decimal(12,2)", precision: 12, scale: 2, nullable: false),
                    SortOrder = table.Column<int>(type: "int", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RoomOffers", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RoomOffers_Apartments_ApartmentId",
                        column: x => x.ApartmentId,
                        principalTable: "Apartments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_RoomOffers_ApartmentId",
                table: "RoomOffers",
                column: "ApartmentId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "RoomOffers");

            migrationBuilder.DropColumn(
                name: "OfferId",
                table: "Bookings");

            migrationBuilder.DropColumn(
                name: "OfferLabel",
                table: "Bookings");

            migrationBuilder.DropColumn(
                name: "Units",
                table: "Bookings");

            migrationBuilder.RenameColumn(
                name: "UnitCount",
                table: "Apartments",
                newName: "RoomCount");

            migrationBuilder.AddColumn<int>(
                name: "SizeSqm",
                table: "Apartments",
                type: "int",
                nullable: true);
        }
    }
}
