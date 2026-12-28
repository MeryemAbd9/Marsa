using Marsa.Arayuz.Kontroller;
using Marsa.IsMantigi;
using Marsa.IsMantigi.Guvenlik;
using Marsa.IsMantigi.Servisler;
using Marsa.VeriErisim.Varliklar;

namespace Marsa.Arayuz;

/// <summary>
/// "Yardım" sayfası (bütün roller). Solda: rolün gördüğü ekranların açıklaması ve sık sorulan sorular
/// (soruya tıklayınca cevap açılır). Sağda: program hakkında bilgi ve iki not.
/// Metinler YardimServisi'nden gelir; kural sayıları ayarlardan okunur. Dar pencerede iki kart alt alta dizilir.
/// </summary>
public class YardimSayfasi : Panel
{
    private const TextFormatFlags Bicim = TextFormatFlags.Left | TextFormatFlags.Top | TextFormatFlags.WordBreak
                                        | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding;

    private static readonly Font BaslikFontu = new("Segoe UI", 12f, FontStyle.Bold);
    private static readonly Font AltBaslikFontu = new("Segoe UI Semibold", 10.5f);
    private static readonly Font YaziFontu = new("Segoe UI", 10f);
    private static readonly Font KucukFont = new("Segoe UI", 9f);
    private static readonly Font AdFontu = new("Segoe UI", 22f, FontStyle.Bold);
    private static readonly Font SayfaIkonFontu = GirisFormu.IkonFontu(14f);
    private static readonly Font OkFontu = GirisFormu.IkonFontu(10f);

    private readonly ServisKurulumu _servisler;
    private readonly Kullanici _kullanici;
    private readonly string _surum;

    private readonly TableLayoutPanel _tablo = new() { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 2 };
    private readonly YuvarlakPanel _solKart = new();
    private readonly YuvarlakPanel _sagKart = new();
    private readonly KaydirmaAlani _solAlan = new();
    private readonly KaydirmaAlani _sagAlan = new();
    private bool _dar;

    private List<YardimBolumu> _rehber = [];
    private List<SikSorulanSoru> _sorular = [];
    private string? _hata;
    private readonly HashSet<int> _acikSorular = [];

    // Çizim sırasında soruların tıklanabilir alanları (içerik koordinatlarında)
    private readonly List<(Rectangle Alan, int Sira)> _soruAlanlari = [];

    public YardimSayfasi(ServisKurulumu servisler, Kullanici kullanici)
    {
        _servisler = servisler;
        _kullanici = kullanici;
        _surum = SurumYazisi();
        Padding = new Padding(S(16), S(16), S(16), S(16));

        KartHazirla(_solKart, _solAlan, genislik => SolCiz(null, genislik), g => SolCiz(g, _solAlan.Icerik.Width));
        KartHazirla(_sagKart, _sagAlan, genislik => SagCiz(null, genislik), g => SagCiz(g, _sagAlan.Icerik.Width));

        // Soruya tıklayınca cevap açılır / kapanır; soru üstünde el imleci.
        // İçerik resimden kopyalandığı için fare konumu önce içeriğin kendi koordinatına çevrilir.
        _solAlan.Icerik.MouseClick += (s, e) => SoruyaTiklandi(_solAlan.IcerikNoktasi(e.Location));
        _solAlan.Icerik.MouseMove += (s, e) =>
        {
            Point nokta = _solAlan.IcerikNoktasi(e.Location);
            _solAlan.Icerik.Cursor = _soruAlanlari.Any(a => a.Alan.Contains(nokta)) ? Cursors.Hand : Cursors.Default;
        };

        _tablo.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 200f / 3));
        _tablo.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / 3));
        _tablo.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        _tablo.RowStyles.Add(new RowStyle(SizeType.Absolute, 0));
        _solKart.Margin = new Padding(0, 0, S(16), 0);
        _sagKart.Margin = Padding.Empty;
        _tablo.Controls.Add(_solKart, 0, 0);
        _tablo.Controls.Add(_sagKart, 1, 0);
        Controls.Add(_tablo);
    }

    /// <summary>Metinleri yeniden okur (müdür bir ayarı değiştirdiyse yeni sayı görünür).</summary>
    public void Yenile()
    {
        try
        {
            _rehber = _servisler.YardimServisi.EkranRehberi(_kullanici.Rol);
            _sorular = _servisler.YardimServisi.SikSorulanlar(_kullanici.Rol);
            _hata = null;
        }
        catch (Exception ex)
        {
            _sorular = [];
            _hata = "Sorular yüklenemedi: " + ex.Message;
        }
        _solAlan.Yenile();
        _sagAlan.Yenile();
        DuzeniAyarla();
    }

    // Ekran ölçeğine (DPI) göre piksel değeri
    private int S(int deger) => (int)Math.Round(deger * DeviceDpi / 96f);

    private float Olcek => DeviceDpi / 96f;

    // Proje dosyasındaki <Version> (örn. 1.0.0) "1.0" olarak gösterilir; setup da aynı numarayı kullanır
    private static string SurumYazisi() =>
        Version.TryParse(Application.ProductVersion, out Version? surum) ? surum.ToString(2) : Application.ProductVersion;

    private void KartHazirla(YuvarlakPanel kart, KaydirmaAlani alan, Func<int, int> yukseklik, Action<Graphics> ciz)
    {
        kart.Dock = DockStyle.Fill;
        kart.KoseYaricapi = S(16);
        kart.DolguRengi = Tema.PanelZemini;
        kart.KenarRengi = Tema.Kenarlik;
        kart.Padding = new Padding(S(4), S(8), S(4), S(8));

        alan.Dock = DockStyle.Fill;
        alan.BackColor = Tema.PanelZemini;
        alan.Icerik.BackColor = Tema.PanelZemini;
        alan.YukseklikHesabi = yukseklik;
        // Yardım tamamen kodla çizilir: içerik bir kez resme çizilir, kaydırırken sadece resim kopyalanır.
        // Resim sadece soru açılıp kapanınca (Yenile) veya genişlik değişince yeniden çizilir.
        alan.ResimdenCiz = true;
        alan.Icerik.Paint += (s, e) => ciz(e.Graphics);
        kart.Controls.Add(alan);
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        DuzeniAyarla();
    }

    // Geniş pencerede yan yana (%67 / %33), dar pencerede alt alta: sağdaki kart içeriği kadar yükseklikte alta iner
    private void DuzeniAyarla()
    {
        int genislik = ClientSize.Width - Padding.Horizontal;
        if (genislik <= 0)
        {
            return;
        }

        _dar = genislik < S(900);
        _tablo.SuspendLayout();
        if (_dar)
        {
            _tablo.ColumnStyles[0].Width = 100;
            _tablo.ColumnStyles[1].Width = 0;
            _tablo.SetCellPosition(_sagKart, new TableLayoutPanelCellPosition(0, 1));
            // İçerik yüksekliği + kartın üst/alt iç boşluğu + kenarlık payı (yoksa gereksiz kaydırma çubuğu çıkar)
            int sagYukseklik = SagCiz(null, genislik - _sagKart.Padding.Horizontal) + _sagKart.Padding.Vertical + S(4);
            // Alttaki kart en fazla sayfanın %55'i kadar olur; rehbere de yer kalsın
            int enFazla = Math.Max(S(160), (ClientSize.Height - Padding.Vertical) * 55 / 100);
            _tablo.RowStyles[1].Height = Math.Min(sagYukseklik, enFazla);
            _solKart.Margin = new Padding(0, 0, 0, S(16));
        }
        else
        {
            _tablo.ColumnStyles[0].Width = 200f / 3;
            _tablo.ColumnStyles[1].Width = 100f / 3;
            _tablo.SetCellPosition(_sagKart, new TableLayoutPanelCellPosition(1, 0));
            _tablo.RowStyles[1].Height = 0;
            _solKart.Margin = new Padding(0, 0, S(16), 0);
        }
        _tablo.ResumeLayout();
    }

    private void SoruyaTiklandi(Point nokta)
    {
        foreach (var (alan, sira) in _soruAlanlari)
        {
            if (alan.Contains(nokta))
            {
                if (!_acikSorular.Remove(sira))
                {
                    _acikSorular.Add(sira);
                }
                _solAlan.Yenile();
                return;
            }
        }
    }

    // ---------- Çizim: g null ise sadece ölçülür ----------

    // Ölçülen yazı yükseklikleri saklanır: kaydırırken her çizimde aynı yazılar yeniden ölçülmez.
    // Genişlik de anahtarda olduğu için pencere boyu değişince yeni genişlik ayrıca ölçülür.
    private readonly Dictionary<(string Metin, Font Font, int Genislik), int> _yukseklikler = [];

    private int YaziYuksekligi(string metin, Font font, int genislik)
    {
        if (genislik <= 0)
        {
            return 0;
        }
        if (!_yukseklikler.TryGetValue((metin, font, genislik), out int yukseklik))
        {
            if (_yukseklikler.Count > 5000)
            {
                _yukseklikler.Clear();    // pencere çok kez boyutlanırsa bellek büyümesin
            }
            yukseklik = TextRenderer.MeasureText(metin, font, new Size(genislik, int.MaxValue), Bicim).Height;
            _yukseklikler[(metin, font, genislik)] = yukseklik;
        }
        return yukseklik;
    }

    // Kutu ekranın görünen kısmında değilse çizilmez (sadece yüksekliği sayılır)
    private static bool Gorunmuyor(Graphics g, Rectangle alan) => !g.ClipBounds.IntersectsWith(alan);

    // Yazıyı çizer (g varsa) ve yüksekliğini verir
    private int Yazi(Graphics? g, string metin, Font font, Color renk, int x, int y, int genislik)
    {
        int yukseklik = YaziYuksekligi(metin, font, genislik);
        if (g != null)
        {
            TextRenderer.DrawText(g, metin, font, new Rectangle(x, y, genislik, yukseklik), renk, Bicim);
        }
        return yukseklik;
    }

    private void Kutu(Graphics? g, Rectangle alan, Color dolgu, Color? kenar = null)
    {
        if (g == null)
        {
            return;
        }
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        using var yol = Sekiller.YuvarlakDikdortgen(alan, S(12));
        using var firca = new SolidBrush(dolgu);
        g.FillPath(firca, yol);
        if (kenar != null)
        {
            using var kalem = new Pen(kenar.Value);
            g.DrawPath(kalem, yol);
        }
    }

    private int BolumBasligi(Graphics? g, string baslik, string aciklama, int x, int y, int genislik)
    {
        int ust = y;
        y += Yazi(g, baslik, BaslikFontu, Tema.YaziAna, x, y, genislik) + S(2);
        y += Yazi(g, aciklama, KucukFont, Tema.YaziSoluk, x, y, genislik);
        return y - ust;
    }

    private int SolCiz(Graphics? g, int genislik)
    {
        int x = S(16);
        int icGenislik = Math.Max(S(100), genislik - 2 * x);
        int y = S(10);
        // Tıklama alanları sadece gerçek çizimde kaydedilir (ölçüm farklı genişlikle yapılabilir)
        if (g != null)
        {
            _soruAlanlari.Clear();
        }

        // Ekran rehberi
        y += BolumBasligi(g, "Ekran rehberi",
            $"Rolünüz: {HesapGorunumu.RolAdi(_kullanici.Rol)} · sadece sizin kullandığınız ekranlar", x, y, icGenislik);
        y += S(12);
        foreach (YardimBolumu bolum in _rehber)
        {
            y += RehberKutusu(g, bolum, x, y, icGenislik) + S(10);
        }

        // Sık sorulan sorular
        y += S(12);
        y += BolumBasligi(g, "Sık sorulan sorular", "Soruya tıklayınca cevabı açılır, tekrar tıklayınca kapanır.",
            x, y, icGenislik);
        y += S(12);
        if (_hata != null)
        {
            int yukseklik = MesajKutusu.Yukseklik(icGenislik, _hata, Olcek);
            if (g != null)
            {
                MesajKutusu.Ciz(g, new Rectangle(x, y, icGenislik, yukseklik), MesajTuru.Hata, _hata, Olcek);
            }
            y += yukseklik + S(10);
        }
        for (int i = 0; i < _sorular.Count; i++)
        {
            y += SoruKutusu(g, _sorular[i], i, x, y, icGenislik) + S(8);
        }
        return y + S(8);
    }

    // Solda ikon dairesi, sağında başlık, açıklama ve madde işaretli adımlar
    private int RehberKutusu(Graphics? g, YardimBolumu bolum, int x, int y, int genislik)
    {
        int ic = S(14);
        int ikon = S(36);
        int yaziX = x + ic + ikon + S(12);
        int yaziGenislik = Math.Max(S(60), x + genislik - ic - yaziX);
        int madde = S(14);

        // Önce yükseklik ölçülür, sonra kutu ve içi çizilir
        int icerik = YaziYuksekligi(bolum.Baslik, AltBaslikFontu, yaziGenislik) + S(2)
                     + YaziYuksekligi(bolum.Aciklama, YaziFontu, yaziGenislik)
                     + bolum.Adimlar.Sum(a => S(6) + YaziYuksekligi(a, YaziFontu, yaziGenislik - madde));
        int yukseklik = Math.Max(ikon, icerik) + 2 * ic;
        if (g == null || Gorunmuyor(g, new Rectangle(x, y, genislik, yukseklik)))
        {
            return yukseklik;
        }

        Kutu(g, new Rectangle(x, y, genislik, yukseklik), Tema.Zemin, Tema.Kenarlik);
        var daire = new Rectangle(x + ic, y + ic, ikon, ikon);
        using (var firca = new SolidBrush(Tema.SeciliZemin))
        using (var kalem = new Pen(Color.FromArgb(110, Tema.Vurgu)))
        {
            g.FillEllipse(firca, daire);
            g.DrawEllipse(kalem, daire);
        }
        TextRenderer.DrawText(g, AnaForm.SayfaBilgisi(bolum.Sayfa).Ikon, SayfaIkonFontu, daire, Tema.Vurgu,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);

        int yy = y + ic;
        yy += Yazi(g, bolum.Baslik, AltBaslikFontu, Tema.YaziAna, yaziX, yy, yaziGenislik) + S(2);
        yy += Yazi(g, bolum.Aciklama, YaziFontu, Tema.YaziMenu, yaziX, yy, yaziGenislik);
        foreach (string adim in bolum.Adimlar)
        {
            yy += S(6);
            TextRenderer.DrawText(g, "•", YaziFontu, new Point(yaziX, yy), Tema.Vurgu, TextFormatFlags.NoPadding);
            yy += Yazi(g, adim, YaziFontu, Tema.YaziSoluk, yaziX + madde, yy, yaziGenislik - madde);
        }
        return yukseklik;
    }

    // Soru satırı; açıksa altında cevap. Sağda aşağı / yukarı ok.
    private int SoruKutusu(Graphics? g, SikSorulanSoru soru, int sira, int x, int y, int genislik)
    {
        int ic = S(12);
        int ok = S(24);
        int yaziGenislik = Math.Max(S(60), genislik - 2 * ic - ok - S(8));
        bool acik = _acikSorular.Contains(sira);

        int soruYuksekligi = YaziYuksekligi(soru.Soru, AltBaslikFontu, yaziGenislik);
        int cevapYuksekligi = acik ? S(8) + YaziYuksekligi(soru.Cevap, YaziFontu, yaziGenislik) : 0;
        int yukseklik = soruYuksekligi + cevapYuksekligi + 2 * ic;
        if (g == null)
        {
            return yukseklik;
        }
        // Tıklama alanı görünmese de kaydedilir (kaydırınca tıklanabilsin), çizim sadece görünende yapılır
        _soruAlanlari.Add((new Rectangle(x, y, genislik, yukseklik), sira));
        if (Gorunmuyor(g, new Rectangle(x, y, genislik, yukseklik)))
        {
            return yukseklik;
        }

        Kutu(g, new Rectangle(x, y, genislik, yukseklik), acik ? Tema.FareUzeri : Tema.Zemin,
            acik ? Color.FromArgb(150, Tema.Vurgu) : Tema.Kenarlik);
        Yazi(g, soru.Soru, AltBaslikFontu, Tema.YaziAna, x + ic, y + ic, yaziGenislik);
        TextRenderer.DrawText(g, acik ? "\uE70E" : "\uE70D", OkFontu,
            new Rectangle(x + genislik - ic - ok, y + ic, ok, soruYuksekligi), Tema.Vurgu,
            TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        if (acik)
        {
            Yazi(g, soru.Cevap, YaziFontu, Tema.YaziMenu, x + ic, y + ic + soruYuksekligi + S(8), yaziGenislik);
        }
        return yukseklik;
    }

    private int SagCiz(Graphics? g, int genislik)
    {
        ProgramBilgisi bilgi = YardimServisi.Hakkinda();
        int x = S(16);
        int icGenislik = Math.Max(S(100), genislik - 2 * x);
        int y = S(10);

        y += Yazi(g, "Program hakkında", BaslikFontu, Tema.YaziAna, x, y, icGenislik) + S(14);
        y += Yazi(g, bilgi.Ad, AdFontu, Tema.YaziAna, x, y, icGenislik);
        y += Yazi(g, bilgi.Aciklama, YaziFontu, Tema.Vurgu, x, y, icGenislik) + S(10);

        // Sürüm etiketi
        string surum = "Sürüm " + _surum;
        if (g != null)
        {
            using var font = new Font("Segoe UI Semibold", 9f);
            int etiketGenisligi = Sekiller.YaziGenisligi(g, surum, font) + S(20);
            Sekiller.DurumEtiketiCiz(g, surum, font, Tema.Vurgu, new Rectangle(x, y, etiketGenisligi, S(24)), Olcek);
        }
        y += S(24) + S(14);

        y += Yazi(g, bilgi.Proje, YaziFontu, Tema.YaziMenu, x, y, icGenislik) + S(10);
        y += Yazi(g, $"Giriş yapan: {_kullanici.AdSoyad} · {HesapGorunumu.RolAdi(_kullanici.Rol)}", KucukFont,
            Tema.YaziSoluk, x, y, icGenislik) + S(16);

        // İki not: fiyatlar örnektir (bilgi), asistan yapay zekâ kullanır (uyarı)
        MesajTuru[] turler = [MesajTuru.Bilgi, MesajTuru.Uyari];
        for (int i = 0; i < bilgi.Notlar.Count; i++)
        {
            int yukseklik = MesajKutusu.Yukseklik(icGenislik, bilgi.Notlar[i], Olcek);
            if (g != null)
            {
                MesajKutusu.Ciz(g, new Rectangle(x, y, icGenislik, yukseklik), turler[Math.Min(i, turler.Length - 1)],
                    bilgi.Notlar[i], Olcek);
            }
            y += yukseklik + S(10);
        }
        return y + S(4);
    }
}
