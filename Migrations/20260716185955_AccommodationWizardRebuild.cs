using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace foglalas.Migrations
{
    /// <inheritdoc />
    public partial class AccommodationWizardRebuild : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "HouseRules",
                table: "Properties",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "OffersBabyCot",
                table: "Apartments",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateTable(
                name: "ApartmentSpaceBeds",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ApartmentSpaceId = table.Column<int>(type: "int", nullable: false),
                    BedTypeId = table.Column<int>(type: "int", nullable: false),
                    Count = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ApartmentSpaceBeds", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ApartmentSpaceBeds_ApartmentSpaces_ApartmentSpaceId",
                        column: x => x.ApartmentSpaceId,
                        principalTable: "ApartmentSpaces",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_ApartmentSpaceBeds_BedTypes_BedTypeId",
                        column: x => x.BedTypeId,
                        principalTable: "BedTypes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ApartmentSpaceBeds_ApartmentSpaceId",
                table: "ApartmentSpaceBeds",
                column: "ApartmentSpaceId");

            migrationBuilder.CreateIndex(
                name: "IX_ApartmentSpaceBeds_BedTypeId",
                table: "ApartmentSpaceBeds",
                column: "BedTypeId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ApartmentSpaceBeds");

            migrationBuilder.DropColumn(
                name: "HouseRules",
                table: "Properties");

            migrationBuilder.DropColumn(
                name: "OffersBabyCot",
                table: "Apartments");
        }
    }
}
