using System.Drawing.Drawing2D;
using Marsa.IsMantigi.Servisler;

namespace Marsa.Arayuz.Kontroller;

/// <summary>
/// "Liman durumu" kartı: solda dönen radar, sağda rıhtımların doluluk bilgisi, altta süs dalgası.
/// </summary>
public class LimanDurumKarti : YuvarlakPanel
{
    private const TextFormatFlags YaziBicimi = TextFormatFlags.Left | TextFormatFlags.VerticalCenter
                                             | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis;

    private const string KapsulMetni = "Rıhtım ve saha özeti";

    private readonly RadarKontrolu _radar = new();
    private readonly Font _rihtimFontu = new("Segoe UI", 9f);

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

        // Radar kartın yüksekliğini kullanır; sağdaki yazıya en az 125, geniş kartta 160 birim yer kalır
        int yukseklik = Math.Max(0, Height - S(24));
        int yaziYeri = Math.Clamp(Width * 2 / 5, S(125), S(160));
        int genislik = Math.Max(0, Math.Min(yukseklik, Width - yaziYeri - S(34)));
        _radar.Bounds = new Rectangle(S(12), S(12), genislik, yukseklik);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        if (_ozet == null || Width < S(160) || Height < S(120))
        {
            return;
        }

        Graphics g = e.Graphics;
        int x = _radar.Right + S(12);
        DalgayiCiz(g, x);
        YazilariCiz(g, _ozet, x, Width - x - S(10));
    }

    private void YazilariCiz(Graphics g, LimanOzeti ozet, int x, int genislik)
    {
        // Yazılar dalganın üstünde kalan alanda ortalanır
        int y = Math.Max(S(12), (Height - S(40) - S(94 + 19 * ozet.ToplamRihtim)) / 2);

        using Font baslikFontu = Sekiller.SiganFont(g, "Liman durumu", "Segoe UI", 13f, FontStyle.Bold, genislik);
        TextRenderer.DrawText(g, "Liman durumu", baslikFontu, new Rectangle(x, y, genislik, S(28)), Tema.YaziAna, YaziBicimi);

        KapsuluCiz(g, x, y + S(34), genislik);
        DolulukCiz(g, ozet, x, y + S(64), genislik);

        y += S(90);
        foreach (RihtimBilgisi rihtim in ozet.Rihtimlar)
        {
            string durum = rihtim.DoluMu ? "Dolu" : "Boş";
            Color renk = rihtim.DoluMu ? Tema.KartTuruncuVurgu : Tema.YaziSoluk;
            TextRenderer.DrawText(g, $"Rıhtım {rihtim.Numara}: {durum}", _rihtimFontu,
                new Rectangle(x, y, genislik, S(19)), renk, YaziBicimi);
            y += S(19);
        }
    }

    private void KapsuluCiz(Graphics g, int x, int y, int genislik)
    {
        using Font font = Sekiller.SiganFont(g, KapsulMetni, "Segoe UI", 8.5f, FontStyle.Regular, genislik - S(18));
        int metinGenisligi = Sekiller.YaziGenisligi(g, KapsulMetni, font);
        var kapsul = new Rectangle(x, y, Math.Min(genislik, metinGenisligi + S(20)), S(22));

        using GraphicsPath yol = Sekiller.YuvarlakDikdortgen(kapsul, kapsul.Height / 2);
        using var firca = new SolidBrush(Tema.Zemin);
        using var kalem = new Pen(Tema.Kenarlik);
        g.FillPath(firca, yol);
        g.DrawPath(kalem, yol);
        TextRenderer.DrawText(g, KapsulMetni, font, kapsul, Tema.YaziSoluk,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
    }

    // Yeşil nokta + "Doluluk:" beyaz, sayı yeşil
    private void DolulukCiz(Graphics g, LimanOzeti ozet, int x, int y, int genislik)
    {
        const string etiket = "Doluluk: ";
        string sayi = $"{ozet.DoluRihtim} / {ozet.ToplamRihtim} rıhtım";
        int yaziX = x + S(15);

        using var firca = new SolidBrush(Tema.Radar);
        g.FillEllipse(firca, x, y + S(7), S(9), S(9));

        using Font font = Sekiller.SiganFont(g, etiket + sayi, "Segoe UI", 10f, FontStyle.Bold, genislik - S(17));
        int etiketGenisligi = Sekiller.YaziGenisligi(g, etiket, font);

        TextRenderer.DrawText(g, etiket, font, new Rectangle(yaziX, y, etiketGenisligi, S(23)), Tema.YaziAna, YaziBicimi);
        TextRenderer.DrawText(g, sayi, font,
            new Rectangle(yaziX + etiketGenisligi, y, x + genislik - yaziX - etiketGenisligi, S(23)), Tema.Radar, YaziBicimi);
    }

    // Dalga sadece süstür, veri göstermez. Soldan yumuşakça belirir
    private void DalgayiCiz(Graphics g, int x)
    {
        float genislik = Width - x;
        float taban = Height - S(20);
        PointF[] noktalar =
        [
            new(x, taban),
            new(x + genislik * 0.2f, taban - S(1)),
            new(x + genislik * 0.55f, taban - S(15)),
            new(x + genislik * 0.85f, taban - S(2)),
            new(Width, taban)
        ];

        using var dolguYolu = new GraphicsPath();
        dolguYolu.AddCurve(noktalar, 0.5f);
        dolguYolu.AddLine(Width, Height, x, Height);
        dolguYolu.CloseFigure();

        // Degrade alanı bir piksel geniştir, yoksa sol kenarda ince bir çizgi kalır
        var alan = new RectangleF(x - 1, 0, genislik + 2, Height);
        using var dolgu = new LinearGradientBrush(alan, Color.FromArgb(0, Tema.Radar), Color.FromArgb(70, Tema.Radar), 0f);
        using var cizgi = new LinearGradientBrush(alan, Tema.Radar, Tema.Radar, 0f)
        {
            InterpolationColors = new ColorBlend
            {
                Colors = [Color.FromArgb(0, Tema.Radar), Tema.Radar, Color.FromArgb(120, Tema.Radar)],
                Positions = [0f, 0.55f, 1f]
            }
        };
        using var kalem = new Pen(cizgi, S(2));

        // Dalga kartın yuvarlak köşesinden taşmasın
        using GraphicsPath kartYolu = Sekiller.YuvarlakDikdortgen(new Rectangle(1, 1, Width - 3, Height - 3), KoseYaricapi);
        g.SetClip(kartYolu);
        g.FillPath(dolgu, dolguYolu);
        g.DrawCurve(kalem, noktalar, 0.5f);
        g.ResetClip();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _rihtimFontu.Dispose();
        }
        base.Dispose(disposing);
    }
}
