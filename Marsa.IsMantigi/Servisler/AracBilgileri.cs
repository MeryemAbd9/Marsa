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
/// Arama sonucundaki bir araç. Ekrana varlığın kendisi değil, bu satır gider.
/// </summary>
public record AracSatiri(int Id, string SasiNo, string? Tur, string? Renk, decimal AgirlikTon, decimal DegerUsd,
    BosaltmaYontemi BosaltmaYontemi, string GemiAdi, string TuccarAdi, DateTime SahaGirisZamani,
    DateTime? SahaCikisZamani, AracDurumu Durum);

/// <summary>
/// Aracın verilen andaki ücreti, ödediği tutar ve bekleyen talebi.
/// </summary>
public record AracBorcu(AracUcretiSonucu Ucret, decimal Odenen, OdemeTalebi? BekleyenTalep)
{
    /// <summary>Ödenmemiş tutar. Kuruş altı yuvarlama farkları borç sayılmaz.</summary>
    public decimal Kalan => Math.Max(0, Math.Round(Ucret.Toplam - Odenen, 2, MidpointRounding.AwayFromZero));
}
