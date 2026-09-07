using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace foglalas.Migrations
{
    /// <inheritdoc />
    public partial class AddWorkspaces : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Apartments_Partners_PartnerId",
                table: "Apartments");

            migrationBuilder.DropForeignKey(
                name: "FK_AvailabilityRules_Partners_PartnerId",
                table: "AvailabilityRules");

            migrationBuilder.DropForeignKey(
                name: "FK_Bookings_Partners_PartnerId",
                table: "Bookings");

            migrationBuilder.DropForeignKey(
                name: "FK_CalendarBlocks_Partners_PartnerId",
                table: "CalendarBlocks");

            migrationBuilder.DropForeignKey(
                name: "FK_DayPrices_Partners_PartnerId",
                table: "DayPrices");

            migrationBuilder.DropForeignKey(
                name: "FK_EmailTemplates_Partners_PartnerId",
                table: "EmailTemplates");

            migrationBuilder.DropForeignKey(
                name: "FK_HostUnits_Partners_PartnerId",
                table: "HostUnits");

            migrationBuilder.DropForeignKey(
                name: "FK_Pages_Partners_PartnerId",
                table: "Pages");

            migrationBuilder.DropForeignKey(
                name: "FK_PriceRules_Partners_PartnerId",
                table: "PriceRules");

            migrationBuilder.DropForeignKey(
                name: "FK_Properties_Partners_PartnerId",
                table: "Properties");

            migrationBuilder.DropForeignKey(
                name: "FK_ReviewCriteria_Partners_PartnerId",
                table: "ReviewCriteria");

            migrationBuilder.DropForeignKey(
                name: "FK_Reviews_Partners_PartnerId",
                table: "Reviews");

            migrationBuilder.DropForeignKey(
                name: "FK_Sites_Partners_PartnerId",
                table: "Sites");

            migrationBuilder.RenameColumn(
                name: "PartnerId",
                table: "Sites",
                newName: "WorkspaceId");

            migrationBuilder.RenameIndex(
                name: "IX_Sites_PartnerId",
                table: "Sites",
                newName: "IX_Sites_WorkspaceId");

            migrationBuilder.RenameColumn(
                name: "PartnerId",
                table: "Reviews",
                newName: "WorkspaceId");

            migrationBuilder.RenameIndex(
                name: "IX_Reviews_PartnerId",
                table: "Reviews",
                newName: "IX_Reviews_WorkspaceId");

            migrationBuilder.RenameColumn(
                name: "PartnerId",
                table: "ReviewCriteria",
                newName: "WorkspaceId");

            migrationBuilder.RenameIndex(
                name: "IX_ReviewCriteria_PartnerId",
                table: "ReviewCriteria",
                newName: "IX_ReviewCriteria_WorkspaceId");

            migrationBuilder.RenameColumn(
                name: "PartnerId",
                table: "Properties",
                newName: "WorkspaceId");

            migrationBuilder.RenameIndex(
                name: "IX_Properties_PartnerId_Slug",
                table: "Properties",
                newName: "IX_Properties_WorkspaceId_Slug");

            migrationBuilder.RenameIndex(
                name: "IX_Properties_PartnerId",
                table: "Properties",
                newName: "IX_Properties_WorkspaceId");

            migrationBuilder.RenameColumn(
                name: "PartnerId",
                table: "PriceRules",
                newName: "WorkspaceId");

            migrationBuilder.RenameIndex(
                name: "IX_PriceRules_PartnerId",
                table: "PriceRules",
                newName: "IX_PriceRules_WorkspaceId");

            migrationBuilder.RenameColumn(
                name: "PartnerId",
                table: "Pages",
                newName: "WorkspaceId");

            migrationBuilder.RenameIndex(
                name: "IX_Pages_PartnerId_Slug",
                table: "Pages",
                newName: "IX_Pages_WorkspaceId_Slug");

            migrationBuilder.RenameColumn(
                name: "PartnerId",
                table: "HostUnits",
                newName: "WorkspaceId");

            migrationBuilder.RenameIndex(
                name: "IX_HostUnits_PartnerId",
                table: "HostUnits",
                newName: "IX_HostUnits_WorkspaceId");

            migrationBuilder.RenameColumn(
                name: "PartnerId",
                table: "EmailTemplates",
                newName: "WorkspaceId");

            migrationBuilder.RenameIndex(
                name: "IX_EmailTemplates_PartnerId_Type",
                table: "EmailTemplates",
                newName: "IX_EmailTemplates_WorkspaceId_Type");

            migrationBuilder.RenameColumn(
                name: "PartnerId",
                table: "DayPrices",
                newName: "WorkspaceId");

            migrationBuilder.RenameIndex(
                name: "IX_DayPrices_PartnerId",
                table: "DayPrices",
                newName: "IX_DayPrices_WorkspaceId");

            migrationBuilder.RenameColumn(
                name: "PartnerId",
                table: "CalendarBlocks",
                newName: "WorkspaceId");

            migrationBuilder.RenameIndex(
                name: "IX_CalendarBlocks_PartnerId",
                table: "CalendarBlocks",
                newName: "IX_CalendarBlocks_WorkspaceId");

            migrationBuilder.RenameColumn(
                name: "PartnerId",
                table: "Bookings",
                newName: "WorkspaceId");

            migrationBuilder.RenameIndex(
                name: "IX_Bookings_PartnerId",
                table: "Bookings",
                newName: "IX_Bookings_WorkspaceId");

            migrationBuilder.RenameColumn(
                name: "PartnerId",
                table: "BedTypes",
                newName: "WorkspaceId");

            migrationBuilder.RenameIndex(
                name: "IX_BedTypes_PartnerId",
                table: "BedTypes",
                newName: "IX_BedTypes_WorkspaceId");

            migrationBuilder.RenameColumn(
                name: "PartnerId",
                table: "AvailabilityRules",
                newName: "WorkspaceId");

            migrationBuilder.RenameIndex(
                name: "IX_AvailabilityRules_PartnerId",
                table: "AvailabilityRules",
                newName: "IX_AvailabilityRules_WorkspaceId");

            migrationBuilder.RenameColumn(
                name: "PartnerId",
                table: "Apartments",
                newName: "WorkspaceId");

            migrationBuilder.RenameIndex(
                name: "IX_Apartments_PartnerId",
                table: "Apartments",
                newName: "IX_Apartments_WorkspaceId");

            migrationBuilder.CreateTable(
                name: "Workspaces",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    PartnerId = table.Column<int>(type: "int", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    Slug = table.Column<string>(type: "nvarchar(60)", maxLength: 60, nullable: true),
                    ReviewsEnabled = table.Column<bool>(type: "bit", nullable: false),
                    IsActive = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Workspaces", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Workspaces_Partners_PartnerId",
                        column: x => x.PartnerId,
                        principalTable: "Partners",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Workspaces_PartnerId",
                table: "Workspaces",
                column: "PartnerId");

            migrationBuilder.CreateIndex(
                name: "IX_Workspaces_Slug",
                table: "Workspaces",
                column: "Slug",
                unique: true,
                filter: "[Slug] IS NOT NULL");

            // Minden meglévő Partnerhez pontosan egy Workspace jön létre, MEGEGYEZŐ Id-val
            // (IDENTITY_INSERT) — mivel a fenti RenameColumn-ok az eddigi PartnerId ÉRTÉKEKET
            // (nem a jelentésüket) őrizték meg WorkspaceId néven minden táblán, az azonos Id
            // választásával ezek az értékek rögtön helyesen az új Workspace sorra mutatnak,
            // külön UPDATE-es visszatöltés nélkül.
            migrationBuilder.Sql(@"
                SET IDENTITY_INSERT [Workspaces] ON;
                INSERT INTO [Workspaces] ([Id], [PartnerId], [Name], [Slug], [ReviewsEnabled], [IsActive], [CreatedAtUtc])
                SELECT [Id], [Id], COALESCE([DisplayName], N'Saját munkaterület'), [Slug], [ReviewsEnabled], 1, [CreatedAtUtc]
                FROM [Partners];
                SET IDENTITY_INSERT [Workspaces] OFF;
                DECLARE @maxWorkspaceId int = (SELECT ISNULL(MAX([Id]), 0) FROM [Workspaces]);
                DECLARE @reseedSql nvarchar(200) = N'DBCC CHECKIDENT (''Workspaces'', RESEED, ' + CAST(@maxWorkspaceId AS nvarchar(20)) + N')';
                EXEC sp_executesql @reseedSql;
            ");

            migrationBuilder.DropIndex(
                name: "IX_Partners_Slug",
                table: "Partners");

            migrationBuilder.DropColumn(
                name: "ReviewsEnabled",
                table: "Partners");

            migrationBuilder.DropColumn(
                name: "Slug",
                table: "Partners");

            migrationBuilder.AddForeignKey(
                name: "FK_Apartments_Workspaces_WorkspaceId",
                table: "Apartments",
                column: "WorkspaceId",
                principalTable: "Workspaces",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_AvailabilityRules_Workspaces_WorkspaceId",
                table: "AvailabilityRules",
                column: "WorkspaceId",
                principalTable: "Workspaces",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Bookings_Workspaces_WorkspaceId",
                table: "Bookings",
                column: "WorkspaceId",
                principalTable: "Workspaces",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_CalendarBlocks_Workspaces_WorkspaceId",
                table: "CalendarBlocks",
                column: "WorkspaceId",
                principalTable: "Workspaces",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_DayPrices_Workspaces_WorkspaceId",
                table: "DayPrices",
                column: "WorkspaceId",
                principalTable: "Workspaces",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_EmailTemplates_Workspaces_WorkspaceId",
                table: "EmailTemplates",
                column: "WorkspaceId",
                principalTable: "Workspaces",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_HostUnits_Workspaces_WorkspaceId",
                table: "HostUnits",
                column: "WorkspaceId",
                principalTable: "Workspaces",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Pages_Workspaces_WorkspaceId",
                table: "Pages",
                column: "WorkspaceId",
                principalTable: "Workspaces",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_PriceRules_Workspaces_WorkspaceId",
                table: "PriceRules",
                column: "WorkspaceId",
                principalTable: "Workspaces",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Properties_Workspaces_WorkspaceId",
                table: "Properties",
                column: "WorkspaceId",
                principalTable: "Workspaces",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_ReviewCriteria_Workspaces_WorkspaceId",
                table: "ReviewCriteria",
                column: "WorkspaceId",
                principalTable: "Workspaces",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Reviews_Workspaces_WorkspaceId",
                table: "Reviews",
                column: "WorkspaceId",
                principalTable: "Workspaces",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Sites_Workspaces_WorkspaceId",
                table: "Sites",
                column: "WorkspaceId",
                principalTable: "Workspaces",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Apartments_Workspaces_WorkspaceId",
                table: "Apartments");

            migrationBuilder.DropForeignKey(
                name: "FK_AvailabilityRules_Workspaces_WorkspaceId",
                table: "AvailabilityRules");

            migrationBuilder.DropForeignKey(
                name: "FK_Bookings_Workspaces_WorkspaceId",
                table: "Bookings");

            migrationBuilder.DropForeignKey(
                name: "FK_CalendarBlocks_Workspaces_WorkspaceId",
                table: "CalendarBlocks");

            migrationBuilder.DropForeignKey(
                name: "FK_DayPrices_Workspaces_WorkspaceId",
                table: "DayPrices");

            migrationBuilder.DropForeignKey(
                name: "FK_EmailTemplates_Workspaces_WorkspaceId",
                table: "EmailTemplates");

            migrationBuilder.DropForeignKey(
                name: "FK_HostUnits_Workspaces_WorkspaceId",
                table: "HostUnits");

            migrationBuilder.DropForeignKey(
                name: "FK_Pages_Workspaces_WorkspaceId",
                table: "Pages");

            migrationBuilder.DropForeignKey(
                name: "FK_PriceRules_Workspaces_WorkspaceId",
                table: "PriceRules");

            migrationBuilder.DropForeignKey(
                name: "FK_Properties_Workspaces_WorkspaceId",
                table: "Properties");

            migrationBuilder.DropForeignKey(
                name: "FK_ReviewCriteria_Workspaces_WorkspaceId",
                table: "ReviewCriteria");

            migrationBuilder.DropForeignKey(
                name: "FK_Reviews_Workspaces_WorkspaceId",
                table: "Reviews");

            migrationBuilder.DropForeignKey(
                name: "FK_Sites_Workspaces_WorkspaceId",
                table: "Sites");

            migrationBuilder.DropTable(
                name: "Workspaces");

            migrationBuilder.RenameColumn(
                name: "WorkspaceId",
                table: "Sites",
                newName: "PartnerId");

            migrationBuilder.RenameIndex(
                name: "IX_Sites_WorkspaceId",
                table: "Sites",
                newName: "IX_Sites_PartnerId");

            migrationBuilder.RenameColumn(
                name: "WorkspaceId",
                table: "Reviews",
                newName: "PartnerId");

            migrationBuilder.RenameIndex(
                name: "IX_Reviews_WorkspaceId",
                table: "Reviews",
                newName: "IX_Reviews_PartnerId");

            migrationBuilder.RenameColumn(
                name: "WorkspaceId",
                table: "ReviewCriteria",
                newName: "PartnerId");

            migrationBuilder.RenameIndex(
                name: "IX_ReviewCriteria_WorkspaceId",
                table: "ReviewCriteria",
                newName: "IX_ReviewCriteria_PartnerId");

            migrationBuilder.RenameColumn(
                name: "WorkspaceId",
                table: "Properties",
                newName: "PartnerId");

            migrationBuilder.RenameIndex(
                name: "IX_Properties_WorkspaceId_Slug",
                table: "Properties",
                newName: "IX_Properties_PartnerId_Slug");

            migrationBuilder.RenameIndex(
                name: "IX_Properties_WorkspaceId",
                table: "Properties",
                newName: "IX_Properties_PartnerId");

            migrationBuilder.RenameColumn(
                name: "WorkspaceId",
                table: "PriceRules",
                newName: "PartnerId");

            migrationBuilder.RenameIndex(
                name: "IX_PriceRules_WorkspaceId",
                table: "PriceRules",
                newName: "IX_PriceRules_PartnerId");

            migrationBuilder.RenameColumn(
                name: "WorkspaceId",
                table: "Pages",
                newName: "PartnerId");

            migrationBuilder.RenameIndex(
                name: "IX_Pages_WorkspaceId_Slug",
                table: "Pages",
                newName: "IX_Pages_PartnerId_Slug");

            migrationBuilder.RenameColumn(
                name: "WorkspaceId",
                table: "HostUnits",
                newName: "PartnerId");

            migrationBuilder.RenameIndex(
                name: "IX_HostUnits_WorkspaceId",
                table: "HostUnits",
                newName: "IX_HostUnits_PartnerId");

            migrationBuilder.RenameColumn(
                name: "WorkspaceId",
                table: "EmailTemplates",
                newName: "PartnerId");

            migrationBuilder.RenameIndex(
                name: "IX_EmailTemplates_WorkspaceId_Type",
                table: "EmailTemplates",
                newName: "IX_EmailTemplates_PartnerId_Type");

            migrationBuilder.RenameColumn(
                name: "WorkspaceId",
                table: "DayPrices",
                newName: "PartnerId");

            migrationBuilder.RenameIndex(
                name: "IX_DayPrices_WorkspaceId",
                table: "DayPrices",
                newName: "IX_DayPrices_PartnerId");

            migrationBuilder.RenameColumn(
                name: "WorkspaceId",
                table: "CalendarBlocks",
                newName: "PartnerId");

            migrationBuilder.RenameIndex(
                name: "IX_CalendarBlocks_WorkspaceId",
                table: "CalendarBlocks",
                newName: "IX_CalendarBlocks_PartnerId");

            migrationBuilder.RenameColumn(
                name: "WorkspaceId",
                table: "Bookings",
                newName: "PartnerId");

            migrationBuilder.RenameIndex(
                name: "IX_Bookings_WorkspaceId",
                table: "Bookings",
                newName: "IX_Bookings_PartnerId");

            migrationBuilder.RenameColumn(
                name: "WorkspaceId",
                table: "BedTypes",
                newName: "PartnerId");

            migrationBuilder.RenameIndex(
                name: "IX_BedTypes_WorkspaceId",
                table: "BedTypes",
                newName: "IX_BedTypes_PartnerId");

            migrationBuilder.RenameColumn(
                name: "WorkspaceId",
                table: "AvailabilityRules",
                newName: "PartnerId");

            migrationBuilder.RenameIndex(
                name: "IX_AvailabilityRules_WorkspaceId",
                table: "AvailabilityRules",
                newName: "IX_AvailabilityRules_PartnerId");

            migrationBuilder.RenameColumn(
                name: "WorkspaceId",
                table: "Apartments",
                newName: "PartnerId");

            migrationBuilder.RenameIndex(
                name: "IX_Apartments_WorkspaceId",
                table: "Apartments",
                newName: "IX_Apartments_PartnerId");

            migrationBuilder.AddColumn<bool>(
                name: "ReviewsEnabled",
                table: "Partners",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "Slug",
                table: "Partners",
                type: "nvarchar(60)",
                maxLength: 60,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Partners_Slug",
                table: "Partners",
                column: "Slug",
                unique: true,
                filter: "[Slug] IS NOT NULL");

            migrationBuilder.AddForeignKey(
                name: "FK_Apartments_Partners_PartnerId",
                table: "Apartments",
                column: "PartnerId",
                principalTable: "Partners",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_AvailabilityRules_Partners_PartnerId",
                table: "AvailabilityRules",
                column: "PartnerId",
                principalTable: "Partners",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Bookings_Partners_PartnerId",
                table: "Bookings",
                column: "PartnerId",
                principalTable: "Partners",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_CalendarBlocks_Partners_PartnerId",
                table: "CalendarBlocks",
                column: "PartnerId",
                principalTable: "Partners",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_DayPrices_Partners_PartnerId",
                table: "DayPrices",
                column: "PartnerId",
                principalTable: "Partners",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_EmailTemplates_Partners_PartnerId",
                table: "EmailTemplates",
                column: "PartnerId",
                principalTable: "Partners",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_HostUnits_Partners_PartnerId",
                table: "HostUnits",
                column: "PartnerId",
                principalTable: "Partners",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Pages_Partners_PartnerId",
                table: "Pages",
                column: "PartnerId",
                principalTable: "Partners",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_PriceRules_Partners_PartnerId",
                table: "PriceRules",
                column: "PartnerId",
                principalTable: "Partners",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Properties_Partners_PartnerId",
                table: "Properties",
                column: "PartnerId",
                principalTable: "Partners",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_ReviewCriteria_Partners_PartnerId",
                table: "ReviewCriteria",
                column: "PartnerId",
                principalTable: "Partners",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Reviews_Partners_PartnerId",
                table: "Reviews",
                column: "PartnerId",
                principalTable: "Partners",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            migrationBuilder.AddForeignKey(
                name: "FK_Sites_Partners_PartnerId",
                table: "Sites",
                column: "PartnerId",
                principalTable: "Partners",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
