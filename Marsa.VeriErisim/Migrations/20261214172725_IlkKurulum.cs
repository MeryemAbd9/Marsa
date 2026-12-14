using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Marsa.VeriErisim.Migrations
{
    /// <inheritdoc />
    public partial class IlkKurulum : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "Acenteler",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Ad = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Telefon = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Acenteler", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Ayarlar",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Anahtar = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    Deger = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    Aciklama = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Ayarlar", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Rihtimlar",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Numara = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Rihtimlar", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Tarifeler",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    UcretTuru = table.Column<int>(type: "int", nullable: false),
                    MinAgirlikTon = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: true),
                    MaxAgirlikTon = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: true),
                    BaslangicGunu = table.Column<int>(type: "int", nullable: true),
                    BitisGunu = table.Column<int>(type: "int", nullable: true),
                    BirimFiyatUsd = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    GecerlilikBaslangici = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Tarifeler", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Tuccarlar",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    AdSoyad = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Telefon = table.Column<string>(type: "nvarchar(max)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Tuccarlar", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "Gemiler",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Ad = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    SeferNo = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    BosAgirlikTon = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    YanasmaZamani = table.Column<DateTime>(type: "datetime2", nullable: false),
                    BosaltmaBitisZamani = table.Column<DateTime>(type: "datetime2", nullable: true),
                    AyrilisZamani = table.Column<DateTime>(type: "datetime2", nullable: true),
                    RihtimId = table.Column<int>(type: "int", nullable: false),
                    AcenteId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Gemiler", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Gemiler_Acenteler_AcenteId",
                        column: x => x.AcenteId,
                        principalTable: "Acenteler",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Gemiler_Rihtimlar_RihtimId",
                        column: x => x.RihtimId,
                        principalTable: "Rihtimlar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Kullanicilar",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    AdSoyad = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    KullaniciAdi = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    SifreHash = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Rol = table.Column<int>(type: "int", nullable: false),
                    AktifMi = table.Column<bool>(type: "bit", nullable: false),
                    TuccarId = table.Column<int>(type: "int", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Kullanicilar", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Kullanicilar_Tuccarlar_TuccarId",
                        column: x => x.TuccarId,
                        principalTable: "Tuccarlar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Araclar",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    SasiNo = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    Tur = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    Renk = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    AgirlikTon = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    DegerUsd = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    BosaltmaYontemi = table.Column<int>(type: "int", nullable: false),
                    SahaGirisZamani = table.Column<DateTime>(type: "datetime2", nullable: false),
                    SahaCikisZamani = table.Column<DateTime>(type: "datetime2", nullable: true),
                    Durum = table.Column<int>(type: "int", nullable: false),
                    GemiId = table.Column<int>(type: "int", nullable: false),
                    TuccarId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Araclar", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Araclar_Gemiler_GemiId",
                        column: x => x.GemiId,
                        principalTable: "Gemiler",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Araclar_Tuccarlar_TuccarId",
                        column: x => x.TuccarId,
                        principalTable: "Tuccarlar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "OdemeTalepleri",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TalepNo = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    DuzenlemeTarihi = table.Column<DateTime>(type: "datetime2", nullable: false),
                    ToplamUsd = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    Durum = table.Column<int>(type: "int", nullable: false),
                    TuccarId = table.Column<int>(type: "int", nullable: true),
                    AcenteId = table.Column<int>(type: "int", nullable: true),
                    GemiId = table.Column<int>(type: "int", nullable: true),
                    DuzenleyenKullaniciId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OdemeTalepleri", x => x.Id);
                    table.ForeignKey(
                        name: "FK_OdemeTalepleri_Acenteler_AcenteId",
                        column: x => x.AcenteId,
                        principalTable: "Acenteler",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_OdemeTalepleri_Gemiler_GemiId",
                        column: x => x.GemiId,
                        principalTable: "Gemiler",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_OdemeTalepleri_Kullanicilar_DuzenleyenKullaniciId",
                        column: x => x.DuzenleyenKullaniciId,
                        principalTable: "Kullanicilar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_OdemeTalepleri_Tuccarlar_TuccarId",
                        column: x => x.TuccarId,
                        principalTable: "Tuccarlar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "Makbuzlar",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MakbuzNo = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    OdemeTarihi = table.Column<DateTime>(type: "datetime2", nullable: false),
                    TutarUsd = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    OdemeTalebiId = table.Column<int>(type: "int", nullable: false),
                    TahsilEdenKullaniciId = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_Makbuzlar", x => x.Id);
                    table.ForeignKey(
                        name: "FK_Makbuzlar_Kullanicilar_TahsilEdenKullaniciId",
                        column: x => x.TahsilEdenKullaniciId,
                        principalTable: "Kullanicilar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_Makbuzlar_OdemeTalepleri_OdemeTalebiId",
                        column: x => x.OdemeTalebiId,
                        principalTable: "OdemeTalepleri",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "OdemeTalebiKalemleri",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    OdemeTalebiId = table.Column<int>(type: "int", nullable: false),
                    AracId = table.Column<int>(type: "int", nullable: true),
                    UcretTuru = table.Column<int>(type: "int", nullable: false),
                    Aciklama = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Miktar = table.Column<int>(type: "int", nullable: false),
                    BirimFiyatUsd = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false),
                    TutarUsd = table.Column<decimal>(type: "decimal(18,4)", precision: 18, scale: 4, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OdemeTalebiKalemleri", x => x.Id);
                    table.ForeignKey(
                        name: "FK_OdemeTalebiKalemleri_Araclar_AracId",
                        column: x => x.AracId,
                        principalTable: "Araclar",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_OdemeTalebiKalemleri_OdemeTalepleri_OdemeTalebiId",
                        column: x => x.OdemeTalebiId,
                        principalTable: "OdemeTalepleri",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_Araclar_GemiId",
                table: "Araclar",
                column: "GemiId");

            migrationBuilder.CreateIndex(
                name: "IX_Araclar_SasiNo",
                table: "Araclar",
                column: "SasiNo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Araclar_TuccarId",
                table: "Araclar",
                column: "TuccarId");

            migrationBuilder.CreateIndex(
                name: "IX_Ayarlar_Anahtar",
                table: "Ayarlar",
                column: "Anahtar",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Gemiler_AcenteId",
                table: "Gemiler",
                column: "AcenteId");

            migrationBuilder.CreateIndex(
                name: "IX_Gemiler_RihtimId",
                table: "Gemiler",
                column: "RihtimId");

            migrationBuilder.CreateIndex(
                name: "IX_Kullanicilar_KullaniciAdi",
                table: "Kullanicilar",
                column: "KullaniciAdi",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Kullanicilar_TuccarId",
                table: "Kullanicilar",
                column: "TuccarId");

            migrationBuilder.CreateIndex(
                name: "IX_Makbuzlar_MakbuzNo",
                table: "Makbuzlar",
                column: "MakbuzNo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Makbuzlar_OdemeTalebiId",
                table: "Makbuzlar",
                column: "OdemeTalebiId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_Makbuzlar_TahsilEdenKullaniciId",
                table: "Makbuzlar",
                column: "TahsilEdenKullaniciId");

            migrationBuilder.CreateIndex(
                name: "IX_OdemeTalebiKalemleri_AracId",
                table: "OdemeTalebiKalemleri",
                column: "AracId");

            migrationBuilder.CreateIndex(
                name: "IX_OdemeTalebiKalemleri_OdemeTalebiId",
                table: "OdemeTalebiKalemleri",
                column: "OdemeTalebiId");

            migrationBuilder.CreateIndex(
                name: "IX_OdemeTalepleri_AcenteId",
                table: "OdemeTalepleri",
                column: "AcenteId");

            migrationBuilder.CreateIndex(
                name: "IX_OdemeTalepleri_DuzenleyenKullaniciId",
                table: "OdemeTalepleri",
                column: "DuzenleyenKullaniciId");

            migrationBuilder.CreateIndex(
                name: "IX_OdemeTalepleri_GemiId",
                table: "OdemeTalepleri",
                column: "GemiId");

            migrationBuilder.CreateIndex(
                name: "IX_OdemeTalepleri_TalepNo",
                table: "OdemeTalepleri",
                column: "TalepNo",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_OdemeTalepleri_TuccarId",
                table: "OdemeTalepleri",
                column: "TuccarId");

            migrationBuilder.CreateIndex(
                name: "IX_Rihtimlar_Numara",
                table: "Rihtimlar",
                column: "Numara",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "Ayarlar");

            migrationBuilder.DropTable(
                name: "Makbuzlar");

            migrationBuilder.DropTable(
                name: "OdemeTalebiKalemleri");

            migrationBuilder.DropTable(
                name: "Tarifeler");

            migrationBuilder.DropTable(
                name: "Araclar");

            migrationBuilder.DropTable(
                name: "OdemeTalepleri");

            migrationBuilder.DropTable(
                name: "Gemiler");

            migrationBuilder.DropTable(
                name: "Kullanicilar");

            migrationBuilder.DropTable(
                name: "Acenteler");

            migrationBuilder.DropTable(
                name: "Rihtimlar");

            migrationBuilder.DropTable(
                name: "Tuccarlar");
        }
    }
}
