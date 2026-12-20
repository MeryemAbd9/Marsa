using Marsa.IsMantigi.Servisler;

namespace Marsa.Arayuz.Kontroller;

/// <summary>
/// Tek bir rıhtımın boş mu dolu mu olduğunu gösteren küçük kart.
/// </summary>
public class RihtimKarti : YuvarlakPanel
{
    private const TextFormatFlags YaziBicimi = TextFormatFlags.Left | TextFormatFlags.VerticalCenter
                                             | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding
                                             | TextFormatFlags.EndEllipsis;

    private readonly RihtimDurumu _rihtim;
    private readonly Font _baslikFontu = new("Segoe UI", 12f, FontStyle.Bold);
    private readonly Font _durumFontu = new("Segoe UI", 9.5f);

    public RihtimKarti(RihtimDurumu rihtim)
    {
        _rihtim = rihtim;
        DolguRengi = Tema.PanelZemini;
        KenarRengi = Tema.Kenarlik;
    }

    // Ekran ölçeğine (DPI) göre piksel değeri
    private int S(int deger) => (int)Math.Round(deger * DeviceDpi / 96f);

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        bool dolu = _rihtim.GemiAdi != null;
        Color renk = dolu ? Tema.KartTuruncuVurgu : Tema.Radar;

        using var firca = new SolidBrush(renk);
        e.Graphics.FillEllipse(firca, S(18), Height / 2 - S(6), S(12), S(12));

        int x = S(44);
        int genislik = Width - x - S(8);
        TextRenderer.DrawText(e.Graphics, $"Rıhtım {_rihtim.Numara}", _baslikFontu,
            new Rectangle(x, Height / 2 - S(24), genislik, S(26)), Tema.YaziAna, YaziBicimi);
        TextRenderer.DrawText(e.Graphics, dolu ? $"Dolu: {_rihtim.GemiAdi}" : "Boş", _durumFontu,
            new Rectangle(x, Height / 2 + S(2), genislik, S(20)), renk, YaziBicimi);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _baslikFontu.Dispose();
            _durumFontu.Dispose();
        }
        base.Dispose(disposing);
    }
}
