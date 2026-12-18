using System.ComponentModel;
using System.Drawing.Drawing2D;

namespace Marsa.Arayuz.Kontroller;

/// <summary>
/// Kodla çizilen çapa (Marsa logosu). Her boyutta keskin görünür.
/// </summary>
public class CapaLogo : Control
{
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Color CizgiRengi { get; set; } = Color.FromArgb(16, 78, 130);

    public CapaLogo()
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

        float b = Math.Min(Width, Height);
        float x = Width / 2f;
        float k = b / 20f;

        using var kalem = new Pen(CizgiRengi, Math.Max(2f, b / 14f))
        {
            StartCap = LineCap.Round,
            EndCap = LineCap.Round
        };

        e.Graphics.DrawEllipse(kalem, x - 2 * k, 1.5f * k, 4 * k, 4 * k);
        e.Graphics.DrawLine(kalem, x, 5.5f * k, x, 18 * k);
        e.Graphics.DrawLine(kalem, x - 4 * k, 8 * k, x + 4 * k, 8 * k);
        e.Graphics.DrawArc(kalem, x - 7 * k, 8 * k, 14 * k, 10 * k, 20, 140);
    }
}