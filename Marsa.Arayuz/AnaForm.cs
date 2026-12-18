using System.Globalization;
using Marsa.Arayuz.Kontroller;
using Marsa.IsMantigi;
using Marsa.IsMantigi.Guvenlik;
using Marsa.IsMantigi.Servisler;
using Marsa.VeriErisim.Enumlar;
using Marsa.VeriErisim.Varliklar;

namespace Marsa.Arayuz;

/// <summary>
/// Ana ekran: sağda yan menü, üstte tarih ve kullanıcı bilgisi, ortada seçilen sayfa.
/// </summary>
public class AnaForm : Form
{
    private readonly ServisKurulumu _servisler;
    private readonly Kullanici _kullanici;
    private readonly List<MenuOgesi> _menuOgeleri = [];

    private Label _lblTarih = null!;
    private Label _lblSayfaBasligi = null!;
    private Label _lblHata = null!;
    private Panel _anaSayfa = null!;
    private TableLayoutPanel _hazirlananSayfa = null!;
    private TableLayoutPanel _kartAlani = null!;

    /// <summary>
    /// "Çıkış yap" ile kapandıysa true, pencere X ile kapatıldıysa false.
    /// </summary>
    public bool CikisYapildi { get; private set; }

    public AnaForm(ServisKurulumu servisler, Kullanici kullanici)
    {
        _servisler = servisler;
        _kullanici = kullanici;

        Text = "Marsa — Ana ekran";
        BackColor = Tema.Zemin;
        WindowState = FormWindowState.Maximized;
        MinimumSize = new Size(S(1024), S(650));
        DoubleBuffered = true;

        // Dock sırası: son eklenen önce yerleşir. Menü tüm yüksekliği, içerik kalan yeri alır.
        HazirlananSayfayiOlustur();
        AnaSayfayiOlustur();
        UstCubuguOlustur();
        YanMenuyuOlustur();

        // Pencere her öne geldiğinde tarih yenilenir (gece açık kalırsa eski tarih kalmasın)
        Activated += (s, e) => _lblTarih.Text =
            DateTime.Now.ToString("d MMMM yyyy dddd", CultureInfo.GetCultureInfo("tr-TR"));
    }

    // Ekran ölçeğine (DPI) göre piksel değeri
    private int S(int deger) => (int)Math.Round(deger * DeviceDpi / 96f);

    // Henüz yapılmamış sayfalarda görünen alan
    private void HazirlananSayfayiOlustur()
    {
        _hazirlananSayfa = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2
        };
        _hazirlananSayfa.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        _hazirlananSayfa.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
        _hazirlananSayfa.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
        Controls.Add(_hazirlananSayfa);

        _lblSayfaBasligi = YeniEtiket("", 26f, FontStyle.Bold, Tema.YaziAna, ContentAlignment.BottomCenter);
        _lblSayfaBasligi.Dock = DockStyle.Fill;
        _hazirlananSayfa.Controls.Add(_lblSayfaBasligi, 0, 0);

        var lblBilgi = YeniEtiket("Bu ekran hazırlanıyor", 12f, FontStyle.Regular, Tema.YaziSoluk, ContentAlignment.TopCenter);
        lblBilgi.Dock = DockStyle.Fill;
        _hazirlananSayfa.Controls.Add(lblBilgi, 0, 1);
    }

    // Ana sayfa: üstte karşılama banner'ı, altında istatistik kartları
    private void AnaSayfayiOlustur()
    {
        _anaSayfa = new Panel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(S(16), S(16), 0, 0)
        };
        Controls.Add(_anaSayfa);

        // Kartlar ilk iki sütunda 2x2 durur; üçüncü sütun liman detayları kartı için ayrıldı
        _kartAlani = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            Height = S(272),
            ColumnCount = 3,
            RowCount = 2
        };
        for (int i = 0; i < 3; i++)
        {
            _kartAlani.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / 3));
        }
        _kartAlani.RowStyles.Add(new RowStyle(SizeType.Absolute, S(136)));
        _kartAlani.RowStyles.Add(new RowStyle(SizeType.Absolute, S(136)));
        _anaSayfa.Controls.Add(_kartAlani);

        _lblHata = YeniEtiket("", 10.5f, FontStyle.Regular, Tema.Hata, ContentAlignment.MiddleLeft);
        _lblHata.Dock = DockStyle.Top;
        _lblHata.Height = S(48);
        _lblHata.Visible = false;
        _anaSayfa.Controls.Add(_lblHata);

        // Banner ile kartlar arasındaki boşluk
        _anaSayfa.Controls.Add(new Panel { Dock = DockStyle.Top, Height = S(16) });

        string gorselYolu = Path.Combine(AppContext.BaseDirectory, "Gorseller", "banner_cizim.png");
        _anaSayfa.Controls.Add(new KarsilamaBanneri(gorselYolu,
            "Marsa'ya hoş geldiniz", "Araç ve gemi ücretlerini tek ekrandan takip edin")
        {
            Dock = DockStyle.Top,
            Height = S(150)
        });
    }

    /// <summary>Kart sayılarını servisten yeniden okur ve kartları baştan kurar.</summary>
    private void KartlariYenile()
    {
        foreach (Control eskiKart in _kartAlani.Controls.Cast<Control>().ToArray())
        {
            eskiKart.Dispose();
        }
        _lblHata.Visible = false;

        try
        {
            List<OzetBilgisi> ozetler = _servisler.OzetServisi.OzetGetir(_kullanici);
            for (int i = 0; i < ozetler.Count; i++)
            {
                _kartAlani.Controls.Add(YeniKart(ozetler[i]), i % 2, i / 2);
            }
        }
        catch (Exception ex)
        {
            _lblHata.Text = "Sayılar yüklenemedi: " + ex.Message;
            _lblHata.Visible = true;
        }
    }

    private IstatistikKarti YeniKart(OzetBilgisi ozet)
    {
        var (ikon, kartRengi, vurguRengi) = ozet.Tur switch
        {
            OzetTuru.RihtimdakiGemiler => ("\uE7E3", Tema.KartMor, Tema.KartMorVurgu),
            OzetTuru.SahadakiAraclar => ("\uE804", Tema.KartMavi, Tema.KartMaviVurgu),
            OzetTuru.BekleyenTalepler => ("\uE823", Tema.KartTuruncu, Tema.KartTuruncuVurgu),
            OzetTuru.BugunkuTahsilat => ("\uE8C7", Tema.KartYesil, Tema.KartYesilVurgu),
            _ => throw new ArgumentException("Özet türü tanımlı değil.")
        };

        CultureInfo turkce = CultureInfo.GetCultureInfo("tr-TR");

        return new IstatistikKarti
        {
            Dock = DockStyle.Fill,
            Margin = new Padding(0, 0, S(16), S(16)),
            KoseYaricapi = S(16),
            Baslik = ozet.Baslik,
            Deger = ozet.Tur == OzetTuru.BugunkuTahsilat
                ? ozet.Deger.ToString("N2", turkce) + " USD"
                : ozet.Deger.ToString("N0", turkce),
            Ikon = ikon,
            IkonFontu = GirisFormu.IkonFontu(16f),
            KartRengi = kartRengi,
            VurguRengi = vurguRengi
        };
    }

    private void UstCubuguOlustur()
    {
        // Dış panel sadece kenar boşluğu verir
        var bosluk = new Panel
        {
            Dock = DockStyle.Top,
            Height = S(96),
            Padding = new Padding(S(16), S(16), 0, 0)
        };
        Controls.Add(bosluk);

        var cubuk = new YuvarlakPanel
        {
            Dock = DockStyle.Fill,
            KoseYaricapi = S(16),
            DolguRengi = Tema.PanelZemini,
            KenarRengi = Tema.Kenarlik,
            Padding = new Padding(S(24), S(14), S(24), S(14))
        };
        bosluk.Controls.Add(cubuk);

        _lblTarih = YeniEtiket("", 12f, FontStyle.Bold, Tema.YaziAna, ContentAlignment.MiddleLeft);
        _lblTarih.Dock = DockStyle.Left;
        _lblTarih.Width = S(320);
        cubuk.Controls.Add(_lblTarih);

        var kullaniciAlani = new Panel
        {
            Dock = DockStyle.Right,
            Width = S(320),
            BackColor = Color.Transparent
        };
        cubuk.Controls.Add(kullaniciAlani);

        var lblRol = YeniEtiket(RolAdi(_kullanici.Rol), 10f, FontStyle.Regular, Tema.YaziSoluk, ContentAlignment.MiddleRight);
        lblRol.Dock = DockStyle.Fill;
        kullaniciAlani.Controls.Add(lblRol);

        var lblAd = YeniEtiket(_kullanici.AdSoyad, 12f, FontStyle.Bold, Tema.YaziAna, ContentAlignment.MiddleRight);
        lblAd.Dock = DockStyle.Top;
        lblAd.Height = S(28);
        lblAd.AutoEllipsis = true;
        kullaniciAlani.Controls.Add(lblAd);
    }

    private void YanMenuyuOlustur()
    {
        var bosluk = new Panel
        {
            Dock = DockStyle.Right,
            Width = S(252),
            Padding = new Padding(S(16))
        };
        Controls.Add(bosluk);

        var menu = new YuvarlakPanel
        {
            Dock = DockStyle.Fill,
            KoseYaricapi = S(18),
            DolguRengi = Tema.MenuZemini,
            KenarRengi = Tema.Kenarlik
        };
        bosluk.Controls.Add(menu);

        // Logo + ad
        menu.Controls.Add(new CapaLogo
        {
            CizgiRengi = Tema.Vurgu,
            Location = new Point(S(20), S(20)),
            Size = new Size(S(48), S(48))
        });

        var lblAd = YeniEtiket("Marsa", 18f, FontStyle.Bold, Tema.YaziAna, ContentAlignment.MiddleLeft);
        lblAd.Location = new Point(S(76), S(20));
        lblAd.Size = new Size(S(130), S(48));
        menu.Controls.Add(lblAd);

        // Sadece bu rolün görebileceği sayfalar eklenir
        int y = S(92);
        foreach (MenuSayfasi sayfa in MenuYetkileri.SayfalariGetir(_kullanici.Rol))
        {
            var (ad, ikon) = SayfaBilgisi(sayfa);
            MenuOgesi oge = YeniMenuOgesi(ad, ikon, y);
            oge.Click += (s, e) => SayfaSec(oge, sayfa);

            menu.Controls.Add(oge);
            _menuOgeleri.Add(oge);
            y += S(50);
        }

        // "Çıkış yap" menünün boyu değişse de en altta kalır
        MenuOgesi cikis = YeniMenuOgesi("Çıkış yap", "\uF3B1", y);
        cikis.Click += (s, e) =>
        {
            CikisYapildi = true;
            Close();
        };
        menu.Controls.Add(cikis);
        menu.Resize += (s, e) => cikis.Top = menu.Height - cikis.Height - S(12);

        // Ana sayfa her rolde ilk sıradadır
        SayfaSec(_menuOgeleri[0], MenuSayfasi.AnaSayfa);
    }

    /// <summary>Tıklanan öğeyi turkuaz yapar ve o sayfayı gösterir.</summary>
    private void SayfaSec(MenuOgesi secilen, MenuSayfasi sayfa)
    {
        foreach (MenuOgesi oge in _menuOgeleri)
        {
            oge.Aktif = oge == secilen;
        }

        _lblSayfaBasligi.Text = secilen.Text;

        bool anaSayfaMi = sayfa == MenuSayfasi.AnaSayfa;
        if (anaSayfaMi)
        {
            KartlariYenile();
        }

        _anaSayfa.Visible = anaSayfaMi;
        _hazirlananSayfa.Visible = !anaSayfaMi;
    }

    private MenuOgesi YeniMenuOgesi(string ad, string ikon, int y)
    {
        return new MenuOgesi
        {
            Text = ad,
            Ikon = ikon,
            IkonFontu = GirisFormu.IkonFontu(13f),
            KoseYaricapi = S(12),
            Location = new Point(S(12), y),
            Size = new Size(S(196), S(44))
        };
    }

    private static (string Ad, string Ikon) SayfaBilgisi(MenuSayfasi sayfa)
    {
        return sayfa switch
        {
            MenuSayfasi.AnaSayfa => ("Ana sayfa", "\uE80F"),
            MenuSayfasi.Gemiler => ("Gemiler", "\uE7E3"),
            MenuSayfasi.Islemler => ("İşlemler", "\uE804"),
            MenuSayfasi.Ucretler => ("Ücretler", "\uE8C7"),
            MenuSayfasi.Raporlar => ("Raporlar", "\uE9F9"),
            MenuSayfasi.Ayarlar => ("Ayarlar", "\uE713"),
            MenuSayfasi.Yardim => ("Yardım", "\uE897"),
            _ => throw new ArgumentException("Menü sayfası tanımlı değil.")
        };
    }

    private static string RolAdi(KullaniciRolu rol)
    {
        return rol switch
        {
            KullaniciRolu.RihtimGozetmeni => "Rıhtım gözetmeni",
            KullaniciRolu.SahaGozetmeni => "Saha gözetmeni",
            KullaniciRolu.SahaSorumlusu => "Saha sorumlusu",
            KullaniciRolu.Maliye => "Maliye",
            KullaniciRolu.Mudur => "Müdür",
            KullaniciRolu.Tuccar => "Tüccar",
            _ => throw new ArgumentException("Kullanıcının rolü tanımlı değil.")
        };
    }

    private static Label YeniEtiket(string metin, float boyut, FontStyle stil, Color renk, ContentAlignment hizalama)
    {
        return new Label
        {
            Text = metin,
            Font = new Font("Segoe UI", boyut, stil),
            ForeColor = renk,
            BackColor = Color.Transparent,
            AutoSize = false,
            UseMnemonic = false,
            TextAlign = hizalama
        };
    }
}
