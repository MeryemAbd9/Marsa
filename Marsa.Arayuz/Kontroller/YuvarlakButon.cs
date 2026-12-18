using System.ComponentModel;
using System.Drawing.Drawing2D;

namespace Marsa.Arayuz.Kontroller;

/// <summary>
/// Yuvarlak köşeli, degrade renkli düğme.
/// </summary>
public class YuvarlakButon : Control
{
    private bool _fareUzerinde;

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int KoseYaricapi { get; set; } = 12;

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Color Renk1 { get; set; } = Color.FromArgb(16, 38, 70);

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Color Renk2 { get; set; } = Color.FromArgb(24, 120, 160);

    public YuvarlakButon()
    {
        SetStyle(ControlStyles.SupportsTransparentBackColor
               | ControlStyles.OptimizedDoubleBuffer
               | ControlStyles.AllPaintingInWmPaint
               | ControlStyles.UserPaint
               | ControlStyles.ResizeRedraw, true);
        BackColor = Color.Transparent;
        ForeColor = Color.White;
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

        Color r1 = _fareUzerinde ? ControlPaint.Light(Renk1, 0.25f) : Renk1;
        Color r2 = _fareUzerinde ? ControlPaint.Light(Renk2, 0.25f) : Renk2;

        using GraphicsPath yol = Sekiller.YuvarlakDikdortgen(new Rectangle(0, 0, Width - 1, Height - 1), KoseYaricapi);
        using var firca = new LinearGradientBrush(ClientRectangle, r1, r2, 0f);
        e.Graphics.FillPath(firca, yol);

        TextRenderer.DrawText(e.Graphics, Text, Font, ClientRectangle, ForeColor,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
    }
}