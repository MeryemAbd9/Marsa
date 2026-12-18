using Marsa.IsMantigi.Servisler;

namespace Marsa.Arayuz.Kontroller;

/// <summary>
/// "Liman durumu" kartı: solda dönen radar, sağda rıhtımların doluluk bilgisi.
/// </summary>
public class LimanDurumKarti : YuvarlakPanel
{
    private const TextFormatFlags YaziBicimi = TextFormatFlags.Left | TextFormatFlags.VerticalCenter
                                             | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis;

    private readonly RadarKontrolu _radar = new();
    private readonly Font _baslikFontu = new("Segoe UI", 12f, FontStyle.Bold);
    private readonly Font _dolulukFontu = new("Segoe UI Semibold", 10.5f);
    private readonly Font _rihtimFontu = new("Segoe UI", 9.5f);

    private LimanOzeti? _ozet;

    public LimanDurumKarti()
    {
        DolguRengi = Tema.PanelZemini;
        KenarRengi = Tema.Kenarlik;
        Controls.Add(_radar);
    }

    /// <summary>Doluluk bilgisini günceller. Her dolu rıhtım radarda bir nokta olur.</summary>
    public void Goster(LimanOzeti ozet)
    {
        _ozet = ozet;
        _radar.NoktaSayisi = ozet.DoluRihtim;
        Invalidate();
    }

    // Ekran ölçeğine (DPI) göre piksel değeri
    private int S(int deger) => (int)Math.Round(deger * DeviceDpi / 96f);

    protected override void OnLayout(LayoutEventArgs e)
    {
        base.OnLayout(e);

        // Radar kare kalır; kartın yarısını geçmez ve yazıya en az 120 birim yer bırakır
        int enFazlaGenislik = Math.Min(Width / 2 - S(16), Width - S(120 + 34));
        int boyut = Math.Max(0, Math.Min(Height - S(24), enFazlaGenislik));
        _radar.Bounds = new Rectangle(S(12), (Height - boyut) / 2, boyut, boyut);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        if (_ozet == null)
        {
            return;
        }

        int x = _radar.Right + S(14);
        int genislik = Width - x - S(8);
        int y = Math.Max(S(12), (Height - S(62 + 20 * _ozet.ToplamRihtim)) / 2);

        TextRenderer.DrawText(e.Graphics, "Liman durumu", _baslikFontu,
            new Rectangle(x, y, genislik, S(26)), Tema.YaziAna, YaziBicimi);
        TextRenderer.DrawText(e.Graphics, $"Dolu rıhtım: {_ozet.DoluRihtim} / {_ozet.ToplamRihtim}", _dolulukFontu,
            new Rectangle(x, y + S(30), genislik, S(24)), Tema.Vurgu, YaziBicimi);

        y += S(60);
        foreach (RihtimBilgisi rihtim in _ozet.Rihtimlar)
        {
            string durum = rihtim.DoluMu ? "Dolu" : "Boş";
            Color renk = rihtim.DoluMu ? Tema.KartTuruncuVurgu : Tema.Radar;
            TextRenderer.DrawText(e.Graphics, $"Rıhtım {rihtim.Numara}: {durum}", _rihtimFontu,
                new Rectangle(x, y, genislik, S(20)), renk, YaziBicimi);
            y += S(20);
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _baslikFontu.Dispose();
            _dolulukFontu.Dispose();
            _rihtimFontu.Dispose();
        }
        base.Dispose(disposing);
    }
}
