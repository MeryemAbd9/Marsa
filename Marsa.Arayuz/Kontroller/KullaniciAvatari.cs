using System.Drawing.Drawing2D;

namespace Marsa.Arayuz.Kontroller;

/// <summary>
/// Yuvarlak kullanıcı simgesi (baş ve omuz). Kodla çizilir, fotoğraf kullanmaz.
/// </summary>
public class KullaniciAvatari : Control
{
    public KullaniciAvatari()
    {
        SetStyle(ControlStyles.SupportsTransparentBackColor
               | ControlStyles.OptimizedDoubleBuffer
               | ControlStyles.AllPaintingInWmPaint
               | ControlStyles.UserPaint
               | ControlStyles.ResizeRedraw, true);
        BackColor = Color.Transparent;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        float cap = Math.Min(Width, Height) - 3;
        if (cap < 10)
        {
            return;
        }

        Graphics g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        var daire = new RectangleF(1, 1, cap, cap);

        using var zemin = new SolidBrush(Tema.Kenarlik);
        g.FillEllipse(zemin, daire);

        // Omuzlar dairenin dışına taşmasın
        using var daireYolu = new GraphicsPath();
        daireYolu.AddEllipse(daire);
        g.SetClip(daireYolu);

        using var kisi = new SolidBrush(Tema.YaziSoluk);
        g.FillEllipse(kisi, 1 + cap * 0.33f, 1 + cap * 0.20f, cap * 0.34f, cap * 0.34f);
        g.FillEllipse(kisi, 1 + cap * 0.19f, 1 + cap * 0.60f, cap * 0.62f, cap * 0.60f);
        g.ResetClip();

        using var kalem = new Pen(Tema.Vurgu, 2f);
        g.DrawEllipse(kalem, daire);
    }
}
