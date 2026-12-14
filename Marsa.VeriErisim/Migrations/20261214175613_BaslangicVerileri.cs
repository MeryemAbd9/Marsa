using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace Marsa.VeriErisim.Migrations
{
    /// <inheritdoc />
    public partial class BaslangicVerileri : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.InsertData(
                table: "Ayarlar",
                columns: new[] { "Id", "Aciklama", "Anahtar", "Deger" },
                values: new object[,]
                {
                    { 1, "Rıhtım ücreti: ton başına günlük USD", "RihtimTonBasinaUcret", 0.06m },
                    { 2, "Boşaltma bittikten sonra ücretsiz süre (saat)", "BosaltmaSonrasiMuhletSaat", 3m },
                    { 3, "Gecikme 5 güne kadar: çarpan", "MuzaafCarpani", 2m },
                    { 4, "Gecikme 5 günü geçerse: tüm günler için çarpan", "TripleCarpani", 3m },
                    { 5, "Triple başlaması için gecikme gün eşiği", "TripleGunEsigi", 5m },
                    { 6, "Araç bu sürede çıkarsa ardiye alınmaz (gün)", "MuafiyetGunu", 10m },
                    { 7, "Araç 10 günü geçerse muafiyet bu güne düşer", "CezaliMuafiyetGunu", 5m },
                    { 8, "Toplam ücret araç değerinin bu oranını geçemez", "DegerTavanOrani", 0.5m },
                    { 9, "Bu günden sonra araç limana devredilir", "AzamiSahaGunu", 180m }
                });

            migrationBuilder.InsertData(
                table: "Rihtimlar",
                columns: new[] { "Id", "Numara" },
                values: new object[,]
                {
                    { 1, 9 },
                    { 2, 14 }
                });

            migrationBuilder.InsertData(
                table: "Tarifeler",
                columns: new[] { "Id", "BaslangicGunu", "BirimFiyatUsd", "BitisGunu", "GecerlilikBaslangici", "MaxAgirlikTon", "MinAgirlikTon", "UcretTuru" },
                values: new object[,]
                {
                    { 1, null, 75m, null, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), 2m, 0m, 1 },
                    { 2, null, 125m, null, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), 10m, 2m, 1 },
                    { 3, null, 187.5m, null, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), null, 10m, 1 },
                    { 4, null, 42.7m, null, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), 2m, 0m, 2 },
                    { 5, null, 112.5m, null, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), 10m, 2m, 2 },
                    { 6, null, 237.5m, null, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), null, 10m, 2 },
                    { 7, 1, 2.76m, 30, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), null, null, 3 },
                    { 8, 31, 3.5m, null, new DateTime(2026, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified), null, null, 3 }
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "Ayarlar",
                keyColumn: "Id",
                keyValue: 1);

            migrationBuilder.DeleteData(
                table: "Ayarlar",
                keyColumn: "Id",
                keyValue: 2);

            migrationBuilder.DeleteData(
                table: "Ayarlar",
                keyColumn: "Id",
                keyValue: 3);

            migrationBuilder.DeleteData(
                table: "Ayarlar",
                keyColumn: "Id",
                keyValue: 4);

            migrationBuilder.DeleteData(
                table: "Ayarlar",
                keyColumn: "Id",
                keyValue: 5);

            migrationBuilder.DeleteData(
                table: "Ayarlar",
                keyColumn: "Id",
                keyValue: 6);

            migrationBuilder.DeleteData(
                table: "Ayarlar",
                keyColumn: "Id",
                keyValue: 7);

            migrationBuilder.DeleteData(
                table: "Ayarlar",
                keyColumn: "Id",
                keyValue: 8);

            migrationBuilder.DeleteData(
                table: "Ayarlar",
                keyColumn: "Id",
                keyValue: 9);

            migrationBuilder.DeleteData(
                table: "Rihtimlar",
                keyColumn: "Id",
                keyValue: 1);

            migrationBuilder.DeleteData(
                table: "Rihtimlar",
                keyColumn: "Id",
                keyValue: 2);

            migrationBuilder.DeleteData(
                table: "Tarifeler",
                keyColumn: "Id",
                keyValue: 1);

            migrationBuilder.DeleteData(
                table: "Tarifeler",
                keyColumn: "Id",
                keyValue: 2);

            migrationBuilder.DeleteData(
                table: "Tarifeler",
                keyColumn: "Id",
                keyValue: 3);

            migrationBuilder.DeleteData(
                table: "Tarifeler",
                keyColumn: "Id",
                keyValue: 4);

            migrationBuilder.DeleteData(
                table: "Tarifeler",
                keyColumn: "Id",
                keyValue: 5);

            migrationBuilder.DeleteData(
                table: "Tarifeler",
                keyColumn: "Id",
                keyValue: 6);

            migrationBuilder.DeleteData(
                table: "Tarifeler",
                keyColumn: "Id",
                keyValue: 7);

            migrationBuilder.DeleteData(
                table: "Tarifeler",
                keyColumn: "Id",
                keyValue: 8);
        }
    }
}
