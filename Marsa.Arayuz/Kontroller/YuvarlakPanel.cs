using System.ComponentModel;
using System.Drawing.Drawing2D;

namespace Marsa.Arayuz.Kontroller;

/// <summary>
/// Köşeleri yuvarlak panel. Dolgu ve kenar rengi ayarlanabilir.
/// </summary>
public class YuvarlakPanel : Panel
{
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int KoseYaricapi { get; set; } = 16;

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Color DolguRengi { get; set; } = Color.White;

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Color KenarRengi { get; set; } = Color.Transparent;

    public YuvarlakPanel()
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
        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;

        using GraphicsPath yol = Sekiller.YuvarlakDikdortgen(new Rectangle(0, 0, Width - 1, Height - 1), KoseYaricapi);
        using var firca = new SolidBrush(DolguRengi);
        e.Graphics.FillPath(firca, yol);

        if (KenarRengi != Color.Transparent)
        {
            using var kalem = new Pen(KenarRengi, 1.5f);
            e.Graphics.DrawPath(kalem, yol);
        }
    }
}