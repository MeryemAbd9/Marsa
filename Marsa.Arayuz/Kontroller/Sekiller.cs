using System.Drawing.Drawing2D;

namespace Marsa.Arayuz.Kontroller;

/// <summary>
/// Çizim yardımcıları (yuvarlak köşeli şekiller, alana sığan font).
/// </summary>
public static class Sekiller
{
    public static GraphicsPath YuvarlakDikdortgen(Rectangle alan, int yaricap)
    {
        int cap = Math.Max(1, Math.Min(yaricap * 2, Math.Min(alan.Width, alan.Height)));

        var yol = new GraphicsPath();
        yol.AddArc(alan.X, alan.Y, cap, cap, 180, 90);
        yol.AddArc(alan.Right - cap, alan.Y, cap, cap, 270, 90);
        yol.AddArc(alan.Right - cap, alan.Bottom - cap, cap, cap, 0, 90);
        yol.AddArc(alan.X, alan.Bottom - cap, cap, cap, 90, 90);
        yol.CloseFigure();

        return yol;
    }

    /// <summary>Uzun yazılar kesilmesin diye fontu, yazı verilen genişliğe sığana kadar küçültür.</summary>
    public static Font SiganFont(Graphics g, string metin, string fontAdi, float boyut, FontStyle stil, int genislik)
    {
        var font = new Font(fontAdi, boyut, stil);

        while (boyut > 7.5f && YaziGenisligi(g, metin, font) > genislik)
        {
            font.Dispose();
            boyut -= 0.5f;
            font = new Font(fontAdi, boyut, stil);
        }

        return font;
    }

    /// <summary>Renkli, yuvarlak durum etiketi çizer (alanın solunda, dikey ortada).</summary>
    public static void DurumEtiketiCiz(Graphics g, string metin, Font font, Color renk, Rectangle alan, float olcek)
    {
        int genislik = Math.Min(alan.Width, YaziGenisligi(g, metin, font) + (int)(20 * olcek));
        int yukseklik = (int)(22 * olcek);
        var etiket = new Rectangle(alan.X, alan.Y + (alan.Height - yukseklik) / 2, genislik, yukseklik);

        using GraphicsPath yol = YuvarlakDikdortgen(etiket, yukseklik / 2);
        using var firca = new SolidBrush(Color.FromArgb(45, renk));
        using var kalem = new Pen(Color.FromArgb(200, renk));
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.FillPath(firca, yol);
        g.DrawPath(kalem, yol);
        TextRenderer.DrawText(g, metin, font, etiket, renk,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
    }

    /// <summary>Yazının tek satırda kapladığı genişlik (piksel).</summary>
    public static int YaziGenisligi(Graphics g, string metin, Font font) =>
        TextRenderer.MeasureText(g, metin, font, Size.Empty, TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding).Width;
}