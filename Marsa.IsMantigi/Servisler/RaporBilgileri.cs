namespace Marsa.IsMantigi.Servisler;

/// <summary>
/// Raporlar ekranındaki hazır tarih aralıkları. Özel aralıkta başlangıç ve bitişi kullanıcı yazar.
/// </summary>
public enum RaporAraligi
{
    Bugun = 1,
    BuHafta = 2,
    BuAy = 3,
    Ozel = 4
}

/// <summary>
/// Bir günün tahsilatı: gemi (rıhtım ücreti) ve araç ücreti ayrı. Grafikteki bir çubuk.
/// </summary>
public record GunlukTahsilat(DateTime Gun, decimal GemiUsd, decimal AracUsd)
{
    public decimal ToplamUsd => GemiUsd + AracUsd;
}

/// <summary>
/// Seçilen tarih aralığının tahsilat raporu: özet sayılar, gün gün tahsilat ve makbuzlar.
/// Baslangic ve Bitis gün olarak dahildir (saatsiz). Ekran da PDF rapor da sadece bunu kullanır.
/// </summary>
public record TahsilatRaporu(
    DateTime Baslangic,
    DateTime Bitis,
    decimal ToplamUsd,
    decimal GemiUsd,
    decimal AracUsd,
    int MakbuzSayisi,
    List<GunlukTahsilat> Gunler,
    List<MakbuzSatiri> Makbuzlar);
