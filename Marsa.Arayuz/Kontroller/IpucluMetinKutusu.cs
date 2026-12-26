using System.ComponentModel;

namespace Marsa.Arayuz.Kontroller;

/// <summary>
/// Boşken ipucu yazısını istenen renkte gösteren metin kutusu.
/// Hazır PlaceholderText her zaman Windows'un gri rengiyle çizilir; koyu zeminde okunmadığı için bu sınıf yazıldı.
/// </summary>
public class IpucluMetinKutusu : TextBox
{
    private const int WmPaint = 0x000F;
    private string _ipucu = "";

    /// <summary>Kutu boşken görünen yazı.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string Ipucu
    {
        get => _ipucu;
        set { _ipucu = value; Invalidate(); }
    }

    /// <summary>İpucu yazısının rengi.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Color IpucuRengi { get; set; } = Tema.YaziSoluk;

    // Windows kutuyu çizdikten sonra, kutu boşsa ipucu üstüne yazılır
    protected override void WndProc(ref Message m)
    {
        base.WndProc(ref m);
        if (m.Msg == WmPaint && TextLength == 0 && _ipucu.Length > 0)
        {
            using Graphics g = Graphics.FromHwnd(Handle);
            TextRenderer.DrawText(g, _ipucu, Font, new Rectangle(1, 0, ClientSize.Width - 2, ClientSize.Height),
                IpucuRengi, BackColor,
                TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis
                | TextFormatFlags.SingleLine);
        }
    }

    // Yazı silinince veya eklenince ipucu yeniden çizilsin/kaybolsun
    protected override void OnTextChanged(EventArgs e)
    {
        base.OnTextChanged(e);
        Invalidate();
    }
}
