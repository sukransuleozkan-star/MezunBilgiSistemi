using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MezunBilgiSistemi.Migrations
{
    /// <inheritdoc />
    public partial class ReddetmeSebebiEkle : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ReddetmeSebebi",
                table: "Kullanicilar",
                type: "nvarchar(max)",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ReddetmeSebebi",
                table: "Kullanicilar");
        }
    }
}
