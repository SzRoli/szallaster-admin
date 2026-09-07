using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace foglalas.Migrations
{
    /// <inheritdoc />
    public partial class BasicPlanCommission3Percent : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "SubscriptionPlans",
                keyColumn: "Id",
                keyValue: 1,
                columns: new[] { "CommissionPercent", "Description" },
                values: new object[] { 3m, "Ingyenes, korlátlan ideig — a foglalások árbevételéből 3% jutalékkal." });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "SubscriptionPlans",
                keyColumn: "Id",
                keyValue: 1,
                columns: new[] { "CommissionPercent", "Description" },
                values: new object[] { 5m, "Ingyenes, korlátlan ideig — a foglalások árbevételéből 5% jutalékkal." });
        }
    }
}
