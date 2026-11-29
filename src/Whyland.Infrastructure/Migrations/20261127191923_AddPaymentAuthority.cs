using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Whyland.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddPaymentAuthority : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Authority",
                schema: "commerce",
                table: "Payments",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Payments_Authority",
                schema: "commerce",
                table: "Payments",
                column: "Authority",
                unique: true,
                filter: "\"Authority\" IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Payments_Authority",
                schema: "commerce",
                table: "Payments");

            migrationBuilder.DropColumn(
                name: "Authority",
                schema: "commerce",
                table: "Payments");
        }
    }
}
