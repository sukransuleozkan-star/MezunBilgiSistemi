using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MezunBilgiSistemi.Migrations
{
    /// <inheritdoc />
    public partial class SoftDeleteEkle : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "DeletedAt",
                table: "Kullanicilar",
                type: "datetime2",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "IsDeleted",
                table: "Kullanicilar",
                type: "bit",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "DeletedAt",
                table: "Kullanicilar");

            migrationBuilder.DropColumn(
                name: "IsDeleted",
                table: "Kullanicilar");
        }
    }
}
