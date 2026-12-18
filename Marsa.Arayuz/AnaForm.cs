using System.Globalization;
using Marsa.Arayuz.Kontroller;
using Marsa.IsMantigi.Guvenlik;
using Marsa.VeriErisim.Enumlar;
using Marsa.VeriErisim.Varliklar;

namespace Marsa.Arayuz;

/// <summary>
/// Ana ekran: sağda yan menü, üstte tarih ve kullanıcı bilgisi, ortada seçilen sayfa.
/// </summary>
public class AnaForm : Form
{
    private static readonly Color Zemin = Color.FromArgb(10, 22, 42);
    private static readonly Color PanelRengi = Color.FromArgb(18, 36, 64);
    private static readonly Color KenarRengi = Color.FromArgb(34, 58, 94);
    private static readonly Color Turkuaz = Color.FromArgb(64, 200, 215);
    private static readonly Color AcikGri = Color.FromArgb(160, 178, 202);

    private readonly Kullanici _kullanici;
    private readonly List<MenuOgesi> _menuOgeleri = [];

    private Label _lblTarih = null!;
    private Label _lblSayfaBasligi = null!;

    /// <summary>
    /// "Çıkış yap" ile kapandıysa true, pencere X ile kapatıldıysa false.
    /// </summary>
    public bool CikisYapildi { get; private set; }

    public AnaForm(Kullanici kullanici)
    {
        _kullanici = kullanici;

        Text = "Marsa — Ana ekran";
        BackColor = Zemin;
        WindowState = FormWindowState.Maximized;
        MinimumSize = new Size(S(1024), S(650));
        DoubleBuffered = true;

        // Dock sırası: son eklenen önce yerleşir. Menü tüm yüksekliği, içerik kalan yeri alır.
        IcerikAlaniniOlustur();
        UstCubuguOlustur();
        YanMenuyuOlustur();

        // Pencere her öne geldiğinde tarih yenilenir (gece açık kalırsa eski tarih kalmasın)
        Activated += (s, e) => _lblTarih.Text =
            DateTime.Now.ToString("d MMMM yyyy dddd", CultureInfo.GetCultureInfo("tr-TR"));
    }

    // Ekran ölçeğine (DPI) göre piksel değeri
    private int S(int deger) => (int)Math.Round(deger * DeviceDpi / 96f);

    private void IcerikAlaniniOlustur()
    {
        var icerik = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 2
        };
        icerik.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        icerik.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
        icerik.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
        Controls.Add(icerik);

        _lblSayfaBasligi = YeniEtiket("", 26f, FontStyle.Bold, Color.White, ContentAlignment.BottomCenter);
        _lblSayfaBasligi.Dock = DockStyle.Fill;
        icerik.Controls.Add(_lblSayfaBasligi, 0, 0);

        var lblBilgi = YeniEtiket("Bu ekran hazırlanıyor", 12f, FontStyle.Regular, AcikGri, ContentAlignment.TopCenter);
        lblBilgi.Dock = DockStyle.Fill;
        icerik.Controls.Add(lblBilgi, 0, 1);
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
            DolguRengi = PanelRengi,
            KenarRengi = KenarRengi,
            Padding = new Padding(S(24), S(14), S(24), S(14))
        };
        bosluk.Controls.Add(cubuk);

        _lblTarih = YeniEtiket("", 12f, FontStyle.Bold, Color.White, ContentAlignment.MiddleLeft);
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

        var lblRol = YeniEtiket(RolAdi(_kullanici.Rol), 10f, FontStyle.Regular, Turkuaz, ContentAlignment.MiddleRight);
        lblRol.Dock = DockStyle.Fill;
        kullaniciAlani.Controls.Add(lblRol);

        var lblAd = YeniEtiket(_kullanici.AdSoyad, 12f, FontStyle.Bold, Color.White, ContentAlignment.MiddleRight);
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
            DolguRengi = PanelRengi,
            KenarRengi = KenarRengi
        };
        bosluk.Controls.Add(menu);

        // Logo + ad
        menu.Controls.Add(new CapaLogo
        {
            CizgiRengi = Turkuaz,
            Location = new Point(S(20), S(20)),
            Size = new Size(S(48), S(48))
        });

        var lblAd = YeniEtiket("Marsa", 18f, FontStyle.Bold, Color.White, ContentAlignment.MiddleLeft);
        lblAd.Location = new Point(S(76), S(20));
        lblAd.Size = new Size(S(130), S(48));
        menu.Controls.Add(lblAd);

        // Sadece bu rolün görebileceği sayfalar eklenir
        int y = S(92);
        foreach (MenuSayfasi sayfa in MenuYetkileri.SayfalariGetir(_kullanici.Rol))
        {
            var (ad, ikon) = SayfaBilgisi(sayfa);
            MenuOgesi oge = YeniMenuOgesi(ad, ikon, y);
            oge.Click += (s, e) => SayfaSec(oge);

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

        SayfaSec(_menuOgeleri[0]);
    }

    /// <summary>Tıklanan öğeyi turkuaz yapar ve sayfa başlığını değiştirir.</summary>
    private void SayfaSec(MenuOgesi secilen)
    {
        foreach (MenuOgesi oge in _menuOgeleri)
        {
            oge.Aktif = oge == secilen;
        }

        _lblSayfaBasligi.Text = secilen.Text;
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
