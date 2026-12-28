namespace Marsa.Arayuz.Kontroller;

/// <summary>
/// Uygulamanın koyu, sade lacivert teması. Bütün ekranlar renkleri buradan alır.
/// Büyük alanlar koyu ve neredeyse tek tondur; renk (turkuaz) sadece vurgu olarak kullanılır:
/// seçili öğe, ikon, ince çizgi, ana düğme. Büyük parlak dolgu ve renk geçişi (degrade) yoktur.
/// </summary>
public static class Tema
{
    // ---------- Zeminler ----------

    /// <summary>Pencerenin arka planı (en koyu).</summary>
    public static readonly Color Zemin = ColorTranslator.FromHtml("#041629");
    public static readonly Color MenuZemini = ColorTranslator.FromHtml("#03182E");

    /// <summary>Kartların zemini: arka plandan biraz açık.</summary>
    public static readonly Color PanelZemini = ColorTranslator.FromHtml("#0A223A");

    /// <summary>Kart içindeki kutular, tablo başlığı, ikincil düğme.</summary>
    public static readonly Color IcZemin = ColorTranslator.FromHtml("#0D2740");

    /// <summary>İnce ve soluk kenarlık.</summary>
    public static readonly Color Kenarlik = ColorTranslator.FromHtml("#1B344C");

    public static readonly Color FareUzeri = ColorTranslator.FromHtml("#0F2B45");

    /// <summary>Seçili menü, sekme, tablo satırı ve liste öğesi: hafif turkuaz tonlu koyu zemin.</summary>
    public static readonly Color SeciliZemin = ColorTranslator.FromHtml("#0E3445");

    // Kaydırma tutamacı: koyu zeminde görünür ama göze batmaz
    public static readonly Color KaydirmaTutamaci = ColorTranslator.FromHtml("#2B4864");

    // ---------- Vurgu (turkuaz, az kullanılır) ----------

    /// <summary>İkonlar, ince çizgiler, seçili öğenin kenarı, bağlantılar.</summary>
    public static readonly Color Vurgu = ColorTranslator.FromHtml("#2AB3C6");

    /// <summary>Ana düğmenin düz dolgusu (Kaydet, Onayla, Ödeme al).</summary>
    public static readonly Color VurguKoyu = ColorTranslator.FromHtml("#0F5664");

    /// <summary>Tehlikeli işlem düğmesi (Reddet, Pasif yap): koyu kırmızı dolgu, kenar ve yazı Hata renginde.</summary>
    public static readonly Color TehlikeZemini = ColorTranslator.FromHtml("#3A1E27");

    // ---------- İstatistik kartları: koyu ton zeminde, yumuşak ton ikon, kenar ve dalgada ----------

    public static readonly Color KartMor = ColorTranslator.FromHtml("#172C52");
    public static readonly Color KartMorVurgu = ColorTranslator.FromHtml("#9A8DE8");
    public static readonly Color KartMavi = ColorTranslator.FromHtml("#123453");
    public static readonly Color KartMaviVurgu = ColorTranslator.FromHtml("#62A6DB");
    public static readonly Color KartTuruncu = ColorTranslator.FromHtml("#2E3438");
    public static readonly Color KartTuruncuVurgu = ColorTranslator.FromHtml("#E0B25A");
    public static readonly Color KartYesil = ColorTranslator.FromHtml("#0D3A4A");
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
