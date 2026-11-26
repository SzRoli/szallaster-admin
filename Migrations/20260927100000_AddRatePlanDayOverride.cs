using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using foglalas.Data;

#nullable disable

namespace foglalas.Migrations
{
    /// <summary>
    /// A naptár tömeges árszerkesztéséből jövő napi felülírások jelölése a RatePlans táblán
    /// (<see cref="Models.RatePlan.IsDayOverride"/>).
    /// </summary>
    [DbContext(typeof(AppDbContext))]
    [Migration("20260927100000_AddRatePlanDayOverride")]
    public partial class AddRatePlanDayOverride : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsDayOverride",
                table: "RatePlans",
                type: "bit",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IsDayOverride",
                table: "RatePlans");
        }
    }
}
