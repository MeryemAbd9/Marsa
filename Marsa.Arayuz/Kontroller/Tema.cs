namespace Marsa.Arayuz.Kontroller;

/// <summary>
/// Uygulamanın koyu lacivert teması. Bütün ekranlar renkleri buradan alır.
/// </summary>
public static class Tema
{
    // Zeminler
    public static readonly Color Zemin = ColorTranslator.FromHtml("#05172B");
    public static readonly Color MenuZemini = ColorTranslator.FromHtml("#001932");
    public static readonly Color PanelZemini = ColorTranslator.FromHtml("#082642");
    public static readonly Color Kenarlik = ColorTranslator.FromHtml("#1F3D57");

    // Menü öğesi: aktif öğe maviden turkuaza degrade çizilir
    public static readonly Color AktifMavi = ColorTranslator.FromHtml("#0C5283");
    public static readonly Color AktifTurkuaz = ColorTranslator.FromHtml("#0BB4CB");
    public static readonly Color FareUzeri = ColorTranslator.FromHtml("#0A2C48");

    // Kaydırma tutamacı: kenarlık renginin biraz açığı (koyu zeminde görünür ama göze batmaz)
    public static readonly Color KaydirmaTutamaci = ColorTranslator.FromHtml("#3A5F80");

    // Logo ve küçük vurgular
    public static readonly Color Vurgu = ColorTranslator.FromHtml("#2CB2CB");

    // İstatistik kartları: koyu ton zeminde, açık ton ikon ve dalgada kullanılır
    public static readonly Color KartMor = ColorTranslator.FromHtml("#4A35A8");
    public static readonly Color KartMorVurgu = ColorTranslator.FromHtml("#A78BFF");
    public static readonly Color KartMavi = ColorTranslator.FromHtml("#0F5FB8");
    public static readonly Color KartMaviVurgu = ColorTranslator.FromHtml("#4DB4FF");
    public static readonly Color KartTuruncu = ColorTranslator.FromHtml("#8F5C0E");
    public static readonly Color KartTuruncuVurgu = ColorTranslator.FromHtml("#FFC23D");
    public static readonly Color KartYesil = ColorTranslator.FromHtml("#0A766B");
    public static readonly Color KartYesilVurgu = ColorTranslator.FromHtml("#2FF0C8");

    // Radar ve boş rıhtım yazısı
    public static readonly Color Radar = ColorTranslator.FromHtml("#3FD9B0");

    // Hata mesajı (koyu zeminde okunur kırmızı)
    public static readonly Color Hata = ColorTranslator.FromHtml("#FF8A8A");

    // Yazılar
    public static readonly Color YaziAna = ColorTranslator.FromHtml("#F5FFFF");
    public static readonly Color YaziMenu = ColorTranslator.FromHtml("#E1F0FE");
    public static readonly Color YaziSoluk = ColorTranslator.FromHtml("#A1B6CC");
}
