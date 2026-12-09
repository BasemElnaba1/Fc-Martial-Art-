using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FCStore.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddFooterSettings : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "FooterConnectHeading",
                table: "StoreSettings",
                type: "TEXT",
                maxLength: 80,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "FooterCopyrightText",
                table: "StoreSettings",
                type: "TEXT",
                maxLength: 200,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<string>(
                name: "FooterDescription",
                table: "StoreSettings",
                type: "TEXT",
                maxLength: 600,
                nullable: false,
                defaultValue: "");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "FooterConnectHeading",
                table: "StoreSettings");

            migrationBuilder.DropColumn(
                name: "FooterCopyrightText",
                table: "StoreSettings");

            migrationBuilder.DropColumn(
                name: "FooterDescription",
                table: "StoreSettings");
        }
    }
}
