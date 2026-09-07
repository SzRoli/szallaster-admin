using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace foglalas.Migrations
{
    /// <inheritdoc />
    public partial class AddIcalSync : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ExternalUid",
                table: "CalendarBlocks",
                type: "nvarchar(300)",
                maxLength: 300,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "IcalFeedId",
                table: "CalendarBlocks",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Units",
                table: "CalendarBlocks",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<string>(
                name: "IcalToken",
                table: "Apartments",
                type: "nvarchar(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "IcalFeeds",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    WorkspaceId = table.Column<int>(type: "int", nullable: false),
                    ApartmentId = table.Column<int>(type: "int", nullable: false),
                    Channel = table.Column<int>(type: "int", nullable: false),
                    Label = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    Url = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    LastSyncAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    LastSuccessAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    LastStatus = table.Column<int>(type: "int", nullable: false),
                    LastError = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                    LastEventCount = table.Column<int>(type: "int", nullable: false),
                    ConsecutiveFailures = table.Column<int>(type: "int", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_IcalFeeds", x => x.Id);
                    table.ForeignKey(
                        name: "FK_IcalFeeds_Apartments_ApartmentId",
                        column: x => x.ApartmentId,
                        principalTable: "Apartments",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_IcalFeeds_Workspaces_WorkspaceId",
                        column: x => x.WorkspaceId,
                        principalTable: "Workspaces",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CalendarBlocks_IcalFeedId",
                table: "CalendarBlocks",
                column: "IcalFeedId");

            migrationBuilder.CreateIndex(
                name: "IX_Apartments_IcalToken",
                table: "Apartments",
                column: "IcalToken",
                unique: true,
                filter: "[IcalToken] IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_IcalFeeds_ApartmentId",
                table: "IcalFeeds",
                column: "ApartmentId");

            migrationBuilder.CreateIndex(
                name: "IX_IcalFeeds_WorkspaceId",
                table: "IcalFeeds",
                column: "WorkspaceId");

            migrationBuilder.AddForeignKey(
                name: "FK_CalendarBlocks_IcalFeeds_IcalFeedId",
                table: "CalendarBlocks",
                column: "IcalFeedId",
                principalTable: "IcalFeeds",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_CalendarBlocks_IcalFeeds_IcalFeedId",
                table: "CalendarBlocks");

            migrationBuilder.DropTable(
                name: "IcalFeeds");

            migrationBuilder.DropIndex(
                name: "IX_CalendarBlocks_IcalFeedId",
                table: "CalendarBlocks");

            migrationBuilder.DropIndex(
                name: "IX_Apartments_IcalToken",
                table: "Apartments");

            migrationBuilder.DropColumn(
                name: "ExternalUid",
                table: "CalendarBlocks");

            migrationBuilder.DropColumn(
                name: "IcalFeedId",
                table: "CalendarBlocks");

            migrationBuilder.DropColumn(
                name: "Units",
                table: "CalendarBlocks");

            migrationBuilder.DropColumn(
                name: "IcalToken",
                table: "Apartments");
        }
    }
}
