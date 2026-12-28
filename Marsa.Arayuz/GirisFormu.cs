using Marsa.Arayuz.Kontroller;
using Marsa.IsMantigi;

namespace Marsa.Arayuz;

/// <summary>
/// Giriş ekranı: tam ekran arka plan ve sağda beyaz giriş kartı.
/// </summary>
public partial class GirisFormu : Form
{
    private readonly ServisKurulumu _servisler;
    private readonly Image _arkaplan;

    private YuvarlakPanel _kart = null!;
    private TextBox _txtKullaniciAdi = null!;
    private TextBox _txtSifre = null!;
    private Label _lblHata = null!;

    private static readonly Color Lacivert = Color.FromArgb(14, 36, 64);
    private static readonly Color Gri = Color.FromArgb(92, 110, 132);

    public GirisFormu(ServisKurulumu servisler)
    {
        InitializeComponent();
        _servisler = servisler;

        Text = "Marsa — Giriş";
        WindowState = FormWindowState.Maximized;
        MinimumSize = new Size(1024, 650);
        DoubleBuffered = true;

        string yol = Path.Combine(AppContext.BaseDirectory, "Gorseller", "giris_arkaplan.png");
        _arkaplan = Image.FromFile(yol);

        _lblHata = MesajEtiketi();
        KartiOlustur();
        KayitKartiniOlustur();
        SifreKartiniOlustur();
        KartGoster(_kart);
        KartiKonumlandir();
    }

    // Ekran ölçeğine (DPI) göre piksel değeri
    private int S(int deger) => (int)Math.Round(deger * DeviceDpi / 96f);

    private void KartiOlustur()
    {
        _kart = new YuvarlakPanel
        {
            Size = new Size(S(460), S(610)),
            KoseYaricapi = S(22),
            DolguRengi = Color.White
        };
        Controls.Add(_kart);

        // Üst kutu: logo + ad
        var ustKutu = new YuvarlakPanel
        {
            Location = new Point(S(30), S(28)),
            Size = new Size(S(400), S(84)),
            KoseYaricapi = S(14),
            DolguRengi = Color.FromArgb(248, 250, 253),
            KenarRengi = Color.FromArgb(205, 214, 226)
        };
        _kart.Controls.Add(ustKutu);

        ustKutu.Controls.Add(new CapaLogo { Location = new Point(S(18), S(14)), Size = new Size(S(56), S(56)) });
        ustKutu.Controls.Add(YeniEtiket("Marsa", 18f, FontStyle.Bold, Lacivert, new Point(S(84), S(12))));
        ustKutu.Controls.Add(YeniEtiket("Liman araç ücret takip sistemi", 10f, FontStyle.Regular, Gri, new Point(S(86), S(48))));

        // Başlık
        _kart.Controls.Add(OrtaliEtiket("Giriş yap", 20f, FontStyle.Bold, Lacivert, S(132), S(44)));
        _kart.Controls.Add(OrtaliEtiket("Sisteme erişmek için bilgilerinizi girin", 10.5f, FontStyle.Regular, Gri, S(176), S(26)));

        // Kullanıcı adı
        _kart.Controls.Add(YeniEtiket("Kullanıcı adı", 10.5f, FontStyle.Bold, Lacivert, new Point(S(30), S(220))));
        _txtKullaniciAdi = GirisAlaniEkle(_kart, S(30), S(248), S(400), "\uE77B", "Kullanıcı adınız (örn. ahmet.y)",
            sifreMi: false, GirisYap, _lblHata);

        // Şifre
        _kart.Controls.Add(YeniEtiket("Şifre", 10.5f, FontStyle.Bold, Lacivert, new Point(S(30), S(316))));
        _txtSifre = GirisAlaniEkle(_kart, S(30), S(344), S(400), "\uE72E", "Şifrenizi girin", sifreMi: true, GirisYap, _lblHata);

        // Beni hatırla + Şifremi unuttum
        _kart.Controls.Add(new CheckBox
        {
            Text = "Beni hatırla",
            Location = new Point(S(30), S(410)),
            AutoSize = true,
            Font = new Font("Segoe UI", 10f),
            ForeColor = Lacivert,
            BackColor = Color.Transparent
        });

        var lnkUnuttum = new LinkLabel
        {
            Text = "Şifremi unuttum",
            AutoSize = true,
            Font = new Font("Segoe UI Semibold", 10f),
            LinkColor = Color.FromArgb(16, 96, 160),
            BackColor = Color.Transparent,
            LinkBehavior = LinkBehavior.HoverUnderline
        };
        lnkUnuttum.Location = new Point(S(430) - lnkUnuttum.PreferredWidth, S(411));
        lnkUnuttum.LinkClicked += (s, e) => KartGoster(_sifreKarti);
        _kart.Controls.Add(lnkUnuttum);

        // Giriş düğmesi
        var btnGiris = new YuvarlakButon
        {
            Text = "Sisteme giriş   →",
            Location = new Point(S(30), S(452)),
            Size = new Size(S(400), S(54)),
            KoseYaricapi = S(12)
        };
        btnGiris.Click += (s, e) => GirisYap();
        _kart.Controls.Add(btnGiris);

        // Hata veya bilgi mesajı (uzun mesaj iki satıra geçer)
        _lblHata.Location = new Point(S(30), S(510));
        _lblHata.Size = new Size(S(400), S(36));
        _kart.Controls.Add(_lblHata);

        // Sadece tüccarlar kendi kendine kayıt olur; çalışanları müdür ekler
        _kart.Controls.Add(OrtaliBaglanti("Hesabınız yok mu?  Kayıt olun (tüccar)", S(548), () => KartGoster(_kayitKarti)));

        // Ayırıcı çizgi + alt bilgi
        _kart.Controls.Add(new Panel
        {
            Location = new Point(S(30), S(576)),
            Size = new Size(S(400), 1),
            BackColor = Color.FromArgb(226, 232, 240)
        });
        _kart.Controls.Add(OrtaliEtiket("Teknik destek  |  Bilgi işlem birimi", 9.5f, FontStyle.Regular, Gri, S(582), S(24)));
    }

    /// <summary>
    /// Beyaz kartlardaki giriş alanı: yuvarlak çerçeve, solda ikon (ikon null ise yok), şifrede sağda göz.
    /// Enter'a basınca "enter" çalışır; yazı değişince mesaj etiketi temizlenir.
    /// </summary>
    private TextBox GirisAlaniEkle(YuvarlakPanel kart, int x, int y, int genislik, string? ikon, string ipucu, bool sifreMi,
        Action enter, Label mesajEtiketi)
    {
        var cerceve = new YuvarlakPanel
        {
            Location = new Point(x, y),
            Size = new Size(genislik, S(50)),
            KoseYaricapi = S(12),
            DolguRengi = Color.White,
            KenarRengi = Color.FromArgb(190, 200, 214)
        };
        kart.Controls.Add(cerceve);

        if (ikon != null)
        {
            cerceve.Controls.Add(new Label
            {
                Text = ikon,
                Font = IkonFontu(13f),
                ForeColor = Color.FromArgb(110, 126, 146),
                BackColor = Color.Transparent,
                Location = new Point(S(14), S(12)),
                Size = new Size(S(28), S(26)),
                TextAlign = ContentAlignment.MiddleCenter
            });
        }

        int kutuX = ikon != null ? S(50) : S(16);
        int sagBosluk = sifreMi ? S(52) : S(20);
        var kutu = new TextBox
        {
            BorderStyle = BorderStyle.None,
            Font = new Font("Segoe UI", 11.5f),
            ForeColor = Lacivert,
            BackColor = Color.White,
            PlaceholderText = ipucu,
            UseSystemPasswordChar = sifreMi,
            MaxLength = 100,
            Location = new Point(kutuX, S(13)),
            Width = genislik - kutuX - sagBosluk
        };
        kutu.TextChanged += (s, e) => mesajEtiketi.Text = "";
        kutu.KeyDown += (s, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                enter();
            }
        };
        cerceve.Controls.Add(kutu);

        if (sifreMi)
        {
            var goz = new Label
            {
                Text = "\uE7B3",
                Font = IkonFontu(13f),
                ForeColor = Color.FromArgb(110, 126, 146),
                BackColor = Color.Transparent,
                Location = new Point(genislik - S(44), S(12)),
                Size = new Size(S(28), S(26)),
                TextAlign = ContentAlignment.MiddleCenter,
                Cursor = Cursors.Hand
            };
            goz.Click += (s, e) => kutu.UseSystemPasswordChar = !kutu.UseSystemPasswordChar;
            cerceve.Controls.Add(goz);
        }

        return kutu;
    }

    private void GirisYap()
    {
        MesajYaz(_lblHata, null);
        if (string.IsNullOrWhiteSpace(_txtKullaniciAdi.Text) || string.IsNullOrWhiteSpace(_txtSifre.Text))
        {
            MesajYaz(_lblHata, "Kullanıcı adı ve şifre boş olamaz.");
            return;
        }

        try
        {
            var kullanici = _servisler.GirisServisi.GirisYap(_txtKullaniciAdi.Text, _txtSifre.Text);

            // Geçici şifreyle girdiyse (müdür üretti) önce kendi şifresini belirler; vazgeçerse ana ekran açılmaz
            if (kullanici.SifreDegistirmeli)
            {
                using var sifreFormu = new SifreBelirlemeFormu(_servisler.KullaniciServisi, kullanici);
                if (sifreFormu.ShowDialog(this) != DialogResult.OK)
                {
                    _txtSifre.Clear();
                    MesajYaz(_lblHata, "Yeni şifre belirlemeden giriş yapılamaz.");
                    return;
                }
            }

            var anaForm = new AnaForm(_servisler, kullanici);
            anaForm.FormClosed += AnaForm_FormClosed;
            anaForm.Show();

            // Şifre gizli formda kalmasın
            _txtKullaniciAdi.Clear();
            _txtSifre.Clear();
            Hide();
        }
        catch (Exception ex)
        {
            MesajYaz(_lblHata, ex.Message);
        }
    }

    // "Çıkış yap" ile kapandıysa giriş ekranına dön, X ile kapandıysa uygulamayı kapat
    private void AnaForm_FormClosed(object? sender, FormClosedEventArgs e)
    {
        if (sender is AnaForm { CikisYapildi: true })
        {
            KartGoster(_kart);
            Show();
            _txtKullaniciAdi.Focus();
        }
        else
        {
            Close();
        }
    }

    private Label YeniEtiket(string metin, float boyut, FontStyle stil, Color renk, Point konum)
    {
        return new Label
        {
            Text = metin,
            Font = new Font("Segoe UI", boyut, stil),
            ForeColor = renk,
            BackColor = Color.Transparent,
            AutoSize = true,
            Location = konum
        };
    }

    private Label OrtaliEtiket(string metin, float boyut, FontStyle stil, Color renk, int y, int yukseklik)
    {
        return new Label
        {
            Text = metin,
            Font = new Font("Segoe UI", boyut, stil),
            ForeColor = renk,
            BackColor = Color.Transparent,
            AutoSize = false,
            TextAlign = ContentAlignment.MiddleCenter,
            Location = new Point(S(30), y),
            Size = new Size(S(400), yukseklik)
        };
    }

    internal static Font IkonFontu(float boyut)
    {
        var font = new Font("Segoe Fluent Icons", boyut);
        return font.Name == "Segoe Fluent Icons" ? font : new Font("Segoe MDL2 Assets", boyut);
    }

    // Üç kart da (giriş, kayıt, şifre talebi) aynı yerde durur; sadece biri görünür
    private void KartiKonumlandir()
    {
        foreach (YuvarlakPanel? kart in new[] { _kart, _kayitKarti, _sifreKarti })
        {
            if (kart == null)
            {
                continue;
            }
            kart.Left = ClientSize.Width - kart.Width - S(70);
            kart.Top = Math.Max(S(10), (ClientSize.Height - kart.Height) / 2);
        }
    }

    // Arka planı ekranı kaplayacak şekilde, oranı bozmadan çizer (sol taraf sabit)
    protected override void OnPaintBackground(PaintEventArgs e)
    {
        float olcek = Math.Max(
            (float)ClientSize.Width / _arkaplan.Width,
            (float)ClientSize.Height / _arkaplan.Height);

        int genislik = (int)(_arkaplan.Width * olcek);
        int yukseklik = (int)(_arkaplan.Height * olcek);

        e.Graphics.DrawImage(_arkaplan, 0, (ClientSize.Height - yukseklik) / 2, genislik, yukseklik);
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        KartiKonumlandir();
        Invalidate();
    }
}