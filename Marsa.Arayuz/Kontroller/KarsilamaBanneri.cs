using System.Drawing.Drawing2D;

namespace Marsa.Arayuz.Kontroller;

/// <summary>
/// Ana sayfanın üstündeki karşılama alanı: yuvarlak köşeli görsel, başlık ve alt başlık.
/// </summary>
public class KarsilamaBanneri : Control
{
    // Görselin kendi çerçeve çizgisi görünmesin diye her kenardan bu kadar piksel atılır
    private const int KenarPayi = 20;

    private readonly Image _gorsel;
    private readonly string _baslik;
    private readonly string _altBaslik;
    private readonly Font _baslikFontu = new("Segoe UI", 22f, FontStyle.Bold);
    private readonly Font _altBaslikFontu = new("Segoe UI", 11.5f);

    public KarsilamaBanneri(string gorselYolu, string baslik, string altBaslik)
    {
        _gorsel = Image.FromFile(gorselYolu);
        _baslik = baslik;
        _altBaslik = altBaslik;

        SetStyle(ControlStyles.SupportsTransparentBackColor
               | ControlStyles.OptimizedDoubleBuffer
               | ControlStyles.AllPaintingInWmPaint
               | ControlStyles.UserPaint
               | ControlStyles.ResizeRedraw, true);
        BackColor = Color.Transparent;
    }

    // Ekran ölçeğine (DPI) göre piksel değeri
    private int S(int deger) => (int)Math.Round(deger * DeviceDpi / 96f);

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        if (Width < 2 || Height < 2)
        {
            return;
        }

        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.InterpolationMode = InterpolationMode.HighQualityBicubic;

        using GraphicsPath yol = Sekiller.YuvarlakDikdortgen(new Rectangle(0, 0, Width - 1, Height - 1), S(16));

        GorseliCiz(g, yol);
        KoyuGecisiCiz(g, yol);

        using var kalem = new Pen(Tema.Kenarlik, 1.5f);
        g.DrawPath(kalem, yol);

        YazilariCiz(g);
    }

    // Görsel, oranı bozulmadan alanı kaplar ve ortalanır; taşan kısım görünmez
    private void GorseliCiz(Graphics g, GraphicsPath yol)
    {
        float olcek = Math.Max(
            (float)Width / (_gorsel.Width - 2 * KenarPayi),
            (float)Height / (_gorsel.Height - 2 * KenarPayi));

        using var firca = new TextureBrush(_gorsel, WrapMode.Clamp);
        firca.TranslateTransform((Width - _gorsel.Width * olcek) / 2, (Height - _gorsel.Height * olcek) / 2);
        firca.ScaleTransform(olcek, olcek);
        g.FillPath(firca, yol);
    }

    // Soldaki yazı okunsun diye soldan sağa kaybolan koyu katman
    private void KoyuGecisiCiz(Graphics g, GraphicsPath yol)
    {
        using var firca = new LinearGradientBrush(ClientRectangle, Tema.PanelZemini, Tema.PanelZemini, 0f)
        {
            InterpolationColors = new ColorBlend
            {
                Colors =
                [
                    Color.FromArgb(245, Tema.PanelZemini),
                    Color.FromArgb(225, Tema.PanelZemini),
                    Color.FromArgb(0, Tema.PanelZemini),
                    Color.FromArgb(0, Tema.PanelZemini)
                ],
                Positions = [0f, 0.35f, 0.75f, 1f]
            }
        };
        g.FillPath(firca, yol);
    }

    private void YazilariCiz(Graphics g)
    {
        int x = S(28);
        int y = Height / 2 - S(48);
        int genislik = Width - 2 * x;
        TextFormatFlags bicim = TextFormatFlags.Left | TextFormatFlags.VerticalCenter
                              | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding;

        TextRenderer.DrawText(g, _baslik, _baslikFontu, new Rectangle(x, y, genislik, S(44)), Tema.YaziAna, bicim);
        TextRenderer.DrawText(g, _altBaslik, _altBaslikFontu, new Rectangle(x, y + S(46), genislik, S(26)), Tema.Vurgu, bicim);

        using var kalem = new Pen(Tema.Vurgu, S(2));
        g.DrawLine(kalem, x, y + S(84), x + S(64), y + S(84));
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _gorsel.Dispose();
            _baslikFontu.Dispose();
            _altBaslikFontu.Dispose();
        }
        base.Dispose(disposing);
    }
}
