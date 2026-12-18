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

    // Logo ve küçük vurgular
    public static readonly Color Vurgu = ColorTranslator.FromHtml("#2CB2CB");

    // Yazılar
    public static readonly Color YaziAna = ColorTranslator.FromHtml("#F5FFFF");
    public static readonly Color YaziMenu = ColorTranslator.FromHtml("#E1F0FE");
    public static readonly Color YaziSoluk = ColorTranslator.FromHtml("#A1B6CC");
}
