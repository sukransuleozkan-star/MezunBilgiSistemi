using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MezunBilgiSistemi.Migrations
{
    /// <inheritdoc />
    public partial class AddSoftDelete : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_Kullanicilar_IsDeleted",
                table: "Kullanicilar",
                column: "IsDeleted");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Kullanicilar_IsDeleted",
                table: "Kullanicilar");
        }
    }
}
