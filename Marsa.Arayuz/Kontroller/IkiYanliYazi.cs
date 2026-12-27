namespace Marsa.Arayuz.Kontroller;

/// <summary>
/// Kartlardaki "etiket ... değer" satırı: solda soluk etiket, sağda değer.
/// Yan yana sığmazsa değer alt satıra geçer; o da sığmazsa kelime kelime kırılır.
/// Yükseklik ve çizim aynı ölçüyle yapılır, böylece kart içeriğin boyunu önceden bilir.
/// </summary>
public static class IkiYanliYazi
{
    private const TextFormatFlags TekSatir = TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding | TextFormatFlags.SingleLine;
    private const TextFormatFlags Sol = TekSatir | TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis;
    private const TextFormatFlags Sag = TekSatir | TextFormatFlags.Right | TextFormatFlags.VerticalCenter;
    // TextBoxControl: boşluksuz uzun yazı (örn. şasi no) da satır sonunda kırılır
    private const TextFormatFlags Kirilan = TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding
                                          | TextFormatFlags.WordBreak | TextFormatFlags.TextBoxControl;

    /// <summary>Satırın kaplayacağı yükseklik (piksel).</summary>
    public static int Yukseklik(string etiket, string deger, Font font, int genislik, int satirYuksekligi, int bosluk)
    {
        if (YanYanaSigarMi(etiket, deger, font, genislik, bosluk))
        {
            return satirYuksekligi;
        }
        return satirYuksekligi + MetinYuksekligi(deger, font, genislik, satirYuksekligi);
    }

    /// <summary>Satırı çizer ve kapladığı yüksekliği döndürür.</summary>
    public static int Ciz(Graphics g, int x, int y, int genislik, string etiket, string deger, Font font,
        int satirYuksekligi, int bosluk, Color etiketRengi, Color degerRengi)
    {
        var ilkSatir = new Rectangle(x, y, genislik, satirYuksekligi);
        TextRenderer.DrawText(g, etiket, font, ilkSatir, etiketRengi, Sol);
        if (YanYanaSigarMi(etiket, deger, font, genislik, bosluk))
        {
            TextRenderer.DrawText(g, deger, font, ilkSatir, degerRengi, Sag);
            return satirYuksekligi;
        }
        return satirYuksekligi + MetinCiz(g, x, y + satirYuksekligi, genislik, deger, font, satirYuksekligi, degerRengi);
    }

    /// <summary>Gerekirse birkaç satıra kırılan yazının yüksekliği (en az bir satır).</summary>
    public static int MetinYuksekligi(string metin, Font font, int genislik, int satirYuksekligi)
    {
        int tekSatir = TekSatirYuksekligi(font);
        int yaziYuksekligi = TextRenderer.MeasureText(metin, font, new Size(Math.Max(1, genislik), int.MaxValue), Kirilan).Height;
        return Math.Max(satirYuksekligi, yaziYuksekligi + satirYuksekligi - tekSatir);
    }

    /// <summary>Yazıyı gerekirse birkaç satıra kırarak çizer ve kapladığı yüksekliği döndürür.</summary>
    public static int MetinCiz(Graphics g, int x, int y, int genislik, string metin, Font font, int satirYuksekligi, Color renk)
    {
        int yukseklik = MetinYuksekligi(metin, font, genislik, satirYuksekligi);
        // Tek satırlık yazı, ortalanmış tek satırla aynı yerde dursun
        int ustBosluk = (satirYuksekligi - TekSatirYuksekligi(font)) / 2;
        TextRenderer.DrawText(g, metin, font, new Rectangle(x, y + ustBosluk, genislik, yukseklik), renk, Kirilan);
        return yukseklik;
    }

    private static bool YanYanaSigarMi(string etiket, string deger, Font font, int genislik, int bosluk) =>
        Genislik(etiket, font) + bosluk + Genislik(deger, font) <= genislik;

    private static int Genislik(string metin, Font font) =>
        TextRenderer.MeasureText(metin, font, Size.Empty, TekSatir).Width;

    private static int TekSatirYuksekligi(Font font) =>
        TextRenderer.MeasureText("Ag", font, Size.Empty, TekSatir).Height;
}
