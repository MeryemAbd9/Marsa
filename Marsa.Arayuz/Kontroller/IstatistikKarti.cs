using System.ComponentModel;
using System.Drawing.Drawing2D;

namespace Marsa.Arayuz.Kontroller;

/// <summary>
/// İstatistik kartı: ikonlu daire, başlık, büyük sayı ve süs amaçlı dalga çizgisi.
/// </summary>
public class IstatistikKarti : YuvarlakPanel
{
    private const TextFormatFlags YaziBicimi = TextFormatFlags.Left | TextFormatFlags.VerticalCenter
                                             | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding;

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string Baslik { get; set; } = "";

    /// <summary>Büyük yazılan sayı (biçimlendirilmiş metin).</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string Deger { get; set; } = "";

    /// <summary>Segoe ikon fontundaki karakter.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string Ikon { get; set; } = "";

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Font? IkonFontu { get; set; }

    /// <summary>Sol taraftaki zemin rengi; sağa doğru DolguRengi'ne geçer.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Color KartRengi { get; set; } = Tema.KartMavi;

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Color VurguRengi { get; set; } = Tema.KartMaviVurgu;

    public IstatistikKarti()
    {
        DolguRengi = Tema.PanelZemini;
    }

    // Ekran ölçeğine (DPI) göre piksel değeri
    private int S(int deger) => (int)Math.Round(deger * DeviceDpi / 96f);

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        if (Width < S(120) || Height < S(80))
        {
            return;
        }

        ZeminiCiz(e.Graphics);
        DalgayiCiz(e.Graphics);
        IkonuCiz(e.Graphics);
        YazilariCiz(e.Graphics);
    }

    private void ZeminiCiz(Graphics g)
    {
        using GraphicsPath yol = Sekiller.YuvarlakDikdortgen(new Rectangle(0, 0, Width - 1, Height - 1), KoseYaricapi);
        using var firca = new LinearGradientBrush(ClientRectangle, KartRengi, DolguRengi, 20f);
        g.FillPath(firca, yol);

        using var kalem = new Pen(Color.FromArgb(170, VurguRengi), 1.5f);
        g.DrawPath(kalem, yol);
    }

    private void IkonuCiz(Graphics g)
    {
        var daire = new Rectangle(S(16), S(16), S(48), S(48));

        using var firca = new SolidBrush(Color.FromArgb(80, VurguRengi));
        using var kalem = new Pen(Color.FromArgb(220, VurguRengi), 1.5f);
        g.FillEllipse(firca, daire);
        g.DrawEllipse(kalem, daire);

        TextRenderer.DrawText(g, Ikon, IkonFontu ?? Font, daire, VurguRengi,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
    }

    private void YazilariCiz(Graphics g)
    {
        int x = S(74);
        int genislik = Width - x - S(8);

        using Font baslikFontu = SiganFont(g, Baslik, "Segoe UI Semibold", 10f, FontStyle.Regular, genislik);
        TextRenderer.DrawText(g, Baslik, baslikFontu, new Rectangle(x, S(14), genislik, S(22)), Tema.YaziMenu, YaziBicimi);

        using Font degerFontu = SiganFont(g, Deger, "Segoe UI", 20f, FontStyle.Bold, genislik);
        TextRenderer.DrawText(g, Deger, degerFontu, new Rectangle(x, S(36), genislik, S(40)), Tema.YaziAna, YaziBicimi);
    }

    // Uzun yazılar kesilmesin diye font, yazı karta sığana kadar küçültülür
    private static Font SiganFont(Graphics g, string metin, string fontAdi, float boyut, FontStyle stil, int genislik)
    {
        var font = new Font(fontAdi, boyut, stil);

        while (boyut > 8f && TextRenderer.MeasureText(g, metin, font, Size.Empty, YaziBicimi).Width > genislik)
        {
            font.Dispose();
            boyut -= 0.5f;
            font = new Font(fontAdi, boyut, stil);
        }

        return font;
    }

    // Dalga sadece süstür, veri göstermez; bu yüzden her kartta aynı şekildedir
    private void DalgayiCiz(Graphics g)
    {
        float[] yukseklikler = [0f, 0.15f, 0.55f, 0.4f, 0.95f, 0.45f, 0.6f, 0.2f, 0.1f];

        float taban = Height - S(12);

        var noktalar = new PointF[yukseklikler.Length];
        for (int i = 0; i < noktalar.Length; i++)
        {
            noktalar[i] = new PointF((float)Width * i / (noktalar.Length - 1), taban - yukseklikler[i] * S(22));
        }

        // Çizginin altındaki hafif dolgu
        using var dolguYolu = new GraphicsPath();
        dolguYolu.AddCurve(noktalar, 0.5f);
        dolguYolu.AddLine(Width, Height, 0, Height);
        dolguYolu.CloseFigure();

        var dolguAlani = new RectangleF(0, taban - S(26), Width, S(40));
        using var dolgu = new LinearGradientBrush(dolguAlani, Color.FromArgb(80, VurguRengi), Color.FromArgb(0, VurguRengi), 90f);

        // Dolgu kartın yuvarlak köşelerinden taşmasın
        using GraphicsPath kartYolu = Sekiller.YuvarlakDikdortgen(new Rectangle(0, 0, Width - 1, Height - 1), KoseYaricapi);
        g.SetClip(kartYolu);
        g.FillPath(dolgu, dolguYolu);
        g.ResetClip();

        // Çizgi iki uçta kaybolur
        using var cizgiFircasi = new LinearGradientBrush(ClientRectangle, VurguRengi, VurguRengi, 0f)
        {
            InterpolationColors = new ColorBlend
            {
                Colors = [Color.FromArgb(0, VurguRengi), Color.FromArgb(255, VurguRengi), Color.FromArgb(0, VurguRengi)],
                Positions = [0f, 0.5f, 1f]
            }
        };
        using var kalem = new Pen(cizgiFircasi, S(2));
        g.DrawCurve(kalem, noktalar, 0.5f);
    }
}
