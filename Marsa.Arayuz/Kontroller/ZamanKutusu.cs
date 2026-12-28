using System.ComponentModel;
using System.Globalization;

namespace Marsa.Arayuz.Kontroller;

/// <summary>
/// Tarih ve saat yazılan kutu (gün.ay.yıl saat:dakika).
/// </summary>
public class ZamanKutusu : MaskedTextBox
{
    private const string Bicim = "dd.MM.yyyy HH:mm";

    public ZamanKutusu() : base("00/00/0000 00:00")
    {
        // Maskedeki "/" işareti Türkçe kültürde nokta olarak görünür
        Culture = CultureInfo.GetCultureInfo("tr-TR");
        Zaman = DateTime.Now;
    }

    /// <summary>Kutudaki zaman. Yazılan tarih geçersizse anlaşılır bir hata verir.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public DateTime Zaman
    {
        get => DateTime.TryParseExact(Text, Bicim, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime zaman)
            ? zaman
            : throw new ArgumentException("Tarih ve saati gün.ay.yıl saat:dakika olarak yazın.");
        set
        {
            Text = value.ToString(Bicim, CultureInfo.InvariantCulture);
            BasaKaydir();
        }
    }

    // Kutu dar veya gizliyken yazı konunca Windows yazıyı sona kaydırır ve kutu genişleyince geri almaz;
    // tarihin başı ("28.") kesik görünüyordu. Yazılırken (odaktayken) kullanıcının imlecine dokunulmaz.
    private void BasaKaydir()
    {
        if (Focused)
        {
            return;
        }
        SelectionStart = 0;
        SelectionLength = 0;
        if (IsHandleCreated)
        {
            ScrollToCaret();
        }
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        BasaKaydir();
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        BasaKaydir();
    }

    protected override void OnVisibleChanged(EventArgs e)
    {
        base.OnVisibleChanged(e);
        BasaKaydir();
    }
}
