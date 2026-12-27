using System.ComponentModel;
using System.Drawing.Drawing2D;

namespace Marsa.Arayuz.Kontroller;

/// <summary>Mesaj kutusunun türü: rengi ve ikonu buna göre seçilir. 0 = seçilmemiş.</summary>
public enum MesajTuru
{
    Bilgi = 1,
    Basari = 2,
    Uyari = 3,
    Hata = 4
}

/// <summary>
/// Görünür mesaj kutusu: yuvarlak köşe, renkli kenarlık, rengin açık tonunda zemin, solda ikon ve büyük yazı.
/// Yazı uzunsa alt satıra geçer; gereken yükseklik GerekenYukseklik ile bulunur.
/// Aynı çizim, kontrol olmayan yerlerde de (örn. boş tablonun ortası) Ciz ile kullanılabilir.
/// </summary>
public class MesajKutusu : Control
{
    private const TextFormatFlags YaziBicimi = TextFormatFlags.Left | TextFormatFlags.VerticalCenter
                                             | TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding;

    private static readonly Font YaziFontu = new("Segoe UI", 10f);
    private static readonly Font IkonFontu = GirisFormu.IkonFontu(14f);

    private MesajTuru _tur = MesajTuru.Bilgi;

    public MesajKutusu()
    {
        SetStyle(ControlStyles.OptimizedDoubleBuffer | ControlStyles.AllPaintingInWmPaint
               | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
        BackColor = Tema.PanelZemini;
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public MesajTuru Tur
    {
        get => _tur;
        set { _tur = value; Invalidate(); }
    }

    /// <summary>Verilen genişlikte yazının tamamı görünecek yükseklik.</summary>
    public int GerekenYukseklik(int genislik) => Yukseklik(genislik, Text, DeviceDpi / 96f);

    protected override void OnTextChanged(EventArgs e)
    {
        base.OnTextChanged(e);
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        e.Graphics.Clear(BackColor);
        Ciz(e.Graphics, new Rectangle(0, 0, Width - 1, Height - 1), _tur, Text, DeviceDpi / 96f);
    }

    /// <summary>Türün rengi: bilgi mavi, başarı yeşil, uyarı turuncu, hata kırmızı.</summary>
    public static Color Renk(MesajTuru tur) => tur switch
    {
        MesajTuru.Basari => Tema.Radar,
        MesajTuru.Uyari => Tema.KartTuruncuVurgu,
        MesajTuru.Hata => Tema.Hata,
        _ => Tema.KartMaviVurgu
    };

    // Segoe ikon karakterleri: bilgi, tamamlandı, uyarı, hata
    private static string Ikon(MesajTuru tur) => tur switch
    {
        MesajTuru.Basari => "\uE930",
        MesajTuru.Uyari => "\uE7BA",
        MesajTuru.Hata => "\uE783",
        _ => "\uE946"
    };

    /// <summary>Verilen genişlikte yazının tamamı görünecek yükseklik (en az 44 piksel).</summary>
    public static int Yukseklik(int genislik, string metin, float olcek)
    {
        int yaziGenisligi = Math.Max(1, genislik - YaziSolu(olcek) - (int)(12 * olcek));
        int yazi = TextRenderer.MeasureText(metin, YaziFontu, new Size(yaziGenisligi, int.MaxValue), YaziBicimi).Height;
        return Math.Max((int)(44 * olcek), yazi + (int)(20 * olcek));
    }

    /// <summary>Kutuyu verilen alana çizer.</summary>
    public static void Ciz(Graphics g, Rectangle alan, MesajTuru tur, string metin, float olcek)
    {
        Color renk = Renk(tur);
        int yaricap = (int)(10 * olcek);

        g.SmoothingMode = SmoothingMode.AntiAlias;
        using (GraphicsPath yol = Sekiller.YuvarlakDikdortgen(alan, yaricap))
        using (var zemin = new SolidBrush(AcikTon(renk)))
        using (var kenar = new Pen(renk, Math.Max(1f, 1.5f * olcek)))
        {
            g.FillPath(zemin, yol);
            g.DrawPath(kenar, yol);
        }

        // İkon solda dikey ortada, yazı yanında
        var ikonAlani = new Rectangle(alan.X + (int)(12 * olcek), alan.Y, (int)(24 * olcek), alan.Height);
        TextRenderer.DrawText(g, Ikon(tur), IkonFontu, ikonAlani, renk,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);

        int sol = YaziSolu(olcek);
        var yaziAlani = new Rectangle(alan.X + sol, alan.Y + (int)(8 * olcek),
            alan.Width - sol - (int)(12 * olcek), alan.Height - (int)(16 * olcek));
        TextRenderer.DrawText(g, metin, YaziFontu, yaziAlani, Tema.YaziAna, YaziBicimi);
    }

    private static int YaziSolu(float olcek) => (int)(46 * olcek);

    // Koyu zeminde rengin açık tonu: kart zemini ile rengin karışımı
    private static Color AcikTon(Color renk)
    {
        const float oran = 0.22f;
        Color zemin = Tema.PanelZemini;
        return Color.FromArgb(
            (int)(zemin.R + (renk.R - zemin.R) * oran),
            (int)(zemin.G + (renk.G - zemin.G) * oran),
            (int)(zemin.B + (renk.B - zemin.B) * oran));
    }
}
