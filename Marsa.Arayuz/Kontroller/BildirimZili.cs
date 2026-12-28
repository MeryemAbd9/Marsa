using System.ComponentModel;
using System.Drawing.Drawing2D;

namespace Marsa.Arayuz.Kontroller;

/// <summary>
/// Üst çubuktaki zil. Sayı 0'dan büyükse sağ üstünde kırmızı yuvarlak içinde sayı görünür
/// (müdür için: onay bekleyen kayıt başvuruları + şifre talepleri).
/// </summary>
public class BildirimZili : Control
{
    private readonly Font _ikonFontu = GirisFormu.IkonFontu(17f);
    private readonly Font _sayiFontu = new("Segoe UI", 7.5f, FontStyle.Bold);
    private int _sayi;
    private bool _fareUzerinde;

    public BildirimZili()
    {
        SetStyle(ControlStyles.SupportsTransparentBackColor | ControlStyles.OptimizedDoubleBuffer
               | ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        BackColor = Color.Transparent;
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int Sayi
    {
        get => _sayi;
        set { _sayi = Math.Max(0, value); Invalidate(); }
    }

    protected override void OnMouseEnter(EventArgs e)
    {
        base.OnMouseEnter(e);
        _fareUzerinde = true;
        Invalidate();
    }

    protected override void OnMouseLeave(EventArgs e)
    {
        base.OnMouseLeave(e);
        _fareUzerinde = false;
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        Color renk = _sayi > 0 || (_fareUzerinde && Cursor == Cursors.Hand) ? Tema.YaziAna : Tema.YaziSoluk;
        TextRenderer.DrawText(e.Graphics, "\uEA8F", _ikonFontu, ClientRectangle, renk,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);

        if (_sayi == 0)
        {
            return;
        }

        string yazi = _sayi > 99 ? "99+" : _sayi.ToString();
        float olcek = DeviceDpi / 96f;
        int cap = (int)(18 * olcek);
        int genislik = Math.Max(cap, TextRenderer.MeasureText(yazi, _sayiFontu, Size.Empty, TextFormatFlags.NoPadding).Width + (int)(8 * olcek));
        var alan = new Rectangle(Width - genislik - (int)(2 * olcek), (int)(2 * olcek), genislik, cap);

        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        using (GraphicsPath yol = Sekiller.YuvarlakDikdortgen(alan, cap / 2))
        using (var firca = new SolidBrush(Color.FromArgb(220, 53, 69)))
        {
            e.Graphics.FillPath(firca, yol);
        }
        TextRenderer.DrawText(e.Graphics, yazi, _sayiFontu, alan, Color.White,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _ikonFontu.Dispose();
            _sayiFontu.Dispose();
        }
        base.Dispose(disposing);
    }
}
