using Marsa.Arayuz.Kontroller;
using Marsa.IsMantigi.Servisler;

namespace Marsa.Arayuz;

/// <summary>
/// Giriş ekranının diğer iki kartı: "Kayıt ol" (sadece tüccar) ve "Şifremi unuttum".
/// Giriş kartıyla aynı yerde durur; aynı anda sadece biri görünür. Kurallar KayitServisi'ndedir.
/// </summary>
public partial class GirisFormu
{
    private static readonly Color Yesil = Color.FromArgb(16, 128, 80);
    private static readonly Color Kirmizi = Color.FromArgb(200, 40, 40);

    private YuvarlakPanel _kayitKarti = null!;
    private TextBox _txtKayitAd = null!;
    private TextBox _txtKayitTelefon = null!;
    private TextBox _txtKayitVergi = null!;
    private TextBox _txtKayitKullanici = null!;
    private TextBox _txtKayitSifre = null!;
    private TextBox _txtKayitTekrar = null!;
    private Label _lblKayitMesaj = null!;

    private YuvarlakPanel _sifreKarti = null!;
    private TextBox _txtTalepKullanici = null!;
    private TextBox _txtTalepVergi = null!;
    private Label _lblTalepMesaj = null!;

    // ---------- Kayıt ol ----------

    private void KayitKartiniOlustur()
    {
        _kayitKarti = BeyazKart(S(610));
        _kayitKarti.Controls.Add(OrtaliEtiket("Tüccar kaydı", 20f, FontStyle.Bold, Lacivert, S(24), S(42)));
        _kayitKarti.Controls.Add(OrtaliEtiket("Hesabınız müdür onayından sonra açılır.", 10.5f, FontStyle.Regular, Gri, S(66), S(24)));

        _lblKayitMesaj = MesajEtiketi();
        int sol = S(30);
        int tam = S(400);
        int yarim = S(195);
        int sag = sol + tam - yarim;

        AlanEtiketi(_kayitKarti, "Ad soyad / firma adı", sol, S(102));
        _txtKayitAd = GirisAlaniEkle(_kayitKarti, sol, S(126), tam, "\uE77B", "Vergi / kimlik kaydındaki ad", false, KayitOl, _lblKayitMesaj);

        AlanEtiketi(_kayitKarti, "Telefon", sol, S(184));
        _txtKayitTelefon = GirisAlaniEkle(_kayitKarti, sol, S(208), yarim, null, "İsteğe bağlı", false, KayitOl, _lblKayitMesaj);
        AlanEtiketi(_kayitKarti, "Vergi / Kimlik No", sag, S(184));
        _txtKayitVergi = GirisAlaniEkle(_kayitKarti, sag, S(208), yarim, null, "Sadece rakam", false, KayitOl, _lblKayitMesaj);
        _txtKayitVergi.MaxLength = 24;

        AlanEtiketi(_kayitKarti, "Kullanıcı adı", sol, S(266));
        _txtKayitKullanici = GirisAlaniEkle(_kayitKarti, sol, S(290), tam, "\uE77B", "örn. ahmet.yilmaz", false, KayitOl, _lblKayitMesaj);

        AlanEtiketi(_kayitKarti, "Şifre", sol, S(348));
        _txtKayitSifre = GirisAlaniEkle(_kayitKarti, sol, S(372), yarim, null,
            $"En az {KullaniciServisi.EnAzSifreUzunlugu} karakter", true, KayitOl, _lblKayitMesaj);
        AlanEtiketi(_kayitKarti, "Şifre (tekrar)", sag, S(348));
        _txtKayitTekrar = GirisAlaniEkle(_kayitKarti, sag, S(372), yarim, null, "Tekrar yazın", true, KayitOl, _lblKayitMesaj);

        var btnKayit = new YuvarlakButon
        {
            Text = "Başvuruyu gönder",
            Location = new Point(sol, S(436)),
            Size = new Size(tam, S(50)),
            KoseYaricapi = S(12)
        };
        btnKayit.Click += (s, e) => KayitOl();
        _kayitKarti.Controls.Add(btnKayit);

        _lblKayitMesaj.Location = new Point(sol, S(490));
        _lblKayitMesaj.Size = new Size(tam, S(40));
        _kayitKarti.Controls.Add(_lblKayitMesaj);

        _kayitKarti.Controls.Add(OrtaliBaglanti("←  Girişe dön", S(536), () => KartGoster(_kart)));
        AltBilgiEkle(_kayitKarti, S(576));
    }

    private void KayitOl()
    {
        try
        {
            var bilgi = new TuccarKayitBilgisi(_txtKayitAd.Text, _txtKayitTelefon.Text, _txtKayitVergi.Text,
                _txtKayitKullanici.Text, _txtKayitSifre.Text, _txtKayitTekrar.Text);
            var kullanici = _servisler.KayitServisi.TuccarKayitOl(bilgi);

            foreach (TextBox kutu in new[] { _txtKayitAd, _txtKayitTelefon, _txtKayitVergi, _txtKayitKullanici, _txtKayitSifre, _txtKayitTekrar })
            {
                kutu.Clear();
            }

            // Giriş kartına dön: kullanıcı adı hazır, mesaj yeşil
            KartGoster(_kart);
            _txtKullaniciAdi.Text = kullanici.KullaniciAdi;
            _txtSifre.Clear();
            MesajYaz(_lblHata, "Başvurunuz alındı. Müdür onayladıktan sonra giriş yapabilirsiniz.", basari: true);
        }
        catch (Exception ex)
        {
            MesajYaz(_lblKayitMesaj, ex is ArgumentException or InvalidOperationException
                ? ex.Message
                : "Başvuru kaydedilemedi: " + ex.Message);
        }
    }

    // ---------- Şifremi unuttum ----------

    private void SifreKartiniOlustur()
    {
        _sifreKarti = BeyazKart(S(500));
        _sifreKarti.Controls.Add(OrtaliEtiket("Şifremi unuttum", 20f, FontStyle.Bold, Lacivert, S(24), S(42)));

        var aciklama = new Label
        {
            Text = "Kullanıcı adınızı ve kayıtta yazdığınız Vergi / Kimlik No'yu girin. Müdür onaylayınca " +
                   "size geçici şifre iletilir. Çalışan hesapları için doğrudan müdüre başvurun.",
            Font = new Font("Segoe UI", 10f),
            ForeColor = Gri,
            BackColor = Color.Transparent,
            UseMnemonic = false,
            Location = new Point(S(30), S(74)),
            Size = new Size(S(400), S(66))
        };
        _sifreKarti.Controls.Add(aciklama);

        _lblTalepMesaj = MesajEtiketi();
        AlanEtiketi(_sifreKarti, "Kullanıcı adı", S(30), S(150));
        _txtTalepKullanici = GirisAlaniEkle(_sifreKarti, S(30), S(174), S(400), "\uE77B", "Kullanıcı adınız", false,
            SifreTalebiGonder, _lblTalepMesaj);
        AlanEtiketi(_sifreKarti, "Vergi / Kimlik No", S(30), S(232));
        _txtTalepVergi = GirisAlaniEkle(_sifreKarti, S(30), S(256), S(400), "\uE8D4", "Sadece rakam", false,
            SifreTalebiGonder, _lblTalepMesaj);
        _txtTalepVergi.MaxLength = 24;

        var btnTalep = new YuvarlakButon
        {
            Text = "Talep gönder",
            Location = new Point(S(30), S(322)),
            Size = new Size(S(400), S(50)),
            KoseYaricapi = S(12)
        };
        btnTalep.Click += (s, e) => SifreTalebiGonder();
        _sifreKarti.Controls.Add(btnTalep);

        _lblTalepMesaj.Location = new Point(S(30), S(376));
        _lblTalepMesaj.Size = new Size(S(400), S(40));
        _sifreKarti.Controls.Add(_lblTalepMesaj);

        _sifreKarti.Controls.Add(OrtaliBaglanti("←  Girişe dön", S(424), () => KartGoster(_kart)));
        AltBilgiEkle(_sifreKarti, S(466));
    }

    // Bilgiler doğru da olsa yanlış da olsa aynı mesaj: hesabın var olup olmadığı belli olmaz
    private void SifreTalebiGonder()
    {
        try
        {
            _servisler.KayitServisi.SifreTalebiAc(_txtTalepKullanici.Text, _txtTalepVergi.Text);
            _txtTalepKullanici.Clear();
            _txtTalepVergi.Clear();

            KartGoster(_kart);
            MesajYaz(_lblHata, "Talebiniz alındı, müdür onayından sonra size geçici şifre iletilecek.", basari: true);
        }
        catch (ArgumentException ex)
        {
            // Sadece boş alan uyarısı (hesap hakkında bilgi vermez)
            MesajYaz(_lblTalepMesaj, ex.Message);
        }
        catch (Exception ex)
        {
            MesajYaz(_lblTalepMesaj, "Talep gönderilemedi: " + ex.Message);
        }
    }

    // ---------- Ortak ----------

    /// <summary>Verilen kartı gösterir, diğerlerini gizler; mesajları temizler ve ilk kutuya odaklanır.</summary>
    private void KartGoster(YuvarlakPanel gosterilecek)
    {
        foreach (YuvarlakPanel kart in new[] { _kart, _kayitKarti, _sifreKarti })
        {
            kart.Visible = kart == gosterilecek;
        }
        MesajYaz(_lblHata, null);
        MesajYaz(_lblKayitMesaj, null);
        MesajYaz(_lblTalepMesaj, null);

        TextBox ilkKutu = gosterilecek == _kayitKarti ? _txtKayitAd
            : gosterilecek == _sifreKarti ? _txtTalepKullanici
            : _txtKullaniciAdi;
        ilkKutu.Focus();
    }

    private YuvarlakPanel BeyazKart(int yukseklik)
    {
        var kart = new YuvarlakPanel
        {
            Size = new Size(S(460), yukseklik),
            KoseYaricapi = S(22),
            DolguRengi = Color.White,
            Visible = false
        };
        Controls.Add(kart);
        return kart;
    }

    private void AlanEtiketi(YuvarlakPanel kart, string metin, int x, int y) =>
        kart.Controls.Add(YeniEtiket(metin, 10f, FontStyle.Bold, Lacivert, new Point(x, y)));

    private void AltBilgiEkle(YuvarlakPanel kart, int y)
    {
        kart.Controls.Add(new Panel
        {
            Location = new Point(S(30), y),
            Size = new Size(S(400), 1),
            BackColor = Color.FromArgb(226, 232, 240)
        });
        kart.Controls.Add(OrtaliEtiket("Teknik destek  |  Bilgi işlem birimi", 9.5f, FontStyle.Regular, Gri, y + S(6), S(24)));
    }

    // Kart genişliğinde, ortalı ve tıklanabilir yazı
    private LinkLabel OrtaliBaglanti(string metin, int y, Action tiklaninca)
    {
        var baglanti = new LinkLabel
        {
            Text = metin,
            Font = new Font("Segoe UI Semibold", 10f),
            LinkColor = Color.FromArgb(16, 96, 160),
            ActiveLinkColor = Color.FromArgb(11, 180, 203),
            BackColor = Color.Transparent,
            LinkBehavior = LinkBehavior.HoverUnderline,
            UseMnemonic = false,
            AutoSize = false,
            TextAlign = ContentAlignment.MiddleCenter,
            Location = new Point(S(30), y),
            Size = new Size(S(400), S(24))
        };
        baglanti.LinkClicked += (s, e) => tiklaninca();
        return baglanti;
    }

    // Kartın altındaki hata/bilgi yazısı: ortalı, gerekirse iki satır
    private Label MesajEtiketi() => new()
    {
        Font = new Font("Segoe UI", 9.5f),
        ForeColor = Kirmizi,
        BackColor = Color.Transparent,
        AutoSize = false,
        UseMnemonic = false,
        TextAlign = ContentAlignment.MiddleCenter
    };

    /// <summary>Mesajı kırmızı (hata) veya yeşil (başarı) yazar; null verilirse temizler.</summary>
    private static void MesajYaz(Label etiket, string? mesaj, bool basari = false)
    {
        etiket.ForeColor = basari ? Yesil : Kirmizi;
        etiket.Text = mesaj ?? "";
    }
}
