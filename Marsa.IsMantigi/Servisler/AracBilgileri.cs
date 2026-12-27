using Marsa.IsMantigi.Hesaplama;
using Marsa.VeriErisim.Enumlar;
using Marsa.VeriErisim.Varliklar;

namespace Marsa.IsMantigi.Servisler;

/// <summary>
/// Araç kaydederken veya düzeltirken girilen bilgiler.
/// </summary>
public record AracBilgisi(string SasiNo, string? Tur, string? Renk, decimal AgirlikTon, decimal DegerUsd,
    BosaltmaYontemi BosaltmaYontemi, int GemiId, int TuccarId, DateTime SahaGirisZamani);

/// <summary>
/// Listedeki veya arama sonucundaki bir araç. Ekrana varlığın kendisi değil, bu satır gider.
/// Gun: sahada geçen gün (çıktıysa çıkışa kadar). SuresiDolduMu: azami saha gününü (180) geçti ve hâlâ sahada.
/// </summary>
public record AracSatiri(int Id, string SasiNo, string? Tur, string? Renk, decimal AgirlikTon, decimal DegerUsd,
    BosaltmaYontemi BosaltmaYontemi, string GemiAdi, string TuccarAdi, DateTime SahaGirisZamani,
    DateTime? SahaCikisZamani, AracDurumu Durum, int Gun, bool SuresiDolduMu);

/// <summary>
/// Seçilen aracın ekranda gösterilecek her şeyi: bilgiler, bugünkü ücret ve hangi düğmenin çalışacağı.
/// Bir işlem yapılamıyorsa ...Engeli alanı nedenini yazar (sadece o işlemi yapabilen role gösterilir).
/// </summary>
public record AracDetayi(
    AracSatiri Satir,
    AracBilgisi Bilgi,
    string GemiSeferNo,
    int? AzamiSureyeKalanGun,
    List<KalemSatiri> Kalemler,
    decimal? ToplamUsd,
    decimal OdenenUsd,
    decimal KalanUsd,
    string? BekleyenTalepNo,
    string? Uyari,
    bool DuzeltilebilirMi, string? DuzeltmeEngeli,
    bool TalepCikarilabilirMi, string? TalepEngeli,
    bool CikisYapilabilirMi, string? CikisEngeli,
    bool DevredilebilirMi, string? DevirEngeli);

/// <summary>Açılır listedeki bir seçenek (gemi veya tüccar).</summary>
public record SecimSatiri(int Id, string Ad);

/// <summary>Yeni araç / düzeltme formundaki açılır listelerin içeriği.</summary>
public record AracFormSecenekleri(List<SecimSatiri> Gemiler, List<SecimSatiri> Tuccarlar);

/// <summary>
/// Aracın verilen andaki ücreti, ödediği tutar ve bekleyen talebi.
/// </summary>
public record AracBorcu(AracUcretiSonucu Ucret, decimal Odenen, OdemeTalebi? BekleyenTalep)
{
    /// <summary>Ödenmemiş tutar. Kuruş altı yuvarlama farkları borç sayılmaz.</summary>
    public decimal Kalan => Math.Max(0, Math.Round(Ucret.Toplam - Odenen, 2, MidpointRounding.AwayFromZero));
}
