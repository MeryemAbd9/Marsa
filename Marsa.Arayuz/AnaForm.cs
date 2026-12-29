using System.Globalization;
using Marsa.Arayuz.DxEkranlar;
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
    private Label _lblHata = null!;
    private Panel _anaSayfa = null!;
    private GemilerSayfasi? _gemilerSayfasi;
    private IslemlerSayfasi? _islemlerSayfasi;
    private UcretlerSayfasi? _ucretlerSayfasi;
    private RaporlarSayfasi? _raporlarSayfasi;
    private AyarlarSayfasi? _ayarlarSayfasi;
    private BildirimZili _zil = null!;
    private readonly Dictionary<MenuSayfasi, MenuOgesi> _menuSayfalari = [];
    private YardimSayfasi _yardimSayfasi = null!;
    private TableLayoutPanel _kartAlani = null!;
    private LimanDetayKarti _limanDetayKarti = null!;
    private LimanDurumKarti _limanDurumKarti = null!;
    private SonIslemlerKarti _sonIslemlerKarti = null!;

    // Yapay zekâ asistanı: sadece Tüccar ve Müdür (diğer rollerde null)
    private AsistanDugmesi? _asistanDugmesi;
    private AsistanPaneli? _asistanPaneli;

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
        YardimSayfasiniOlustur();
        AnaSayfayiOlustur();
        GemilerSayfasiniOlustur();
        IslemlerSayfasiniOlustur();
        UcretlerSayfasiniOlustur();
        RaporlarSayfasiniOlustur();
        AyarlarSayfasiniOlustur();
        AsistanSeridiniOlustur();
        UstCubuguOlustur();
        YanMenuyuOlustur();
        AsistaniOlustur();

        // Pencere her öne geldiğinde tarih ve bildirim sayısı yenilenir (gece açık kalırsa eski tarih kalmasın)
        Activated += (s, e) =>
        {
            _lblTarih.Text = DateTime.Now.ToString("d MMMM yyyy dddd", CultureInfo.GetCultureInfo("tr-TR"));
            BildirimleriYenile();
        };
    }

    // Ekran ölçeğine (DPI) göre piksel değeri
    private int S(int deger) => (int)Math.Round(deger * DeviceDpi / 96f);

    // Yardım sayfası bütün rollerde vardır (içeriği role göre değişir)
    private void YardimSayfasiniOlustur()
    {
        _yardimSayfasi = new YardimSayfasi(_servisler, _kullanici) { Dock = DockStyle.Fill, Visible = false };
        Controls.Add(_yardimSayfasi);
    }

    // Sayfa sadece menüsünde "Gemiler" olan roller için kurulur
    private void GemilerSayfasiniOlustur()
    {
        if (MenuYetkileri.SayfalariGetir(_kullanici.Rol).Contains(MenuSayfasi.Gemiler))
        {
            _gemilerSayfasi = new GemilerSayfasi(_servisler, _kullanici) { Dock = DockStyle.Fill, Visible = false };
            Controls.Add(_gemilerSayfasi);
        }
    }

    // DevExpress kullanan sayfa; menüsünde "İşlemler" olmayan rol için null gelir
    private void IslemlerSayfasiniOlustur()
    {
        _islemlerSayfasi = DxSayfalari.IslemlerSayfasiOlustur(_servisler, _kullanici);
        if (_islemlerSayfasi != null)
        {
            _islemlerSayfasi.Dock = DockStyle.Fill;
            _islemlerSayfasi.Visible = false;
            Controls.Add(_islemlerSayfasi);
        }
    }

    // DevExpress kullanan sayfa; menüsünde "Ücretler" olmayan rol için null gelir
    private void UcretlerSayfasiniOlustur()
    {
        _ucretlerSayfasi = DxSayfalari.UcretlerSayfasiOlustur(_servisler, _kullanici);
        if (_ucretlerSayfasi != null)
        {
            _ucretlerSayfasi.Dock = DockStyle.Fill;
            _ucretlerSayfasi.Visible = false;
            Controls.Add(_ucretlerSayfasi);
        }
    }

    // DevExpress kullanan sayfa; menüsünde "Raporlar" olmayan rol için null gelir (sadece Maliye ve Müdür)
    private void RaporlarSayfasiniOlustur()
    {
        _raporlarSayfasi = DxSayfalari.RaporlarSayfasiOlustur(_servisler, _kullanici);
        if (_raporlarSayfasi != null)
        {
            _raporlarSayfasi.Dock = DockStyle.Fill;
            _raporlarSayfasi.Visible = false;
            Controls.Add(_raporlarSayfasi);
        }
    }

    // DevExpress kullanan sayfa; sadece Müdür için kurulur (diğer rollerde null)
    private void AyarlarSayfasiniOlustur()
    {
        _ayarlarSayfasi = DxSayfalari.AyarlarSayfasiOlustur(_servisler, _kullanici);
        if (_ayarlarSayfasi != null)
        {
            _ayarlarSayfasi.Dock = DockStyle.Fill;
            _ayarlarSayfasi.Visible = false;
            // Ayarlar'da başvuru onaylanınca veya şifre talebi kapanınca zildeki sayı hemen değişir
            _ayarlarSayfasi.BekleyenSayisiDegisti += sayi => _zil.Sayi = sayi;
            Controls.Add(_ayarlarSayfasi);
        }
    }

    // Müdür için: onay bekleyen kayıt başvuruları + şifre talepleri. Diğer rollerde zil boş kalır.
    private void BildirimleriYenile()
    {
        if (_ayarlarSayfasi == null)
        {
            return;
        }
        try
        {
            _zil.Sayi = _servisler.KullaniciServisi.BekleyenIslemSayisi(_kullanici);
        }
        catch
        {
            // Sayı okunamazsa zil boş kalır; asıl hata sayfalarda görünür
            _zil.Sayi = 0;
        }
    }

    // Zile basınca Ayarlar > Kullanıcılar açılır (bekleyenler listenin en üstünde)
    private void ZileBasildi()
    {
        if (_ayarlarSayfasi == null || !_menuSayfalari.TryGetValue(MenuSayfasi.Ayarlar, out MenuOgesi? oge))
        {
            return;
        }
        SayfaSec(oge, MenuSayfasi.Ayarlar);
        _ayarlarSayfasi.KullanicilarSekmesiniAc();
    }

    // Ana sayfa: üstte karşılama banner'ı, ortada istatistik kartları ve liman detayları, altta liman durumu ve son işlemler
    private void AnaSayfayiOlustur()
    {
        _anaSayfa = new Panel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(S(16), S(16), 0, 0),
            AutoScroll = true
        };
        KoyuKaydirma.Uygula(_anaSayfa);
        Controls.Add(_anaSayfa);

        // Alt alan kalan yüksekliği alır: ilk sütunda liman durumu, son iki sütunda son işlemler
        TableLayoutPanel altAlan = UcSutunluAlan();
        altAlan.Dock = DockStyle.Fill;
        altAlan.RowCount = 1;
        altAlan.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        _anaSayfa.Controls.Add(altAlan);

        _limanDurumKarti = new LimanDurumKarti
        {
            Dock = DockStyle.Fill,
            Margin = new Padding(0, 0, S(16), S(16)),
            KoseYaricapi = S(16)
        };
        altAlan.Controls.Add(_limanDurumKarti, 0, 0);

        _sonIslemlerKarti = new SonIslemlerKarti(GirisFormu.IkonFontu(14f))
        {
            Dock = DockStyle.Fill,
            Margin = new Padding(0, 0, 0, S(16)),
            KoseYaricapi = S(16)
        };
        altAlan.Controls.Add(_sonIslemlerKarti, 1, 0);
        altAlan.SetColumnSpan(_sonIslemlerKarti, 2);

        // İstatistik kartları ilk iki sütunda 2x2 durur, liman detayları üçüncü sütunu kaplar
        _kartAlani = UcSutunluAlan();
        _kartAlani.Dock = DockStyle.Top;
        _kartAlani.Height = S(272);
        _kartAlani.RowCount = 2;
        _kartAlani.RowStyles.Add(new RowStyle(SizeType.Absolute, S(136)));
        _kartAlani.RowStyles.Add(new RowStyle(SizeType.Absolute, S(136)));
        _anaSayfa.Controls.Add(_kartAlani);

        _limanDetayKarti = new LimanDetayKarti(
            Path.Combine(AppContext.BaseDirectory, "Gorseller", "liman_gemi.png"), GirisFormu.IkonFontu(14f))
        {
            Dock = DockStyle.Fill,
            Margin = new Padding(0, 0, 0, S(16)),
            KoseYaricapi = S(16)
        };
        _kartAlani.Controls.Add(_limanDetayKarti, 2, 0);
        _kartAlani.SetRowSpan(_limanDetayKarti, 2);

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

    // Üstteki ve alttaki kartlar aynı hizada dursun diye iki alan da eşit üç sütunludur
    private static TableLayoutPanel UcSutunluAlan()
    {
        var alan = new TableLayoutPanel { ColumnCount = 3 };
        for (int i = 0; i < 3; i++)
        {
            alan.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / 3));
        }
        return alan;
    }

    /// <summary>Ana sayfadaki bütün bilgileri servisten yeniden okur.</summary>
    private void KartlariYenile()
    {
        foreach (IstatistikKarti eskiKart in _kartAlani.Controls.OfType<IstatistikKarti>().ToArray())
        {
            eskiKart.Dispose();
        }
        _lblHata.Visible = false;

        LimanOzeti? limanOzeti = null;
        List<SonIslem>? sonIslemler = null;
        try
        {
            List<OzetBilgisi> ozetler = _servisler.OzetServisi.OzetGetir(_kullanici);
            limanOzeti = _servisler.OzetServisi.LimanOzetiGetir(_kullanici);
            sonIslemler = _servisler.OzetServisi.SonIslemleriGetir(_kullanici);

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

        LimanKartlariniGoster(limanOzeti);
        SonIslemleriGoster(sonIslemler, limanOzeti != null);

        // Pencere bu yükseklikten küçükse dikey kaydırma çubuğu çıkar
        _anaSayfa.AutoScrollMinSize = sonIslemler != null
            ? new Size(0, S(182 + 220) + _kartAlani.Height)
            : Size.Empty;
    }

    // Özet yoksa (tüccar veya veri hatası) liman kartları gizlenir
    private void LimanKartlariniGoster(LimanOzeti? ozet)
    {
        if (ozet != null)
        {
            _limanDetayKarti.Goster(ozet);
            _limanDurumKarti.Goster(ozet);
        }

        _limanDetayKarti.Visible = ozet != null;
        _limanDurumKarti.Visible = ozet != null;

        // Liman detayları yoksa istatistik kartlarının tek satırı yeter
        _kartAlani.Height = ozet != null ? S(272) : S(136);
    }

    // Radar kartı yoksa (tüccar) tablo bütün genişliği kaplar
    private void SonIslemleriGoster(List<SonIslem>? islemler, bool radarVarMi)
    {
        if (islemler != null)
        {
            _sonIslemlerKarti.Goster(islemler);
        }
        _sonIslemlerKarti.Visible = islemler != null;

        var alan = (TableLayoutPanel)_sonIslemlerKarti.Parent!;
        alan.SetColumn(_sonIslemlerKarti, radarVarMi ? 1 : 0);
        alan.SetColumnSpan(_sonIslemlerKarti, radarVarMi ? 2 : 3);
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

        cubuk.Controls.Add(ZilVeAvatarAlani());

        var kullaniciAlani = new Panel
        {
            Dock = DockStyle.Right,
            BackColor = Color.Transparent
        };
        cubuk.Controls.Add(kullaniciAlani);

        var lblRol = YeniEtiket(HesapGorunumu.RolAdi(_kullanici.Rol),10f, FontStyle.Regular, Tema.YaziSoluk, ContentAlignment.MiddleRight);
        lblRol.Dock = DockStyle.Fill;
        kullaniciAlani.Controls.Add(lblRol);

        var lblAd = YeniEtiket(_kullanici.AdSoyad, 12f, FontStyle.Bold, Tema.YaziAna, ContentAlignment.MiddleRight);
        lblAd.Dock = DockStyle.Top;
        lblAd.Height = S(28);
        lblAd.AutoEllipsis = true;
        kullaniciAlani.Controls.Add(lblAd);

        // Avatar ada yakın dursun diye alan, yazı kadar geniştir
        int yaziGenisligi = Math.Max(lblAd.PreferredWidth, lblRol.PreferredWidth) + S(12);
        kullaniciAlani.Width = Math.Min(yaziGenisligi, S(280));
    }

    // Kullanıcı adının solundaki zil, ayırıcı çizgi ve avatar
    private Panel ZilVeAvatarAlani()
    {
        var alan = new Panel { Dock = DockStyle.Right, Width = S(122), BackColor = Color.Transparent };

        // Müdürde zil, onay bekleyen kayıt başvuruları ve şifre taleplerini sayar; basınca Ayarlar > Kullanıcılar açılır.
        // Diğer rollerde bildirim yok: sayı gösterilmez ve tıklanmaz.
        _zil = new BildirimZili { Bounds = new Rectangle(0, S(4), S(44), S(44)) };
        if (_ayarlarSayfasi != null)
        {
            _zil.Cursor = Cursors.Hand;
            _zil.Click += (s, e) => ZileBasildi();
            new ToolTip().SetToolTip(_zil, "Onay bekleyen kayıt başvuruları ve şifre talepleri");
        }
        alan.Controls.Add(_zil);

        alan.Controls.Add(new Panel
        {
            Bounds = new Rectangle(S(56), S(8), Math.Max(1, S(1)), S(36)),
            BackColor = Tema.Kenarlik
        });

        alan.Controls.Add(new KullaniciAvatari { Bounds = new Rectangle(S(70), S(5), S(42), S(42)) });
        return alan;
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
            _menuSayfalari[sayfa] = oge;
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

        // Fener, menü öğeleri ile "Çıkış yap" arasındaki boşluğa yerleşir
        var fener = new FenerGorseli(
            Path.Combine(AppContext.BaseDirectory, "Gorseller", "fener.png"), "Dijital liman yönetimi");
        menu.Controls.Add(fener);

        menu.Resize += (s, e) =>
        {
            cikis.Top = menu.Height - cikis.Height - S(12);
            fener.Yerlestir(S(12), S(196), y + S(4), cikis.Top - S(6));
        };

        // Ana sayfa her rolde ilk sıradadır
        SayfaSec(_menuOgeleri[0], MenuSayfasi.AnaSayfa);
    }

    // Asistan düğmesinin oturduğu boş şerit: sayfaların altında (yan menünün solunda) durur.
    // Sayfalar bu şeridin üstünde biter; böylece düğme hiçbir sayfadaki düğmeyi veya tablo satırını kapatmaz.
    // Asistanı kullanamayan rollerde şerit eklenmez, sayfalar eski boyunda kalır.
    private void AsistanSeridiniOlustur()
    {
        if (YetkiKontrolu.AsistaniKullanabilir(_kullanici.Rol))
        {
            Controls.Add(new Panel { Dock = DockStyle.Bottom, Height = AsistanSeridiYuksekligi, BackColor = Tema.Zemin });
        }
    }

    // Düğme çapı (58) + alt boşluk (14) - sayfaların kendi alt boşluğu (20) + düğme ile kart arası (14)
    private int AsistanSeridiYuksekligi => S(66);

    // Sağ altta yuvarlak robot düğmesi; basınca sohbet paneli açılır/kapanır.
    // Sayfaların üstünde durur (dock edilmez), pencere boyu değişince yeniden yerleşir.
    private void AsistaniOlustur()
    {
        if (!YetkiKontrolu.AsistaniKullanabilir(_kullanici.Rol))
        {
            return;
        }

        _asistanPaneli = new AsistanPaneli(_servisler.AsistanServisi, _kullanici) { Visible = false };
        _asistanPaneli.KapatIstendi += (s, e) => AsistaniAcKapat(false);
        Controls.Add(_asistanPaneli);

        _asistanDugmesi = new AsistanDugmesi();
        _asistanDugmesi.Click += (s, e) => AsistaniAcKapat(!_asistanPaneli.Visible);
        new ToolTip().SetToolTip(_asistanDugmesi, "Marsa Asistan (yapay zekâ)");
        Controls.Add(_asistanDugmesi);

        AsistaniYerlestir();
        _asistanDugmesi.BringToFront();
        Resize += (s, e) => AsistaniYerlestir();

        // Isınma: yerel model arka planda belleğe yüklenir (ilk soru beklemesin). Sonucu beklenmez,
        // program donmaz; yapay zekâ yoksa sessizce geçilir (hata soru sorulunca gösterilir).
        AsistanServisi asistan = _servisler.AsistanServisi;
        Kullanici kullanici = _kullanici;
        _ = Task.Run(() => asistan.IsitAsync(kullanici));
    }

    private void AsistaniAcKapat(bool ac)
    {
        if (_asistanPaneli == null || _asistanDugmesi == null)
        {
            return;
        }

        _asistanDugmesi.Acik = ac;
        if (ac)
        {
            AsistaniYerlestir();
            _asistanPaneli.Ac();
            _asistanDugmesi.BringToFront();
        }
        else
        {
            _asistanPaneli.Visible = false;
        }
    }

    // Düğme alttaki asistan şeridinin sağında (yan menünün solunda), panel düğmenin üstünde
    private void AsistaniYerlestir()
    {
        if (_asistanPaneli == null || _asistanDugmesi == null || ClientSize.Width == 0)
        {
            return;
        }

        int sag = ClientSize.Width - S(252) - S(12);
        int alt = ClientSize.Height - S(14);
        int cap = S(58);
        _asistanDugmesi.SetBounds(sag - cap, alt - cap, cap, cap);

        int panelGenisligi = Math.Min(S(400), sag - S(32));
        int panelAlti = _asistanDugmesi.Top - S(12);
        int panelYuksekligi = Math.Min(S(580), panelAlti - S(108));    // üst çubuğun altında kalır
        _asistanPaneli.SetBounds(sag - panelGenisligi, panelAlti - panelYuksekligi, panelGenisligi, panelYuksekligi);
    }

    /// <summary>Tıklanan öğeyi turkuaz yapar ve o sayfayı gösterir.</summary>
    private void SayfaSec(MenuOgesi secilen, MenuSayfasi sayfa)
    {
        foreach (MenuOgesi oge in _menuOgeleri)
        {
            oge.Aktif = oge == secilen;
        }

        bool anaSayfaMi = sayfa == MenuSayfasi.AnaSayfa;
        if (anaSayfaMi)
        {
            KartlariYenile();
        }

        bool gemilerMi = sayfa == MenuSayfasi.Gemiler;
        if (gemilerMi)
        {
            _gemilerSayfasi!.Yenile();
        }

        bool islemlerMi = sayfa == MenuSayfasi.Islemler;
        if (islemlerMi)
        {
            _islemlerSayfasi!.Yenile();
        }

        bool ucretlerMi = sayfa == MenuSayfasi.Ucretler;
        if (ucretlerMi)
        {
            _ucretlerSayfasi!.Yenile();
        }

        bool raporlarMi = sayfa == MenuSayfasi.Raporlar;
        if (raporlarMi)
        {
            _raporlarSayfasi!.Yenile();
        }

        bool ayarlarMi = sayfa == MenuSayfasi.Ayarlar && _ayarlarSayfasi != null;
        if (ayarlarMi)
        {
            _ayarlarSayfasi!.Yenile();
        }
        bool yardimMi = sayfa == MenuSayfasi.Yardim;
        if (yardimMi)
        {
            _yardimSayfasi.Yenile();
        }
        BildirimleriYenile();

        _anaSayfa.Visible = anaSayfaMi;
        _yardimSayfasi.Visible = yardimMi;
        if (_ayarlarSayfasi != null)
        {
            _ayarlarSayfasi.Visible = ayarlarMi;
        }
        if (_gemilerSayfasi != null)
        {
            _gemilerSayfasi.Visible = gemilerMi;
        }
        if (_islemlerSayfasi != null)
        {
            _islemlerSayfasi.Visible = islemlerMi;
        }
        if (_ucretlerSayfasi != null)
        {
            _ucretlerSayfasi.Visible = ucretlerMi;
        }
        if (_raporlarSayfasi != null)
        {
            _raporlarSayfasi.Visible = raporlarMi;
        }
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

    /// <summary>Menüdeki ad ve ikon (Yardım sayfası da aynı ikonları kullanır).</summary>
    internal static (string Ad, string Ikon) SayfaBilgisi(MenuSayfasi sayfa)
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
