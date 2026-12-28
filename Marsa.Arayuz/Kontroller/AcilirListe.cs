namespace Marsa.Arayuz.Kontroller;

/// <summary>
/// Koyu temalı açılır liste. Standart liste beyaz göründüğü için kendini çizer.
/// </summary>
public class AcilirListe : ComboBox
{
    private const TextFormatFlags YaziBicimi = TextFormatFlags.Left | TextFormatFlags.VerticalCenter
                                             | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis;

    public AcilirListe()
    {
        SetStyle(ControlStyles.UserPaint
               | ControlStyles.AllPaintingInWmPaint
               | ControlStyles.OptimizedDoubleBuffer
               | ControlStyles.ResizeRedraw, true);
        DropDownStyle = ComboBoxStyle.DropDownList;
        DrawMode = DrawMode.OwnerDrawFixed;
        FlatStyle = FlatStyle.Flat;
        BackColor = Tema.Zemin;
        ForeColor = Tema.YaziAna;
    }

    // Kapalı hali: seçili yazı ve sağda küçük ok
    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.Clear(BackColor);

        int okGenisligi = Height;
        string metin = SelectedItem == null ? "Seçin" : GetItemText(SelectedItem) ?? "";
        Color renk = SelectedItem == null ? Tema.YaziSoluk : ForeColor;
        TextRenderer.DrawText(e.Graphics, metin, Font, new Rectangle(0, 0, Width - okGenisligi, Height), renk,
            YaziBicimi | TextFormatFlags.NoPadding);

        float x = Width - okGenisligi / 2f;
        float y = Height / 2f;
        float boy = Height / 7f;
        e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        using var kalem = new Pen(Focused ? Tema.Vurgu : Tema.YaziSoluk, 2f);
        e.Graphics.DrawLines(kalem, [new PointF(x - boy, y - boy / 2), new PointF(x, y + boy / 2), new PointF(x + boy, y - boy / 2)]);
    }

    // Açılan listedeki her satır
    protected override void OnDrawItem(DrawItemEventArgs e)
    {
        if (e.Index < 0)
        {
            return;
        }

        bool secili = (e.State & DrawItemState.Selected) != 0;
        using var firca = new SolidBrush(secili ? Tema.SeciliZemin : Tema.Zemin);
        e.Graphics.FillRectangle(firca, e.Bounds);
        TextRenderer.DrawText(e.Graphics, GetItemText(Items[e.Index]), Font, e.Bounds, ForeColor, YaziBicimi);
    }

    // Açılan liste en az en uzun seçenek kadar geniş olsun (kutu dar olsa bile seçenekler "..." ile kesilmesin)
    protected override void OnDropDown(EventArgs e)
    {
        int enGenis = Width;
        foreach (object secenek in Items)
        {
            int yazi = TextRenderer.MeasureText(GetItemText(secenek), Font, Size.Empty, TextFormatFlags.NoPrefix).Width;
            enGenis = Math.Max(enGenis, yazi + SystemInformation.VerticalScrollBarWidth + 8);
        }
        // Ekranın dışına taşmasın
        Rectangle ekran = Screen.FromControl(this).WorkingArea;
        DropDownWidth = Math.Min(enGenis, Math.Max(Width, ekran.Right - PointToScreen(Point.Empty).X));
        base.OnDropDown(e);
    }

    protected override void OnSelectedIndexChanged(EventArgs e)
    {
        base.OnSelectedIndexChanged(e);
        Invalidate();
    }

    protected override void OnGotFocus(EventArgs e)
    {
        base.OnGotFocus(e);
        Invalidate();
    }

    protected override void OnLostFocus(EventArgs e)
    {
        base.OnLostFocus(e);
        Invalidate();
    }
}
