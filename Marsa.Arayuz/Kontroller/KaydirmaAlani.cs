namespace Marsa.Arayuz.Kontroller;

/// <summary>
/// Kartın içinde kendi kendine kayan alan (koyu kaydırma çubuğu). İçerik, Icerik paneline eklenir veya çizilir;
/// sayfa kaymaz, sadece bu alan kayar. İçerik yüksekliği IcerikYuksekligi ile verilir.
/// </summary>
public class KaydirmaAlani : Panel
{
    /// <summary>Kayan içerik: genişliği alanın genişliğine eşit tutulur, yüksekliği içeriğe göre verilir.</summary>
    public Panel Icerik { get; } = new CizimPaneli();

    public KaydirmaAlani()
    {
        AutoScroll = true;
        BackColor = Tema.PanelZemini;
        Icerik.BackColor = Tema.PanelZemini;
        Icerik.Location = Point.Empty;
        Controls.Add(Icerik);
        KoyuKaydirma.Uygula(this);
    }

    /// <summary>İçeriğin toplam yüksekliği; alandan uzunsa kaydırma çubuğu çıkar.</summary>
    public void IcerikYuksekligi(int yukseklik)
    {
        if (Icerik.Height != yukseklik)
        {
            Icerik.Height = yukseklik;
        }
    }

    /// <summary>Yeni bir kayıt gösterilince en üste döner.</summary>
    public void BasaDon() => AutoScrollPosition = Point.Empty;

    // Kaydırma çubuğu çıkınca/kaybolunca içerik genişliği alanın iç genişliğine uyar
    protected override void OnLayout(LayoutEventArgs e)
    {
        base.OnLayout(e);
        if (Icerik.Width != ClientSize.Width)
        {
            Icerik.Width = ClientSize.Width;
        }
    }

    // Titremesin diye çift tamponlu çizim yapan panel
    private sealed class CizimPaneli : Panel
    {
        public CizimPaneli()
        {
            DoubleBuffered = true;
            ResizeRedraw = true;
        }
    }
}
