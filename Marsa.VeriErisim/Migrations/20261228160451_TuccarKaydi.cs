using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Marsa.VeriErisim.Migrations
{
    /// <summary>
    /// Tüccar kaydı ve şifre sıfırlama: Tuccarlar.VergiKimlikNo (doluysa benzersiz), Kullanicilar.Durum
    /// (AktifMi yerine), SifreDegistirmeli ve SifreTalebiZamani.
    /// EF, AktifMi sütununu SifreDegistirmeli olarak yeniden adlandırmak istemişti; bu yanlış olurdu
    /// (bütün aktif hesaplar "şifre değiştirmeli" olurdu). Bu yüzden elle yazıldı: eski değer Durum'a çevrilir.
    /// </summary>
    public partial class TuccarKaydi : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "VergiKimlikNo",
                table: "Tuccarlar",
                type: "nvarchar(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Tuccarlar_VergiKimlikNo",
                table: "Tuccarlar",
                column: "VergiKimlikNo",
                unique: true,
                filter: "[VergiKimlikNo] IS NOT NULL");

            // Durum: 1 = Aktif, 2 = Pasif (HesapDurumu)
            migrationBuilder.AddColumn<int>(
                name: "Durum",
                table: "Kullanicilar",
                type: "int",
                nullable: false,
                defaultValue: 1);

            // EXEC: yeni eklenen sütun, komut çalışırken derlensin (aynı SQL toplu işinde de hata vermesin)
            migrationBuilder.Sql("EXEC(N'UPDATE Kullanicilar SET Durum = CASE WHEN AktifMi = 1 THEN 1 ELSE 2 END')");

            migrationBuilder.DropColumn(
                name: "AktifMi",
                table: "Kullanicilar");

            // Mevcut hesapların şifresini kullanıcıların kendisi belirledi: değiştirmeleri gerekmez
            migrationBuilder.AddColumn<bool>(
                name: "SifreDegistirmeli",
                table: "Kullanicilar",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTime>(
                name: "SifreTalebiZamani",
                table: "Kullanicilar",
                type: "datetime2",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "AktifMi",
                table: "Kullanicilar",
                type: "bit",
                nullable: false,
                defaultValue: false);

            // Sadece Aktif hesaplar aktif kalır; onay bekleyen ve reddedilenler pasif olur
            migrationBuilder.Sql("EXEC(N'UPDATE Kullanicilar SET AktifMi = CASE WHEN Durum = 1 THEN 1 ELSE 0 END')");

            migrationBuilder.DropColumn(
                name: "Durum",
                table: "Kullanicilar");

            migrationBuilder.DropColumn(
                name: "SifreDegistirmeli",
                table: "Kullanicilar");

            migrationBuilder.DropColumn(
                name: "SifreTalebiZamani",
                table: "Kullanicilar");

            migrationBuilder.DropIndex(
                name: "IX_Tuccarlar_VergiKimlikNo",
                table: "Tuccarlar");

            migrationBuilder.DropColumn(
                name: "VergiKimlikNo",
                table: "Tuccarlar");
        }
    }
}
