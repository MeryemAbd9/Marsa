using System.ComponentModel;
using System.Drawing.Drawing2D;

namespace Marsa.Arayuz.Kontroller;

/// <summary>
/// Ekranın sağ altındaki yuvarlak, robot ikonlu asistan düğmesi (laciverten turkuaza degrade).
/// Panel açıkken ikon "kapat" (X) olur. Region ile gerçekten yuvarlaktır; köşelerden alttaki sayfa görünür.
/// </summary>
public class AsistanDugmesi : Control
{
    private const string RobotIkonu = "\uE99A";
    private const string KapatIkonu = "\uE711";

    private readonly Font _ikonFontu = GirisFormu.IkonFontu(19f);
    private bool _fareUzerinde;
    private bool _acik;

    public AsistanDugmesi()
    {
        SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint
               | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        BackColor = Tema.AktifMavi;
        Cursor = Cursors.Hand;
    }

    /// <summary>Panel açıkken true: ikon X olur.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool Acik
    {
        get => _acik;
        set { _acik = value; Invalidate(); }
    }

    protected override void OnSizeChanged(EventArgs e)
    {
        base.OnSizeChanged(e);
        using var yol = new GraphicsPath();
        yol.AddEllipse(0, 0, Width, Height);
        Region = new Region(yol);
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
        if (Width < 2 || Height < 2)
        {
            return;
        }

        e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
        float acik = _fareUzerinde ? 0.25f : 0f;
        using var firca = new LinearGradientBrush(ClientRectangle,
            ControlPaint.Light(Tema.AktifMavi, acik), ControlPaint.Light(Tema.AktifTurkuaz, acik), 45f);
        e.Graphics.FillEllipse(firca, 0, 0, Width - 1, Height - 1);

        TextRenderer.DrawText(e.Graphics, _acik ? KapatIkonu : RobotIkonu, _ikonFontu, ClientRectangle, Color.White,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
    }
}
