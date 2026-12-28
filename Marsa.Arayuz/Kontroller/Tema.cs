namespace Marsa.Arayuz.Kontroller;

/// <summary>
/// Uygulamanın koyu, sade lacivert teması. Bütün ekranlar renkleri buradan alır.
/// Büyük alanlar koyu ve neredeyse tek tondur; renk (turkuaz) sadece vurgu olarak kullanılır:
/// seçili öğe, ikon, ince çizgi, ana düğme. Büyük parlak dolgu ve renk geçişi (degrade) yoktur.
/// </summary>
public static class Tema
{
    /// <summary>
    /// TEMANIN KOYULUK AYARI (tek sayı). 0 = referans görseldeki renkler; 0,28 = zeminler %28 daha koyu.
    /// Zeminler, kartlar, kart içi kutular, kenarlıklar ve istatistik kartı zeminleri bu sayıyla koyulaşır
    /// ve biraz daha az mavi (daha az doygun) olur. Turkuaz vurgu, durum renkleri ve yazılar değişmez;
    /// zemin koyulaştıkça yazı ile zemin arasındaki fark kendiliğinden artar.
    /// Beğenmezseniz sadece bu sayıyı değiştirin (önerilen aralık 0 ile 0,4 arası).
    /// </summary>
    public const float Koyuluk = 0.28f;

    // ---------- Zeminler (Koyuluk ayarından geçer) ----------

    /// <summary>Pencerenin arka planı (en koyu).</summary>
    public static readonly Color Zemin = Koyu("#041629");
    public static readonly Color MenuZemini = Koyu("#03182E");

    /// <summary>Kartların zemini: arka plandan biraz açık.</summary>
    public static readonly Color PanelZemini = Koyu("#0A223A");

    /// <summary>Kart içindeki kutular, tablo başlığı, ikincil düğme.</summary>
    public static readonly Color IcZemin = Koyu("#0D2740");

    /// <summary>İnce ve soluk kenarlık (yarı oranda koyulaşır; yoksa koyu kartta kaybolur).</summary>
    public static readonly Color Kenarlik = Koyu("#1B344C", 0.5f);

    public static readonly Color FareUzeri = Koyu("#0F2B45");

    /// <summary>
    /// Seçili menü, sekme, tablo satırı ve liste öğesi: hafif turkuaz tonlu koyu zemin.
    /// Sadece koyulaşır, rengi soldurulmaz (turkuaz tonu seçili olduğunu belli eder).
    /// </summary>
    public static readonly Color SeciliZemin = Koyu("#0E3445", soldur: false);

    // Kaydırma tutamacı: koyu zeminde görünür ama göze batmaz (yarı oranda koyulaşır)
    public static readonly Color KaydirmaTutamaci = Koyu("#2B4864", 0.5f);

    // ---------- Vurgu (turkuaz, az kullanılır) ----------

    /// <summary>İkonlar, ince çizgiler, seçili öğenin kenarı, bağlantılar.</summary>
    public static readonly Color Vurgu = ColorTranslator.FromHtml("#2AB3C6");

    /// <summary>Ana düğmenin düz dolgusu (Kaydet, Onayla, Ödeme al).</summary>
    public static readonly Color VurguKoyu = ColorTranslator.FromHtml("#0F5664");

    /// <summary>Tehlikeli işlem düğmesi (Reddet, Pasif yap): koyu kırmızı dolgu, kenar ve yazı Hata renginde.</summary>
    public static readonly Color TehlikeZemini = ColorTranslator.FromHtml("#3A1E27");

    // ---------- İstatistik kartları: koyu ton zeminde (Koyuluk ayarından geçer), yumuşak ton ikon, kenar ve dalgada ----------

    public static readonly Color KartMor = Koyu("#172C52");
    public static readonly Color KartMorVurgu = ColorTranslator.FromHtml("#9A8DE8");
    public static readonly Color KartMavi = Koyu("#123453");
    public static readonly Color KartMaviVurgu = ColorTranslator.FromHtml("#62A6DB");
    public static readonly Color KartTuruncu = Koyu("#2E3438");
    public static readonly Color KartTuruncuVurgu = ColorTranslator.FromHtml("#E0B25A");
    public static readonly Color KartYesil = Koyu("#0D3A4A");
    public static readonly Color KartYesilVurgu = ColorTranslator.FromHtml("#4FC1A1");

    // ---------- Durum renkleri (yumuşak tonlar) ----------

    /// <summary>Radar, "boş rıhtım", "Aktif", başarı.</summary>
    public static readonly Color Radar = ColorTranslator.FromHtml("#4FC1A1");

    /// <summary>Hata mesajı ve tehlikeli işlem (koyu zeminde okunur, göz yormayan kırmızı).</summary>
    public static readonly Color Hata = ColorTranslator.FromHtml("#E5828A");

    /// <summary>Bildirim zilindeki sayı rozeti.</summary>
    public static readonly Color Rozet = ColorTranslator.FromHtml("#C8505C");

    // ---------- Yazılar (saf beyaz yerine yumuşak tonlar) ----------

    public static readonly Color YaziAna = ColorTranslator.FromHtml("#E8F1F8");
    public static readonly Color YaziMenu = ColorTranslator.FromHtml("#C8D7E5");
    public static readonly Color YaziSoluk = ColorTranslator.FromHtml("#8DA3B9");

    /// <summary>
    /// Referans rengini Koyuluk ayarına göre koyulaştırır (açıklığı azalır) ve soldurur (doygunluğu azalır).
    /// oran: ayarın ne kadarı uygulansın (1 = tamamı, 0,5 = yarısı). soldur: false ise renk tonu korunur.
    /// </summary>
    private static Color Koyu(string hex, float oran = 1f, bool soldur = true)
    {
        Color renk = ColorTranslator.FromHtml(hex);
        float koyuluk = Math.Clamp(Koyuluk * oran, 0f, 0.9f);

        float ton = renk.GetHue();                                       // 0-360 derece
        float doygunluk = renk.GetSaturation();                          // 0-1
        float aciklik = renk.GetBrightness() * (1f - koyuluk);           // 0-1 (HSL açıklığı)
        if (soldur)
        {
            // Koyuluğun yarısı kadar soldurulur: 0,28 → %14 daha az mavi
            doygunluk *= 1f - koyuluk / 2f;
        }
        return HslRenk(ton, doygunluk, aciklik);
    }

    // HSL (ton, doygunluk, açıklık) değerinden RGB renk üretir
    private static Color HslRenk(float ton, float doygunluk, float aciklik)
    {
        float q = aciklik < 0.5f ? aciklik * (1f + doygunluk) : aciklik + doygunluk - aciklik * doygunluk;
        float p = 2f * aciklik - q;
        float h = ton / 360f;

        int Kanal(float t)
        {
            if (t < 0f) t += 1f;
            if (t > 1f) t -= 1f;
            float deger = t < 1f / 6f ? p + (q - p) * 6f * t
                        : t < 1f / 2f ? q
                        : t < 2f / 3f ? p + (q - p) * (2f / 3f - t) * 6f
                        : p;
            return (int)Math.Round(Math.Clamp(deger, 0f, 1f) * 255f);
        }

        return Color.FromArgb(Kanal(h + 1f / 3f), Kanal(h), Kanal(h - 1f / 3f));
    }

    /// <summary>
    /// Düğmenin dolgusuna göre ince kenar rengi. Böylece her düğmeye ayrıca kenar yazmak gerekmez.
    /// Bilinmeyen dolguda kenar yoktur (Color.Empty).
    /// </summary>
    public static Color DugmeKenari(Color dolgu)
    {
        if (dolgu == VurguKoyu || dolgu == SeciliZemin)
        {
            return Color.FromArgb(150, Vurgu);
        }
        if (dolgu == TehlikeZemini)
        {
            return Color.FromArgb(170, Hata);
        }
        if (dolgu == KartMor)
        {
            return Color.FromArgb(120, KartMorVurgu);
        }
        if (dolgu == KartYesil)
        {
            return Color.FromArgb(120, KartYesilVurgu);
        }
        if (dolgu == IcZemin || dolgu == PanelZemini || dolgu == Zemin)
        {
            return Kenarlik;
        }
        return Color.Empty;
    }
}
