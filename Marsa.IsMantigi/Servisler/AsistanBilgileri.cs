using Marsa.IsMantigi.YapayZeka;

namespace Marsa.IsMantigi.Servisler;

/// <summary>Asistan panelindeki hazır soru düğmeleri.</summary>
public enum HazirSoru
{
    // Tüccar
    Borcum = 1,
    YarinAlirsam = 2,
    UcGunSonra = 3,
    AzamiSureyeKalan = 4,
    KalemlerNeDemek = 5,

    // Müdür
    DikkatGerektirenler = 6,
    OdenmemisTuccarlar = 7
}

/// <summary>
/// Raporlar ekranındaki "YZ ile yorumla" sonucu.
/// ProgramOzeti: programın hesapladığı sayılar (önce gösterilir). Yorum: yapay zekânın 1-2 cümlesi.
/// Uyari: yapay zekâ bir tutar veya yüzde yazdıysa uyarı metni, yoksa null.
/// </summary>
public record RaporYorumu(string ProgramOzeti, string Yorum, string? Uyari);

/// <summary>
/// Asistana gidecek bir sorunun hazırlığı.
/// ProgramMetni: programın hesapladığı liste ve toplam; balonda yapay zekâdan ÖNCE gösterilir (yoksa null).
/// Talimat ve Mesajlar: yapay zekâya gidenler (sadece sorunun gerektirdiği veri).
/// EnFazlaParca: yapay zekâ cevabının en fazla uzunluğu (kısa cevap = hızlı cevap).
/// BilinenTutarlar: programın verdiği tutarlar; yapay zekâ bunların dışında tutar yazarsa uyarı gösterilir.
/// </summary>
public record AsistanIstegi(
    string? ProgramMetni,
    string Talimat,
    IReadOnlyList<SohbetMesaji> Mesajlar,
    int EnFazlaParca,
    IReadOnlySet<decimal> BilinenTutarlar);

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
