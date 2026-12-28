using System.ComponentModel;
using System.Drawing.Drawing2D;

namespace Marsa.Arayuz.Kontroller;

/// <summary>
/// Yan menüdeki tek satır: ikon + yazı. Aktif olan öğe turkuaz çizilir.
/// </summary>
public class MenuOgesi : Control
{
    private bool _fareUzerinde;
    private bool _aktif;

    /// <summary>Segoe ikon fontundaki karakter.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string Ikon { get; set; } = "";

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Font? IkonFontu { get; set; }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int KoseYaricapi { get; set; } = 12;

    /// <summary>Öğe şu an açık olan sayfaya mı ait? Değişince yeniden çizilir.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool Aktif
    {
        get => _aktif;
        set
        {
            _aktif = value;
            Invalidate();
        }
    }

    public MenuOgesi()
    {
        SetStyle(ControlStyles.SupportsTransparentBackColor
               | ControlStyles.OptimizedDoubleBuffer
               | ControlStyles.AllPaintingInWmPaint
               | ControlStyles.UserPaint
               | ControlStyles.ResizeRedraw, true);
        BackColor = Color.Transparent;
        ForeColor = Tema.YaziMenu;
        Cursor = Cursors.Hand;
        Font = new Font("Segoe UI Semibold", 11f);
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

        if (_aktif || _fareUzerinde)
        {
            using GraphicsPath yol = Sekiller.YuvarlakDikdortgen(new Rectangle(0, 0, Width - 1, Height - 1), KoseYaricapi);

            // Aktif öğe: hafif turkuaz tonlu koyu zemin (parlak dolgu yok); fare üzerindeki öğe biraz açık
            using var firca = new SolidBrush(_aktif ? Tema.SeciliZemin : Tema.FareUzeri);
            e.Graphics.FillPath(firca, yol);

            if (_aktif)
            {
                // Solda ince turkuaz çizgi: seçili olduğu renkle değil, bu çizgiyle belli olur
                int kalinlik = Math.Max(2, Height / 14);
                int bosluk = Height / 4;
                using var cizgi = new SolidBrush(Tema.Vurgu);
                using GraphicsPath cubuk = Sekiller.YuvarlakDikdortgen(
                    new Rectangle(0, bosluk, kalinlik, Height - 2 * bosluk), Math.Max(1, kalinlik / 2));
                e.Graphics.FillPath(cizgi, cubuk);
            }
        }

        Color yaziRengi = _aktif ? Tema.YaziAna : ForeColor;

        // Soldaki kare alan ikona, kalan alan yazıya ayrılır
        var ikonAlani = new Rectangle(0, 0, Height, Height);
        var yaziAlani = new Rectangle(Height, 0, Width - Height, Height);

        // Seçili öğenin ikonu turkuaz (vurgu)
        TextRenderer.DrawText(e.Graphics, Ikon, IkonFontu ?? Font, ikonAlani, _aktif ? Tema.Vurgu : yaziRengi,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        TextRenderer.DrawText(e.Graphics, Text, Font, yaziAlani, yaziRengi,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter);
    }
}
