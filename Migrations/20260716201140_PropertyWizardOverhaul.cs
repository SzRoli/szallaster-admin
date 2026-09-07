using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace foglalas.Migrations
{
    /// <inheritdoc />
    public partial class PropertyWizardOverhaul : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsCover",
                table: "PropertyPhotos",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<TimeOnly>(
                name: "CheckInFrom",
                table: "Properties",
                type: "time",
                nullable: true);

            migrationBuilder.AddColumn<TimeOnly>(
                name: "CheckInTo",
                table: "Properties",
                type: "time",
                nullable: true);

            migrationBuilder.AddColumn<TimeOnly>(
                name: "CheckOutFrom",
                table: "Properties",
                type: "time",
                nullable: true);

            migrationBuilder.AddColumn<TimeOnly>(
                name: "CheckOutTo",
                table: "Properties",
                type: "time",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "CleaningMinutes",
                table: "Properties",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "ContactEmail",
                table: "Properties",
                type: "nvarchar(256)",
                maxLength: 256,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ContactName",
                table: "Properties",
                type: "nvarchar(150)",
                maxLength: 150,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ContactPhone",
                table: "Properties",
                type: "nvarchar(50)",
                maxLength: 50,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "HostUnitId",
                table: "Properties",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "HouseNumber",
                table: "Properties",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<double>(
                name: "Latitude",
                table: "Properties",
                type: "float",
                nullable: true);

            migrationBuilder.AddColumn<double>(
                name: "Longitude",
                table: "Properties",
                type: "float",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ShortDescription",
                table: "Properties",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "UpdatedAtUtc",
                table: "Properties",
                type: "datetime2",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            migrationBuilder.AddColumn<bool>(
                name: "WizardCompleted",
                table: "Properties",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "WizardStep",
                table: "Properties",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "ExternalRef",
                table: "Bookings",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "PriceBreakdownJson",
                table: "Bookings",
                type: "nvarchar(max)",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Source",
                table: "Bookings",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<decimal>(
                name: "TouristTaxAmount",
                table: "Bookings",
                type: "decimal(12,2)",
                precision: 12,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<decimal>(
                name: "AreaSqm",
                table: "ApartmentSpaces",
                type: "decimal(8,2)",
                precision: 8,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Capacity",
                table: "ApartmentSpaces",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "Description",
                table: "ApartmentSpaces",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Type",
                table: "ApartmentSpaces",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "Conditions",
                table: "Apartments",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<bool>(
                name: "ExtraBedAllowed",
                table: "Apartments",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "ExtraCotCount",
                table: "Apartments",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<bool>(
                name: "HasBalcony",
                table: "Apartments",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "HasPrivateBathroom",
                table: "Apartments",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "HasPrivateWc",
                table: "Apartments",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "MealOptions",
                table: "Apartments",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<decimal>(
                name: "SizeSqm",
                table: "Apartments",
                type: "decimal(8,2)",
                precision: 8,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsCover",
                table: "ApartmentPhotos",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "Category",
                table: "Amenities",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "ApartmentSpacePhotos",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    ApartmentSpaceId = table.Column<int>(type: "int", nullable: false),
                    Url = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    Caption = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    SortOrder = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ApartmentSpacePhotos", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ApartmentSpacePhotos_ApartmentSpaces_ApartmentSpaceId",
                        column: x => x.ApartmentSpaceId,
                        principalTable: "ApartmentSpaces",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "ChannelMappings",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PropertyId = table.Column<int>(type: "int", nullable: false),
                    ApartmentId = table.Column<int>(type: "int", nullable: true),
                    Channel = table.Column<int>(type: "int", nullable: false),
                    ExternalPropertyId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    ExternalRoomId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    ExternalRatePlanId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    ExternalChannelId = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    SyncEnabled = table.Column<bool>(type: "bit", nullable: false),
                    Notes = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    LastSyncAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ChannelMappings", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ChannelMappings_Apartments_ApartmentId",
                        column: x => x.ApartmentId,
                        principalTable: "Apartments",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_ChannelMappings_Properties_PropertyId",
                        column: x => x.PropertyId,
                        principalTable: "Properties",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "HostUnits",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PartnerId = table.Column<int>(type: "int", nullable: false),
                    OfficialName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    TaxNumber = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: true),
                    NtakRegNumber = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    NtakAccommodationType = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    NtakCategory = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    OperatorName = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    ContactName = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                    Email = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                    Phone = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    BankAccount = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_HostUnits", x => x.Id);
                    table.ForeignKey(
                        name: "FK_HostUnits_Partners_PartnerId",
                        column: x => x.PartnerId,
                        principalTable: "Partners",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "PropertyAmenities",
                columns: table => new
                {
                    PropertyId = table.Column<int>(type: "int", nullable: false),
                    AmenityId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PropertyAmenities", x => new { x.PropertyId, x.AmenityId });
                    table.ForeignKey(
                        name: "FK_PropertyAmenities_Amenities_AmenityId",
                        column: x => x.AmenityId,
                        principalTable: "Amenities",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_PropertyAmenities_Properties_PropertyId",
                        column: x => x.PropertyId,
                        principalTable: "Properties",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "RatePlans",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PropertyId = table.Column<int>(type: "int", nullable: false),
                    ApartmentId = table.Column<int>(type: "int", nullable: true),
                    Name = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                    SeasonLabel = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    StartDate = table.Column<DateOnly>(type: "date", nullable: false),
                    EndDate = table.Column<DateOnly>(type: "date", nullable: false),
                    MinNights = table.Column<int>(type: "int", nullable: false),
                    MaxNights = table.Column<int>(type: "int", nullable: true),
                    MinLeadDays = table.Column<int>(type: "int", nullable: false),
                    MaxLeadDays = table.Column<int>(type: "int", nullable: true),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    WeekdayPrice = table.Column<decimal>(type: "decimal(12,2)", precision: 12, scale: 2, nullable: false),
                    FridayPrice = table.Column<decimal>(type: "decimal(12,2)", precision: 12, scale: 2, nullable: true),
                    SaturdayPrice = table.Column<decimal>(type: "decimal(12,2)", precision: 12, scale: 2, nullable: true),
                    SundayPrice = table.Column<decimal>(type: "decimal(12,2)", precision: 12, scale: 2, nullable: true),
                    HolidayPrice = table.Column<decimal>(type: "decimal(12,2)", precision: 12, scale: 2, nullable: true),
                    PreHolidayPrice = table.Column<decimal>(type: "decimal(12,2)", precision: 12, scale: 2, nullable: true),
                    PostHolidayPrice = table.Column<decimal>(type: "decimal(12,2)", precision: 12, scale: 2, nullable: true),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_RatePlans", x => x.Id);
                    table.ForeignKey(
                        name: "FK_RatePlans_Apartments_ApartmentId",
                        column: x => x.ApartmentId,
                        principalTable: "Apartments",
                        principalColumn: "Id");
                    table.ForeignKey(
                        name: "FK_RatePlans_Properties_PropertyId",
                        column: x => x.PropertyId,
                        principalTable: "Properties",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "TouristTaxes",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PropertyId = table.Column<int>(type: "int", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    Mode = table.Column<int>(type: "int", nullable: false),
                    Amount = table.Column<decimal>(type: "decimal(12,2)", precision: 12, scale: 2, nullable: false),
                    ValidFrom = table.Column<DateOnly>(type: "date", nullable: true),
                    ValidTo = table.Column<DateOnly>(type: "date", nullable: true),
                    ExemptionAgeLimit = table.Column<int>(type: "int", nullable: false),
                    ExemptionReasons = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_TouristTaxes", x => x.Id);
                    table.ForeignKey(
                        name: "FK_TouristTaxes_Properties_PropertyId",
                        column: x => x.PropertyId,
                        principalTable: "Properties",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.UpdateData(
                table: "Amenities",
                keyColumn: "Id",
                keyValue: 1,
                column: "Category",
                value: "Általános");

            migrationBuilder.UpdateData(
                table: "Amenities",
                keyColumn: "Id",
                keyValue: 2,
                columns: new[] { "Category", "Name" },
                values: new object[] { "Általános", "Légkondicionáló" });

            migrationBuilder.UpdateData(
                table: "Amenities",
                keyColumn: "Id",
                keyValue: 3,
                column: "Category",
                value: "Szórakozás");

            migrationBuilder.UpdateData(
                table: "Amenities",
                keyColumn: "Id",
                keyValue: 4,
                column: "Category",
                value: "Konyha");

            migrationBuilder.UpdateData(
                table: "Amenities",
                keyColumn: "Id",
                keyValue: 5,
                columns: new[] { "Category", "Name" },
                values: new object[] { "Konyha", "Mikrohullámú sütő" });

            migrationBuilder.UpdateData(
                table: "Amenities",
                keyColumn: "Id",
                keyValue: 6,
                column: "Category",
                value: "Általános");

            migrationBuilder.UpdateData(
                table: "Amenities",
                keyColumn: "Id",
                keyValue: 7,
                column: "Category",
                value: "Általános");

            migrationBuilder.UpdateData(
                table: "Amenities",
                keyColumn: "Id",
                keyValue: 8,
                column: "Category",
                value: "Konyha");

            migrationBuilder.UpdateData(
                table: "Amenities",
                keyColumn: "Id",
                keyValue: 9,
                column: "Category",
                value: "Konyha");

            migrationBuilder.UpdateData(
                table: "Amenities",
                keyColumn: "Id",
                keyValue: 10,
                column: "Category",
                value: "Fürdőszoba");

            migrationBuilder.UpdateData(
                table: "Amenities",
                keyColumn: "Id",
                keyValue: 11,
                column: "Category",
                value: "Fürdőszoba");

            migrationBuilder.UpdateData(
                table: "Amenities",
                keyColumn: "Id",
                keyValue: 12,
                column: "Category",
                value: "Általános");

            migrationBuilder.UpdateData(
                table: "Amenities",
                keyColumn: "Id",
                keyValue: 13,
                columns: new[] { "Category", "Name" },
                values: new object[] { "Általános", "Parkoló" });

            migrationBuilder.UpdateData(
                table: "Amenities",
                keyColumn: "Id",
                keyValue: 14,
                columns: new[] { "Category", "Name" },
                values: new object[] { "Kültér", "Terasz" });

            migrationBuilder.UpdateData(
                table: "Amenities",
                keyColumn: "Id",
                keyValue: 15,
                column: "Category",
                value: "Kültér");

            migrationBuilder.UpdateData(
                table: "Amenities",
                keyColumn: "Id",
                keyValue: 16,
                columns: new[] { "Category", "Name" },
                values: new object[] { "Kültér", "Grill" });

            migrationBuilder.UpdateData(
                table: "Amenities",
                keyColumn: "Id",
                keyValue: 17,
                column: "Category",
                value: "Kültér");

            migrationBuilder.UpdateData(
                table: "Amenities",
                keyColumn: "Id",
                keyValue: 18,
                column: "Category",
                value: "Kültér");

            migrationBuilder.UpdateData(
                table: "Amenities",
                keyColumn: "Id",
                keyValue: 19,
                column: "Category",
                value: "Kültér");

            migrationBuilder.UpdateData(
                table: "Amenities",
                keyColumn: "Id",
                keyValue: 20,
                column: "Category",
                value: "Általános");

            migrationBuilder.UpdateData(
                table: "Amenities",
                keyColumn: "Id",
                keyValue: 21,
                column: "Category",
                value: "Általános");

            migrationBuilder.UpdateData(
                table: "Amenities",
                keyColumn: "Id",
                keyValue: 22,
                columns: new[] { "Category", "Name" },
                values: new object[] { "Akadálymentesség", "Akadálymentes bejárat" });

            migrationBuilder.UpdateData(
                table: "Amenities",
                keyColumn: "Id",
                keyValue: 23,
                column: "Category",
                value: "Általános");

            migrationBuilder.UpdateData(
                table: "Amenities",
                keyColumn: "Id",
                keyValue: 24,
                column: "Category",
                value: "Általános");

            migrationBuilder.InsertData(
                table: "Amenities",
                columns: new[] { "Id", "Category", "Icon", "Name", "SortOrder" },
                values: new object[,]
                {
                    { 25, "Általános", "🛗", "Lift", 25 },
                    { 26, "Általános", "🌡️", "Fűtés", 26 },
                    { 27, "Fürdőszoba", "🚿", "Zuhany", 27 },
                    { 28, "Fürdőszoba", "🛁", "Kád", 28 },
                    { 29, "Konyha", "🍽️", "Mosogatógép", 29 },
                    { 30, "Konyha", "🫖", "Vízforraló", 30 },
                    { 31, "Konyha", "🔥", "Tűzhely", 31 },
                    { 32, "Konyha", "🥧", "Sütő", 32 },
                    { 33, "Szórakozás", "🎬", "Netflix", 33 },
                    { 34, "Szórakozás", "📡", "Streaming szolgáltatások", 34 },
                    { 35, "Gyermekek", "🪑", "Etetőszék", 35 },
                    { 36, "Gyermekek", "👶", "Kiságy", 36 },
                    { 37, "Gyermekek", "🛝", "Játszótér", 37 },
                    { 38, "Akadálymentesség", "♿", "Akadálymentes lift", 38 },
                    { 39, "Akadálymentesség", "♿", "Mozgássérült parkoló", 39 }
                });

            migrationBuilder.CreateIndex(
                name: "IX_Properties_HostUnitId",
                table: "Properties",
                column: "HostUnitId");

            migrationBuilder.CreateIndex(
                name: "IX_ApartmentSpacePhotos_ApartmentSpaceId",
                table: "ApartmentSpacePhotos",
                column: "ApartmentSpaceId");

            migrationBuilder.CreateIndex(
                name: "IX_ChannelMappings_ApartmentId",
                table: "ChannelMappings",
                column: "ApartmentId");

            migrationBuilder.CreateIndex(
                name: "IX_ChannelMappings_PropertyId",
                table: "ChannelMappings",
                column: "PropertyId");

            migrationBuilder.CreateIndex(
                name: "IX_HostUnits_PartnerId",
                table: "HostUnits",
                column: "PartnerId");

            migrationBuilder.CreateIndex(
                name: "IX_PropertyAmenities_AmenityId",
                table: "PropertyAmenities",
                column: "AmenityId");

            migrationBuilder.CreateIndex(
                name: "IX_RatePlans_ApartmentId",
                table: "RatePlans",
                column: "ApartmentId");

            migrationBuilder.CreateIndex(
                name: "IX_RatePlans_PropertyId_StartDate",
                table: "RatePlans",
                columns: new[] { "PropertyId", "StartDate" });

            migrationBuilder.CreateIndex(
                name: "IX_TouristTaxes_PropertyId",
                table: "TouristTaxes",
                column: "PropertyId",
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_Properties_HostUnits_HostUnitId",
                table: "Properties",
                column: "HostUnitId",
                principalTable: "HostUnits",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Properties_HostUnits_HostUnitId",
                table: "Properties");

            migrationBuilder.DropTable(
                name: "ApartmentSpacePhotos");

            migrationBuilder.DropTable(
                name: "ChannelMappings");

            migrationBuilder.DropTable(
                name: "HostUnits");

            migrationBuilder.DropTable(
                name: "PropertyAmenities");

            migrationBuilder.DropTable(
                name: "RatePlans");

            migrationBuilder.DropTable(
                name: "TouristTaxes");

            migrationBuilder.DropIndex(
                name: "IX_Properties_HostUnitId",
                table: "Properties");

            migrationBuilder.DeleteData(
                table: "Amenities",
                keyColumn: "Id",
                keyValue: 25);

            migrationBuilder.DeleteData(
                table: "Amenities",
                keyColumn: "Id",
                keyValue: 26);

            migrationBuilder.DeleteData(
                table: "Amenities",
                keyColumn: "Id",
                keyValue: 27);

            migrationBuilder.DeleteData(
                table: "Amenities",
                keyColumn: "Id",
                keyValue: 28);

            migrationBuilder.DeleteData(
                table: "Amenities",
                keyColumn: "Id",
                keyValue: 29);

            migrationBuilder.DeleteData(
                table: "Amenities",
                keyColumn: "Id",
                keyValue: 30);

            migrationBuilder.DeleteData(
                table: "Amenities",
                keyColumn: "Id",
                keyValue: 31);

            migrationBuilder.DeleteData(
                table: "Amenities",
                keyColumn: "Id",
                keyValue: 32);

            migrationBuilder.DeleteData(
                table: "Amenities",
                keyColumn: "Id",
                keyValue: 33);

            migrationBuilder.DeleteData(
                table: "Amenities",
                keyColumn: "Id",
                keyValue: 34);

            migrationBuilder.DeleteData(
                table: "Amenities",
                keyColumn: "Id",
                keyValue: 35);

            migrationBuilder.DeleteData(
                table: "Amenities",
                keyColumn: "Id",
                keyValue: 36);

            migrationBuilder.DeleteData(
                table: "Amenities",
                keyColumn: "Id",
                keyValue: 37);

            migrationBuilder.DeleteData(
                table: "Amenities",
                keyColumn: "Id",
                keyValue: 38);

            migrationBuilder.DeleteData(
                table: "Amenities",
                keyColumn: "Id",
                keyValue: 39);

            migrationBuilder.DropColumn(
                name: "IsCover",
                table: "PropertyPhotos");

            migrationBuilder.DropColumn(
                name: "CheckInFrom",
                table: "Properties");

            migrationBuilder.DropColumn(
                name: "CheckInTo",
                table: "Properties");

            migrationBuilder.DropColumn(
                name: "CheckOutFrom",
                table: "Properties");

            migrationBuilder.DropColumn(
                name: "CheckOutTo",
                table: "Properties");

            migrationBuilder.DropColumn(
                name: "CleaningMinutes",
                table: "Properties");

            migrationBuilder.DropColumn(
                name: "ContactEmail",
                table: "Properties");

            migrationBuilder.DropColumn(
                name: "ContactName",
                table: "Properties");

            migrationBuilder.DropColumn(
                name: "ContactPhone",
                table: "Properties");

            migrationBuilder.DropColumn(
                name: "HostUnitId",
                table: "Properties");

            migrationBuilder.DropColumn(
                name: "HouseNumber",
                table: "Properties");

            migrationBuilder.DropColumn(
                name: "Latitude",
                table: "Properties");

            migrationBuilder.DropColumn(
                name: "Longitude",
                table: "Properties");

            migrationBuilder.DropColumn(
                name: "ShortDescription",
                table: "Properties");

            migrationBuilder.DropColumn(
                name: "UpdatedAtUtc",
                table: "Properties");

            migrationBuilder.DropColumn(
                name: "WizardCompleted",
                table: "Properties");

            migrationBuilder.DropColumn(
                name: "WizardStep",
                table: "Properties");

            migrationBuilder.DropColumn(
                name: "ExternalRef",
                table: "Bookings");

            migrationBuilder.DropColumn(
                name: "PriceBreakdownJson",
                table: "Bookings");

            migrationBuilder.DropColumn(
                name: "Source",
                table: "Bookings");

            migrationBuilder.DropColumn(
                name: "TouristTaxAmount",
                table: "Bookings");

            migrationBuilder.DropColumn(
                name: "AreaSqm",
                table: "ApartmentSpaces");

            migrationBuilder.DropColumn(
                name: "Capacity",
                table: "ApartmentSpaces");

            migrationBuilder.DropColumn(
                name: "Description",
                table: "ApartmentSpaces");

            migrationBuilder.DropColumn(
                name: "Type",
                table: "ApartmentSpaces");

            migrationBuilder.DropColumn(
                name: "Conditions",
                table: "Apartments");

            migrationBuilder.DropColumn(
                name: "ExtraBedAllowed",
                table: "Apartments");

            migrationBuilder.DropColumn(
                name: "ExtraCotCount",
                table: "Apartments");

            migrationBuilder.DropColumn(
                name: "HasBalcony",
                table: "Apartments");

            migrationBuilder.DropColumn(
                name: "HasPrivateBathroom",
                table: "Apartments");

            migrationBuilder.DropColumn(
                name: "HasPrivateWc",
                table: "Apartments");

            migrationBuilder.DropColumn(
                name: "MealOptions",
                table: "Apartments");

            migrationBuilder.DropColumn(
                name: "SizeSqm",
                table: "Apartments");

            migrationBuilder.DropColumn(
                name: "IsCover",
                table: "ApartmentPhotos");

            migrationBuilder.DropColumn(
                name: "Category",
                table: "Amenities");

            migrationBuilder.UpdateData(
                table: "Amenities",
                keyColumn: "Id",
                keyValue: 2,
                column: "Name",
                value: "Klíma");

            migrationBuilder.UpdateData(
                table: "Amenities",
                keyColumn: "Id",
                keyValue: 5,
                column: "Name",
                value: "Mikró");

            migrationBuilder.UpdateData(
                table: "Amenities",
                keyColumn: "Id",
                keyValue: 13,
                column: "Name",
                value: "Ingyenes parkolás");

            migrationBuilder.UpdateData(
                table: "Amenities",
                keyColumn: "Id",
                keyValue: 14,
                column: "Name",
                value: "Terasz / erkély");

            migrationBuilder.UpdateData(
                table: "Amenities",
                keyColumn: "Id",
                keyValue: 16,
                column: "Name",
                value: "Grillező");

            migrationBuilder.UpdateData(
                table: "Amenities",
                keyColumn: "Id",
                keyValue: 22,
                column: "Name",
                value: "Akadálymentes");
        }
    }
}
