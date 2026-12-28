using System.ComponentModel;
using System.Drawing.Drawing2D;

namespace Marsa.Arayuz.Kontroller;

/// <summary>
/// Yuvarlak köşeli düğme. Renk1 ile Renk2 aynıysa düz renk çizilir (temada hep böyle kullanılır).
/// İnce kenar: KenarRengi verilmezse dolguya göre Tema.DugmeKenari'ndan seçilir.
/// </summary>
public class YuvarlakButon : Control
{
    private bool _fareUzerinde;

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int KoseYaricapi { get; set; } = 12;

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Color Renk1 { get; set; } = Tema.VurguKoyu;

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Color Renk2 { get; set; } = Tema.VurguKoyu;

    /// <summary>İnce kenar rengi. Boşsa (Color.Empty) dolguya göre otomatik seçilir.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Color KenarRengi { get; set; } = Color.Empty;

    public YuvarlakButon()
    {
        SetStyle(ControlStyles.SupportsTransparentBackColor
               | ControlStyles.OptimizedDoubleBuffer
               | ControlStyles.AllPaintingInWmPaint
               | ControlStyles.UserPaint
               | ControlStyles.ResizeRedraw, true);
        BackColor = Color.Transparent;
        ForeColor = Tema.YaziAna;
        Cursor = Cursors.Hand;
        Font = new Font("Segoe UI Semibold", 12f);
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
        if (Width < 2 || Height < 2)
        {
            return;
        }

        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;

        // Fare üstündeyken hafifçe açılır
        Color r1 = _fareUzerinde ? ControlPaint.Light(Renk1, 0.2f) : Renk1;
        Color r2 = _fareUzerinde ? ControlPaint.Light(Renk2, 0.2f) : Renk2;

        using GraphicsPath yol = Sekiller.YuvarlakDikdortgen(new Rectangle(0, 0, Width - 1, Height - 1), KoseYaricapi);
        using Brush firca = r1 == r2 ? new SolidBrush(r1) : new LinearGradientBrush(ClientRectangle, r1, r2, 0f);
        e.Graphics.FillPath(firca, yol);

        Color kenar = KenarRengi.IsEmpty ? Tema.DugmeKenari(Renk1) : KenarRengi;
        if (!kenar.IsEmpty)
        {
            using var kalem = new Pen(kenar);
            e.Graphics.DrawPath(kalem, yol);
        }

        TextRenderer.DrawText(e.Graphics, Text, Font, ClientRectangle, ForeColor,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
    }
}
