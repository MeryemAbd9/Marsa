using Marsa.Arayuz.Kontroller;
using Marsa.IsMantigi.Servisler;
using Marsa.VeriErisim.Varliklar;

namespace Marsa.Arayuz;

/// <summary>
/// Geçici şifreyle (müdürün ürettiği) giren kullanıcı, programa girmeden önce kendi şifresini iki kez yazar.
/// Vazgeçerse ana ekran açılmaz; giriş ekranına döner. Kurallar KullaniciServisi.YeniSifreBelirle'dedir.
/// </summary>
public class SifreBelirlemeFormu : Form
{
    private readonly KullaniciServisi _kullaniciServisi;
    private readonly Kullanici _kullanici;

    private readonly Label _lblBaslik;
    private readonly Label _lblAciklama;
    private readonly Label _lblSifre;
    private readonly Label _lblTekrar;
    private readonly TextBox _txtSifre = new() { UseSystemPasswordChar = true, MaxLength = 100 };
    private readonly TextBox _txtTekrar = new() { UseSystemPasswordChar = true, MaxLength = 100 };
    private readonly GirisCercevesi _sifreCercevesi;
    private readonly GirisCercevesi _tekrarCercevesi;
    private readonly MesajKutusu _hata = new() { Tur = MesajTuru.Hata, BackColor = Tema.Zemin };
    private readonly YuvarlakButon _btnKaydet = new();
    private readonly YuvarlakButon _btnVazgec = new();
    private readonly CapaLogo _logo;
    private bool _hataVar;

    public SifreBelirlemeFormu(KullaniciServisi kullaniciServisi, Kullanici kullanici)
    {
        _kullaniciServisi = kullaniciServisi;
        _kullanici = kullanici;

        Text = "Marsa — Yeni şifre";
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        AutoScaleMode = AutoScaleMode.None;
        BackColor = Tema.Zemin;
        DoubleBuffered = true;

        _logo = new CapaLogo { BackColor = Tema.Zemin, CizgiRengi = Tema.Vurgu };
        _lblBaslik = Etiket("Yeni şifrenizi belirleyin", 15f, FontStyle.Bold, Tema.YaziAna);
        _lblAciklama = Etiket($"Merhaba {kullanici.AdSoyad}. Geçici şifreyle giriş yaptınız. Devam etmek için " +
                              "sadece sizin bileceğiniz yeni bir şifre belirleyin.", 10f, FontStyle.Regular, Tema.YaziMenu);
        _lblSifre = Etiket($"Yeni şifre (en az {KullaniciServisi.EnAzSifreUzunlugu} karakter)", 9.5f, FontStyle.Regular, Tema.YaziSoluk);
        _lblTekrar = Etiket("Yeni şifre (tekrar)", 9.5f, FontStyle.Regular, Tema.YaziSoluk);
        _sifreCercevesi = new GirisCercevesi(_txtSifre) { KoseYaricapi = S(10) };
        _tekrarCercevesi = new GirisCercevesi(_txtTekrar) { KoseYaricapi = S(10) };

        DugmeHazirla(_btnKaydet, "Kaydet ve devam et", Tema.AktifMavi, Tema.AktifTurkuaz);
        _btnKaydet.Click += (s, e) => Kaydet();
        DugmeHazirla(_btnVazgec, "Vazgeç", Tema.Kenarlik, Tema.Kenarlik);
        _btnVazgec.Click += (s, e) => Close();

        Controls.AddRange([_logo, _lblBaslik, _lblAciklama, _lblSifre, _sifreCercevesi,
            _lblTekrar, _tekrarCercevesi, _hata, _btnVazgec, _btnKaydet]);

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

    private void DugmeHazirla(YuvarlakButon dugme, string metin, Color renk1, Color renk2)
    {
        dugme.Text = metin;
        dugme.Renk1 = renk1;
        dugme.Renk2 = renk2;
        dugme.KoseYaricapi = S(10);
        dugme.Font = new Font("Segoe UI Semibold", 10.5f);
    }

    private void Kaydet()
    {
        try
        {
            _kullaniciServisi.YeniSifreBelirle(_kullanici, _txtSifre.Text, _txtTekrar.Text);
            _txtSifre.Clear();
            _txtTekrar.Clear();
            DialogResult = DialogResult.OK;
            Close();
        }
        catch (Exception ex)
        {
            // Kural hataları (kısa şifre, şifreler aynı değil, geçici şifreyle aynı) ve veritabanı hataları kutuda görünür
            _hata.Text = ex is ArgumentException or InvalidOperationException ? ex.Message : "Kaydedilemedi: " + ex.Message;
            _hataVar = true;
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
        _lblBaslik.SetBounds(x + S(66), S(36), genislik - S(66), S(34));

        int y = S(94);
        int aciklamaYuksekligi = TextRenderer.MeasureText(_lblAciklama.Text, _lblAciklama.Font, new Size(genislik, 0),
            TextFormatFlags.WordBreak).Height + S(4);
        _lblAciklama.SetBounds(x, y, genislik, aciklamaYuksekligi);
        y += aciklamaYuksekligi + S(16);

        _lblSifre.SetBounds(x, y, genislik, S(22));
        _sifreCercevesi.SetBounds(x, y + S(24), genislik, S(40));
        y += S(76);

        _lblTekrar.SetBounds(x, y, genislik, S(22));
        _tekrarCercevesi.SetBounds(x, y + S(24), genislik, S(40));
        y += S(80);

        // Visible, pencere gösterilmeden önce hep false okunduğu için ayrı bayrak tutulur
        _hata.Visible = _hataVar;
        if (_hataVar)
        {
            int hataYuksekligi = _hata.GerekenYukseklik(genislik);
            _hata.SetBounds(x, y, genislik, hataYuksekligi);
            y += hataYuksekligi + S(14);
        }

        int yarim = (genislik - S(10)) / 2;
        _btnVazgec.SetBounds(x, y, yarim, S(44));
        _btnKaydet.SetBounds(x + genislik - yarim, y, yarim, S(44));
        ClientSize = new Size(genislik + 2 * x, y + S(44) + S(30));
    }
}
