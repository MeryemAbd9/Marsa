using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Marsa.VeriErisim.Migrations
{
    /// <inheritdoc />
    public partial class AsistanUyariGunu : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                table: "Ayarlar",
                columns: new[] { "Id", "Aciklama", "Anahtar", "Deger" },
                values: new object[] { 10, "Asistan: azami saha süresine bu kadar gün kalan araç uyarılır", "AsistanUyariGunu", 15m });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "Ayarlar",
                keyColumn: "Id",
                keyValue: 10);
        }
    }
}
