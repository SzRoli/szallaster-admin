using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace foglalas.Migrations
{
    /// <inheritdoc />
    public partial class AddSubscriptionStripeStatus : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "StripeStatus",
                table: "Subscriptions",
                type: "nvarchar(30)",
                maxLength: 30,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "StripeStatus",
                table: "Subscriptions");
        }
    }
}
