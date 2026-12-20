using Marsa.IsMantigi.Hesaplama;
using Marsa.VeriErisim.Varliklar;

namespace Marsa.IsMantigi.Servisler;

/// <summary>
/// Geminin limandaki aşaması.
/// </summary>
public enum GemiAsamasi
{
    BosaltmaSuruyor = 1,
    TalepGerekli = 2,
    OdemeBekliyor = 3,
    AyrilisaHazir = 4,
    Ayrildi = 5
}

/// <summary>
/// Gemi kaydederken veya düzeltirken girilen bilgiler.
/// </summary>
public record GemiBilgisi(string Ad, string SeferNo, decimal BosAgirlikTon, int RihtimId, int AcenteId, DateTime YanasmaZamani);

/// <summary>
/// Gemi listesindeki bir satır.
/// </summary>
public record GemiSatiri(int Id, string Ad, string SeferNo, int RihtimNo, string AcenteAdi, DateTime YanasmaZamani, GemiAsamasi Asama);

/// <summary>
/// Bir rıhtım ve orada duran gemi (boşsa GemiAdi null).
/// </summary>
public record RihtimDurumu(int Id, int Numara, string? GemiAdi);

/// <summary>
/// Geminin verilen andaki rıhtım ücreti, ödediği tutar ve bekleyen talebi.
/// </summary>
public record GemiBorcu(RihtimUcretiSonucu Ucret, decimal Odenen, OdemeTalebi? BekleyenTalep)
{
    /// <summary>Ödenmemiş tutar. Kuruş altı yuvarlama farkları borç sayılmaz.</summary>
    public decimal Kalan => Math.Max(0, Math.Round(Ucret.Toplam - Odenen, 2, MidpointRounding.AwayFromZero));
}

/// <summary>
/// Seçilen geminin bütün bilgileri. Boşaltma bitmeden borç hesaplanmaz (null).
/// </summary>
public record GemiDetayi(GemiSatiri Satir, GemiBilgisi Bilgi, DateTime? BosaltmaBitisZamani, DateTime? AyrilisZamani,
    GemiBorcu? Borc, bool DuzeltilebilirMi);
