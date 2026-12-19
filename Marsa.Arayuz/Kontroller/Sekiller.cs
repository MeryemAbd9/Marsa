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

    /// <summary>Yazının tek satırda kapladığı genişlik (piksel).</summary>
    public static int YaziGenisligi(Graphics g, string metin, Font font) =>
        TextRenderer.MeasureText(g, metin, font, Size.Empty, TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding).Width;
}