namespace Marsa.IsMantigi.Servisler;

/// <summary>
/// Tüccarın sahadaki bir aracı için "şu kadar gün sonra alırsam" hesabı. Tutarları program hesaplar.
/// </summary>
/// <param name="Baslik">Örn. "Bugün (şu an)", "Yarın (24 saat sonra)".</param>
/// <param name="Gun">O andaki saha günü.</param>
/// <param name="ArdiyeGunu">O andaki ücretli ardiye günü.</param>
/// <param name="ToplamUsd">O andaki toplam ücret (tavan uygulanmış).</param>
/// <param name="KalanUsd">Ödenenler düşüldükten sonra ödenecek tutar.</param>
/// <param name="AzamiSureGecerMi">O anda araç azami saha süresini geçmiş olur mu (çıkış yapılamaz).</param>
public record AracSenaryosu(string Baslik, int Gun, int ArdiyeGunu, decimal ToplamUsd, decimal KalanUsd, bool AzamiSureGecerMi);

/// <summary>
/// Azami saha süresine yaklaşan veya süresi dolmuş araç (müdürün "dikkat gerektirenler" listesi).
/// </summary>
public record AracDikkatSatiri(string SasiNo, string TuccarAdi, int Gun, int KalanGun, bool SuresiDolduMu);

/// <summary>
/// Mühleti geçmiş, gecikme ücreti işleyen gemi. GunlukArtisUsd = yarınki ücret − bugünkü ücret.
/// </summary>
public record GemiGecikmeSatiri(string GemiAdi, string SeferNo, int RihtimNo, string AcenteAdi, int GecikmeGunu,
    decimal Carpan, decimal ToplamUsd, decimal KalanUsd, decimal GunlukArtisUsd);

/// <summary>
/// Bekleyen araç talebi olan tüccar: talep sayısı ve toplam tutar.
/// </summary>
public record TuccarBorcSatiri(string TuccarAdi, int TalepSayisi, decimal ToplamUsd, DateTime EnEskiTalep, int SuresiDolanTalep);

/// <summary>
/// Müdürün hazır sorularının verisi: dikkat gerektirenler ve ödenmemiş talebi olan tüccarlar.
/// </summary>
public record MudurOzeti(
    int UyariGunu,
    List<AracDikkatSatiri> Araclar,
    List<GemiGecikmeSatiri> Gemiler,
    List<TalepSatiri> DundenKalanTalepler,
    List<TuccarBorcSatiri> Tuccarlar);
