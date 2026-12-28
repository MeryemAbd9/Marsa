using Marsa.VeriErisim.Enumlar;
using Marsa.VeriErisim.Sabitler;
using Marsa.VeriErisim.Varliklar;
using Microsoft.EntityFrameworkCore;

namespace Marsa.VeriErisim;

/// <summary>
/// Veritabanı ilk oluşturulduğunda eklenen başlangıç verileri.
/// DİKKAT: Fiyatlar örnektir, gerçek tarife değildir.
/// </summary>
public static class BaslangicVerisi
{
    private static readonly DateTime Baslangic = new DateTime(2026, 1, 1);

    public static void Ekle(ModelBuilder modelBuilder)
    {
        RihtimlariEkle(modelBuilder);
        AyarlariEkle(modelBuilder);
        TarifeleriEkle(modelBuilder);
    }

    private static void RihtimlariEkle(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Rihtim>().HasData(
            new Rihtim { Id = 1, Numara = 9 },
            new Rihtim { Id = 2, Numara = 14 }
        );
    }

    private static void AyarlariEkle(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Ayar>().HasData(
            new Ayar { Id = 1, Anahtar = AyarAnahtarlari.RihtimTonBasinaUcret, Deger = 0.06m, Aciklama = "Rıhtım ücreti: ton başına günlük USD" },
            new Ayar { Id = 2, Anahtar = AyarAnahtarlari.BosaltmaSonrasiMuhletSaat, Deger = 3m, Aciklama = "Boşaltma bittikten sonra ücretsiz süre (saat)" },
            new Ayar { Id = 3, Anahtar = AyarAnahtarlari.MuzaafCarpani, Deger = 2m, Aciklama = "Gecikme 5 güne kadar: çarpan" },
            new Ayar { Id = 4, Anahtar = AyarAnahtarlari.TripleCarpani, Deger = 3m, Aciklama = "Gecikme 5 günü geçerse: tüm günler için çarpan" },
            new Ayar { Id = 5, Anahtar = AyarAnahtarlari.TripleGunEsigi, Deger = 5m, Aciklama = "Triple başlaması için gecikme gün eşiği" },
            new Ayar { Id = 6, Anahtar = AyarAnahtarlari.MuafiyetGunu, Deger = 10m, Aciklama = "Araç bu sürede çıkarsa ardiye alınmaz (gün)" },
            new Ayar { Id = 7, Anahtar = AyarAnahtarlari.CezaliMuafiyetGunu, Deger = 5m, Aciklama = "Araç 10 günü geçerse muafiyet bu güne düşer" },
            new Ayar { Id = 8, Anahtar = AyarAnahtarlari.DegerTavanOrani, Deger = 0.5m, Aciklama = "Toplam ücret araç değerinin bu oranını geçemez" },
            new Ayar { Id = 9, Anahtar = AyarAnahtarlari.AzamiSahaGunu, Deger = 180m, Aciklama = "Bu günden sonra araç limana devredilir" },
            new Ayar { Id = 10, Anahtar = AyarAnahtarlari.AsistanUyariGunu, Deger = 15m, Aciklama = "Asistan: azami saha süresine bu kadar gün kalan araç uyarılır" }
        );
    }

    private static void TarifeleriEkle(ModelBuilder modelBuilder)
    {
        // Ağırlık aralığı: MinAgirlikTon < ağırlık <= MaxAgirlikTon
        // MaxAgirlikTon = null ise "ve üzeri" demektir.
        modelBuilder.Entity<Tarife>().HasData(
            // Boşaltma (mekanizmayla)
            new Tarife { Id = 1, UcretTuru = UcretTuru.Bosaltma, MinAgirlikTon = 0m, MaxAgirlikTon = 2m, BirimFiyatUsd = 75m, GecerlilikBaslangici = Baslangic },
            new Tarife { Id = 2, UcretTuru = UcretTuru.Bosaltma, MinAgirlikTon = 2m, MaxAgirlikTon = 10m, BirimFiyatUsd = 125m, GecerlilikBaslangici = Baslangic },
            new Tarife { Id = 3, UcretTuru = UcretTuru.Bosaltma, MinAgirlikTon = 10m, MaxAgirlikTon = null, BirimFiyatUsd = 187.5m, GecerlilikBaslangici = Baslangic },

            // Garaj (ilk 10 gün)
            new Tarife { Id = 4, UcretTuru = UcretTuru.Garaj, MinAgirlikTon = 0m, MaxAgirlikTon = 2m, BirimFiyatUsd = 42.7m, GecerlilikBaslangici = Baslangic },
            new Tarife { Id = 5, UcretTuru = UcretTuru.Garaj, MinAgirlikTon = 2m, MaxAgirlikTon = 10m, BirimFiyatUsd = 112.5m, GecerlilikBaslangici = Baslangic },
            new Tarife { Id = 6, UcretTuru = UcretTuru.Garaj, MinAgirlikTon = 10m, MaxAgirlikTon = null, BirimFiyatUsd = 237.5m, GecerlilikBaslangici = Baslangic },

            // Ardiye (günlük, ağırlıktan bağımsız)
            new Tarife { Id = 7, UcretTuru = UcretTuru.Ardiye, BaslangicGunu = 1, BitisGunu = 30, BirimFiyatUsd = 2.76m, GecerlilikBaslangici = Baslangic },
            new Tarife { Id = 8, UcretTuru = UcretTuru.Ardiye, BaslangicGunu = 31, BitisGunu = null, BirimFiyatUsd = 3.5m, GecerlilikBaslangici = Baslangic }
        );
    }
}