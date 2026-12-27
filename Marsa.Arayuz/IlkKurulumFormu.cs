using Marsa.Arayuz.Kontroller;
using Marsa.IsMantigi.Servisler;

namespace Marsa.Arayuz;

/// <summary>
/// Marsa bir bilgisayarda ilk kez açıldığında (hiç kullanıcı yokken) giriş ekranından önce açılır.
/// Müdür hesabının şifresi iki kez yazılır; kurallar GirisServisi.IlkMuduruKaydet'tedir.
/// Böylece ilk şifre ne kodda ne de bir ortam değişkeninde yazılı olur.
/// </summary>
public class IlkKurulumFormu : Form
{
    private readonly GirisServisi _girisServisi;

    private readonly Label _lblBaslik;
    private readonly Label _lblAciklama;
    private readonly Label _lblKullanici;
    private readonly Label _lblSifre;
    private readonly Label _lblTekrar;
    private readonly TextBox _txtSifre = new() { UseSystemPasswordChar = true, MaxLength = 100 };
    private readonly TextBox _txtTekrar = new() { UseSystemPasswordChar = true, MaxLength = 100 };
    private readonly GirisCercevesi _sifreCercevesi;
    private readonly GirisCercevesi _tekrarCercevesi;
    private readonly MesajKutusu _hata = new() { Tur = MesajTuru.Hata, BackColor = Tema.Zemin, Visible = false };
    private readonly YuvarlakButon _btnKaydet = new();
    private readonly CapaLogo _logo;

    public IlkKurulumFormu(GirisServisi girisServisi)
    {
        _girisServisi = girisServisi;

        Text = "Marsa — İlk kurulum";
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        MinimizeBox = false;
        StartPosition = FormStartPosition.CenterScreen;
        AutoScaleMode = AutoScaleMode.None;
        BackColor = Tema.Zemin;
        DoubleBuffered = true;

        _logo = new CapaLogo { BackColor = Tema.Zemin, CizgiRengi = Tema.Vurgu };
        _lblBaslik = Etiket("İlk kurulum", 16f, FontStyle.Bold, Tema.YaziAna);
        _lblAciklama = Etiket("Marsa bu bilgisayarda ilk kez açılıyor. Müdür hesabı için bir şifre belirleyin. " +
                              "Diğer kullanıcıları müdür hesabıyla ekleyebilirsiniz.", 10f, FontStyle.Regular, Tema.YaziMenu);
        _lblKullanici = Etiket($"Kullanıcı adı: {GirisServisi.IlkMudurKullaniciAdi}", 10.5f, FontStyle.Bold, Tema.Vurgu);
        _lblSifre = Etiket($"Şifre (en az {KullaniciServisi.EnAzSifreUzunlugu} karakter)", 9.5f, FontStyle.Regular, Tema.YaziSoluk);
        _lblTekrar = Etiket("Şifre (tekrar)", 9.5f, FontStyle.Regular, Tema.YaziSoluk);
        _sifreCercevesi = new GirisCercevesi(_txtSifre) { KoseYaricapi = S(10) };
        _tekrarCercevesi = new GirisCercevesi(_txtTekrar) { KoseYaricapi = S(10) };

        _btnKaydet.Text = "Kaydet ve devam et";
        _btnKaydet.Renk1 = Tema.AktifMavi;
        _btnKaydet.Renk2 = Tema.AktifTurkuaz;
        _btnKaydet.KoseYaricapi = S(10);
        _btnKaydet.Font = new Font("Segoe UI Semibold", 10.5f);
        _btnKaydet.Click += (s, e) => Kaydet();

        Controls.AddRange([_logo, _lblBaslik, _lblAciklama, _lblKullanici, _lblSifre, _sifreCercevesi,
            _lblTekrar, _tekrarCercevesi, _hata, _btnKaydet]);

        // Enter: ilk kutuda ikinciye geçer, ikinci kutuda kaydeder
        _txtSifre.KeyDown += (s, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                _txtTekrar.Focus();
            }
        };
        _txtTekrar.KeyDown += (s, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                Kaydet();
            }
        };

        Yerlestir();
    }

    // Ekran ölçeğine (DPI) göre piksel değeri
    private int S(int deger) => (int)Math.Round(deger * DeviceDpi / 96f);

    private static Label Etiket(string metin, float boyut, FontStyle stil, Color renk) => new()
    {
        Text = metin,
        Font = new Font("Segoe UI", boyut, stil),
        ForeColor = renk,
        BackColor = Color.Transparent,
        AutoSize = false,
        UseMnemonic = false
    };

    private void Kaydet()
    {
        try
        {
            _girisServisi.IlkMuduruKaydet(_txtSifre.Text, _txtTekrar.Text);
            DialogResult = DialogResult.OK;
            Close();
        }
        catch (Exception ex)
        {
            // Kural hataları (kısa şifre, şifreler aynı değil) ve veritabanı hataları kutuda görünür
            _hata.Text = ex is ArgumentException or InvalidOperationException ? ex.Message : "Kaydedilemedi: " + ex.Message;
            _hata.Visible = true;
            Yerlestir();
            _txtSifre.Focus();
            _txtSifre.SelectAll();
        }
    }

    // Yukarıdan aşağıya dizilir; hata kutusu çıkınca pencere uzar
    private void Yerlestir()
    {
        int x = S(32);
        int genislik = S(380);

        _logo.SetBounds(x, S(26), S(52), S(52));
        _lblBaslik.SetBounds(x + S(66), S(34), genislik - S(66), S(36));

        int y = S(94);
        int aciklamaYuksekligi = TextRenderer.MeasureText(_lblAciklama.Text, _lblAciklama.Font, new Size(genislik, 0),
            TextFormatFlags.WordBreak).Height + S(4);
        _lblAciklama.SetBounds(x, y, genislik, aciklamaYuksekligi);
        y += aciklamaYuksekligi + S(12);

        _lblKullanici.SetBounds(x, y, genislik, S(26));
        y += S(38);

        _lblSifre.SetBounds(x, y, genislik, S(22));
        _sifreCercevesi.SetBounds(x, y + S(24), genislik, S(40));
        y += S(76);

        _lblTekrar.SetBounds(x, y, genislik, S(22));
        _tekrarCercevesi.SetBounds(x, y + S(24), genislik, S(40));
        y += S(80);

        if (_hata.Visible)
        {
            int hataYuksekligi = _hata.GerekenYukseklik(genislik);
            _hata.SetBounds(x, y, genislik, hataYuksekligi);
            y += hataYuksekligi + S(14);
        }

        _btnKaydet.SetBounds(x, y, genislik, S(44));
        ClientSize = new Size(genislik + 2 * x, y + S(44) + S(30));
    }
}
