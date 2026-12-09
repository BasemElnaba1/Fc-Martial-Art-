using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FCStore.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddFullFooterEditing : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "FooterCatalogHeading",
                table: "StoreSettings",
                type: "TEXT",
                maxLength: 80,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "FooterCatalogLinks",
                table: "StoreSettings",
                type: "TEXT",
                maxLength: 2000,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "FooterClientCareHeading",
                table: "StoreSettings",
                type: "TEXT",
                maxLength: 80,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "FooterClientCareLinks",
                table: "StoreSettings",
                type: "TEXT",
                maxLength: 2000,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "FooterPaymentBadges",
                table: "StoreSettings",
                type: "TEXT",
                maxLength: 300,
                nullable: false,
                defaultValue: "");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "FooterCatalogHeading",
                table: "StoreSettings");

            migrationBuilder.DropColumn(
                name: "FooterCatalogLinks",
                table: "StoreSettings");

            migrationBuilder.DropColumn(
                name: "FooterClientCareHeading",
                table: "StoreSettings");

            migrationBuilder.DropColumn(
                name: "FooterClientCareLinks",
                table: "StoreSettings");

            migrationBuilder.DropColumn(
                name: "FooterPaymentBadges",
                table: "StoreSettings");
        }
    }
}
