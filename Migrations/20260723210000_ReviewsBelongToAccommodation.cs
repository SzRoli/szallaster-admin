using foglalas.Data;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Infrastructure;

#nullable disable

namespace foglalas.Migrations
{
    [DbContext(typeof(AppDbContext))]
    [Migration("20260723210000_ReviewsBelongToAccommodation")]
    public partial class ReviewsBelongToAccommodation : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "ApartmentId",
                table: "Reviews",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "PropertyId",
                table: "Reviews",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Reviews_ApartmentId",
                table: "Reviews",
                column: "ApartmentId");

            migrationBuilder.CreateIndex(
                name: "IX_Reviews_PropertyId",
                table: "Reviews",
                column: "PropertyId");

            migrationBuilder.AddForeignKey(
                name: "FK_Reviews_Apartments_ApartmentId",
                table: "Reviews",
                column: "ApartmentId",
                principalTable: "Apartments",
                principalColumn: "Id");

            migrationBuilder.AddForeignKey(
                name: "FK_Reviews_Properties_PropertyId",
                table: "Reviews",
                column: "PropertyId",
                principalTable: "Properties",
                principalColumn: "Id");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(name: "FK_Reviews_Apartments_ApartmentId", table: "Reviews");
            migrationBuilder.DropForeignKey(name: "FK_Reviews_Properties_PropertyId", table: "Reviews");
            migrationBuilder.DropIndex(name: "IX_Reviews_ApartmentId", table: "Reviews");
            migrationBuilder.DropIndex(name: "IX_Reviews_PropertyId", table: "Reviews");
            migrationBuilder.DropColumn(name: "ApartmentId", table: "Reviews");
            migrationBuilder.DropColumn(name: "PropertyId", table: "Reviews");
        }
    }
}
