using System.Drawing.Drawing2D;

namespace Marsa.Arayuz.Kontroller;

/// <summary>
/// Yan menünün altındaki fener görseli ve altındaki kısa yazı.
/// </summary>
public class FenerGorseli : Control
{
    // Görselin kendi çerçeve çizgisi görünmesin diye her kenardan bu kadar piksel atılır
    private const int KenarPayi = 32;

    private readonly Image _gorsel;
    private readonly string _yazi;
    private readonly Font _yaziFontu = new("Segoe UI", 8.5f);

    public FenerGorseli(string gorselYolu, string yazi)
    {
        _gorsel = Image.FromFile(gorselYolu);
        _yazi = yazi;

        SetStyle(ControlStyles.OptimizedDoubleBuffer
               | ControlStyles.AllPaintingInWmPaint
               | ControlStyles.UserPaint
               | ControlStyles.ResizeRedraw, true);
        BackColor = Tema.MenuZemini;
    }

    // Ekran ölçeğine (DPI) göre piksel değeri
    private int S(int deger) => (int)Math.Round(deger * DeviceDpi / 96f);

    /// <summary>Verilen boşluğa altta kalacak şekilde yerleşir; yer çok azsa gizlenir.</summary>
    public void Yerlestir(int x, int genislik, int ust, int alt)
    {
        int yukseklik = Math.Min(genislik + S(26), alt - ust);
        bool sigiyorMu = yukseklik >= S(130);

        // Form henüz açılmamışken Visible hep false okunur; bu yüzden karar değişkende tutulur
        Visible = sigiyorMu;
        if (sigiyorMu)
        {
            Bounds = new Rectangle(x, alt - yukseklik, genislik, yukseklik);
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var alan = new Rectangle(0, 0, Width, Height - S(26));
        if (alan.Width < 10 || alan.Height < 10)
        {
            return;
        }

        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.InterpolationMode = InterpolationMode.HighQualityBicubic;

        // Oran bozulmadan alanı kaplar; taşan kısım görünmez. Fenerin ışığı kalsın diye daha çok alttan kırpılır
        float olcek = Math.Max(
            (float)alan.Width / (_gorsel.Width - 2 * KenarPayi),
            (float)alan.Height / (_gorsel.Height - 2 * KenarPayi));

        using GraphicsPath yol = Sekiller.YuvarlakDikdortgen(
            new Rectangle(0, 0, alan.Width - 1, alan.Height - 1), S(14));
        using var gorselFircasi = new TextureBrush(_gorsel, WrapMode.Clamp);
        gorselFircasi.TranslateTransform(
            (alan.Width - _gorsel.Width * olcek) / 2, (alan.Height - _gorsel.Height * olcek) * 0.2f);
        gorselFircasi.ScaleTransform(olcek, olcek);
        g.FillPath(gorselFircasi, yol);

        // Üst ve alt kenar menü rengine karışır
        using var gecis = new LinearGradientBrush(alan, BackColor, BackColor, 90f)
        {
            InterpolationColors = new ColorBlend
            {
                Colors = [BackColor, Color.FromArgb(0, BackColor), Color.FromArgb(0, BackColor), BackColor],
                Positions = [0f, 0.25f, 0.72f, 1f]
            }
        };
        g.FillRectangle(gecis, alan);

        TextRenderer.DrawText(g, _yazi, _yaziFontu, new Rectangle(0, alan.Bottom, Width, S(22)), Tema.YaziSoluk,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _gorsel.Dispose();
            _yaziFontu.Dispose();
        }
        base.Dispose(disposing);
    }
}
