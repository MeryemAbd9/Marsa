using Marsa.IsMantigi;
using Marsa.IsMantigi.Servisler;
using Marsa.VeriErisim.Enumlar;
using Marsa.VeriErisim.Varliklar;

namespace Marsa.Arayuz.Kontroller;

/// <summary>
/// Ayarlar > Kullanıcılar sekmesinin sağ kartı: seçili kullanıcının bilgileri, müdürü uyaran notlar ve
/// duruma göre düğmeler (başvuruyu onayla/reddet, şifre talebini onayla/reddet, aktif/pasif, şifre sıfırla).
/// Geçici şifre üretilince bir kez gösterilir. Kurallar KullaniciServisi'ndedir.
/// </summary>
public class KullaniciDetayKarti : YuvarlakPanel
{
    private sealed record Satir(string Etiket, string Deger);

    private sealed record Not(MesajTuru Tur, string Metin);

    private readonly ServisKurulumu _servisler;
    private readonly Kullanici _yapan;

    private readonly Label _lblBaslik = new();
    private readonly YuvarlakButon _btnYeni = new();
    private readonly KaydirmaAlani _kaydirma = new();
    private readonly MesajKutusu _hata = new() { Tur = MesajTuru.Hata, Visible = false };
    private readonly YuvarlakButon[] _dugmeler = [new(), new(), new(), new()];
    private readonly Action?[] _islemler = new Action?[4];
    private readonly Font _adFontu = new("Segoe UI", 13f, FontStyle.Bold);
    private readonly Font _yaziFontu = new("Segoe UI", 9.75f);

    private KullaniciSatiri? _satir;
    private List<Satir> _satirlar = [];
    private List<Not> _notlar = [];
    private int _dugmeSatiri;

    /// <summary>Bir işlem yapılınca (kullanıcının numarasıyla); sayfa listeyi ve bildirim sayısını yeniler.</summary>
    public event Action<int>? IslemYapildi;

    /// <summary>"+ Yeni kullanıcı" düğmesine basılınca.</summary>
    public event EventHandler? YeniKullaniciIstendi;

    // Tehlikeli işlem (Reddet, Pasif yap): koyu kırmızı zemin, kırmızı tonlu kenar ve yazı
    private static readonly Color Kirmizi = Tema.TehlikeZemini;

    public KullaniciDetayKarti(ServisKurulumu servisler, Kullanici yapan)
    {
        _servisler = servisler;
        _yapan = yapan;
        DolguRengi = Tema.PanelZemini;
        KenarRengi = Tema.Kenarlik;

        _lblBaslik.Text = "Kullanıcı bilgisi";
        _lblBaslik.Font = new Font("Segoe UI", 12f, FontStyle.Bold);
        _lblBaslik.ForeColor = Tema.YaziAna;
        _lblBaslik.BackColor = Color.Transparent;
        _lblBaslik.TextAlign = ContentAlignment.MiddleLeft;
        _lblBaslik.AutoEllipsis = true;
        Controls.Add(_lblBaslik);

        DugmeHazirla(_btnYeni, "+ Yeni kullanıcı", Tema.VurguKoyu, Tema.VurguKoyu);
        _btnYeni.Click += (s, e) => YeniKullaniciIstendi?.Invoke(this, EventArgs.Empty);

        _kaydirma.BackColor = Tema.PanelZemini;
        _kaydirma.Icerik.BackColor = Tema.PanelZemini;
        _kaydirma.YukseklikHesabi = genislik => Ciz(null, genislik);
        _kaydirma.Icerik.Paint += (s, e) => Ciz(e.Graphics, _kaydirma.Icerik.Width);
        Controls.Add(_kaydirma);
        Controls.Add(_hata);

        for (int i = 0; i < _dugmeler.Length; i++)
        {
            int sira = i;
            DugmeHazirla(_dugmeler[i], "", Tema.Kenarlik, Tema.Kenarlik);
            _dugmeler[i].Click += (s, e) => _islemler[sira]?.Invoke();
        }
        Goster(null);
    }

    /// <summary>Seçili kullanıcıyı gösterir; null verilirse "kullanıcı seçin" yazar.</summary>
    public void Goster(KullaniciSatiri? satir)
    {
        _satir = satir;
        HatayiGoster(null);
        _satirlar = satir == null ? [] : Satirlar(satir);
        _notlar = satir == null ? [] : Notlar(satir);
        DugmeleriKur(satir);
        _kaydirma.BasaDon();
        _kaydirma.Yenile();
        _kaydirma.Icerik.Invalidate();
        PerformLayout();
    }

    // Ekran ölçeğine (DPI) göre piksel değeri
    private int S(int deger) => (int)Math.Round(deger * DeviceDpi / 96f);

    private bool KendisiMi(KullaniciSatiri satir) => satir.Id == _yapan.Id;

    private static List<Satir> Satirlar(KullaniciSatiri k)
    {
        var satirlar = new List<Satir>
        {
            new("Kullanıcı adı", k.KullaniciAdi),
            new("Rol", HesapGorunumu.RolAdi(k.Rol)),
            new("Durum", HesapGorunumu.DurumBilgisi(k.Durum, sifreTalebiVar: false).Ad)
        };
        if (k.Rol == KullaniciRolu.Tuccar)
        {
            satirlar.Add(new("Tüccar", k.TuccarAdi ?? "—"));
            satirlar.Add(new("Vergi / Kimlik No", k.VergiKimlikNo ?? "Yok"));
            satirlar.Add(new("Tüccarın araçları", k.TuccarAracSayisi.ToString()));
            satirlar.Add(new("Tüccarın diğer hesapları", k.TuccarinDigerHesapSayisi.ToString()));
        }
        satirlar.Add(new("Şifre", k.SifreDegistirmeli ? "Geçici (ilk girişte değiştirecek)" : "Kullanıcı belirledi"));
        if (k.SifreTalebiZamani != null)
        {
            satirlar.Add(new("Şifre talebi", k.SifreTalebiZamani.Value.ToString("dd.MM.yyyy HH:mm")));
        }
        return satirlar;
    }

    private List<Not> Notlar(KullaniciSatiri k)
    {
        var notlar = new List<Not>();
        if (KendisiMi(k))
        {
            notlar.Add(new(MesajTuru.Bilgi, "Bu sizin hesabınız. Kendi hesabınızı pasif yapamaz, şifrenizi buradan sıfırlayamazsınız."));
        }

        switch (k.Durum)
        {
            case HesapDurumu.OnayBekliyor when k.TuccarAracSayisi > 0 || k.TuccarinDigerHesapSayisi > 0:
                notlar.Add(new(MesajTuru.Uyari,
                    $"Bu başvuru MEVCUT bir tüccar kaydına bağlanacak: {k.TuccarAdi} ({k.TuccarAracSayisi} araç). " +
                    (k.TuccarinDigerHesapSayisi > 0 ? $"Bu tüccarın zaten {k.TuccarinDigerHesapSayisi} hesabı var. " : "") +
                    "Başvuranın bu tüccar olduğundan emin olun."));
                break;
            case HesapDurumu.OnayBekliyor:
                notlar.Add(new(MesajTuru.Bilgi,
                    $"Kayıt başvurusu: yeni tüccar kaydı ({k.TuccarAdi}). Onaylarsanız kullanıcı giriş yapabilir."));
                break;
            case HesapDurumu.Reddedildi:
                notlar.Add(new(MesajTuru.Bilgi, "Başvuru reddedildi. Hesap silinmez ama giriş yapamaz."));
                break;
        }

        if (k.SifreTalebiZamani != null)
        {
            notlar.Add(new(MesajTuru.Uyari,
                "Kullanıcı \"Şifremi unuttum\" talebi gönderdi. Onaylarsanız geçici şifre üretilir; " +
                "şifreyi kullanıcıya siz iletirsiniz. Kullanıcı ilk girişte kendi şifresini belirler."));
        }
        return notlar;
    }

    // Duruma göre en fazla iki satır, her satırda iki düğme
    private void DugmeleriKur(KullaniciSatiri? k)
    {
        var satirlar = new List<((string, Color, Action) Sol, (string, Color, Action) Sag)>();
        if (k != null && !KendisiMi(k))
        {
            if (k.Durum == HesapDurumu.OnayBekliyor)
            {
                satirlar.Add((("Reddet", Kirmizi, () => Onayla("Başvuru reddedilsin mi? Kullanıcı giriş yapamayacak.",
                                  () => _servisler.KullaniciServisi.BasvuruyuReddet(_yapan, k.Id))),
                              ("Onayla", Tema.VurguKoyu, () => Yap(() => _servisler.KullaniciServisi.BasvuruyuOnayla(_yapan, k.Id)))));
            }
            if (k.SifreTalebiZamani != null)
            {
                satirlar.Add((("Talebi reddet", Tema.IcZemin, () => Yap(() => _servisler.KullaniciServisi.SifreTalebiniReddet(_yapan, k.Id))),
                              ("Geçici şifre üret", Tema.VurguKoyu, () => GeciciSifreUret(
                                  () => _servisler.KullaniciServisi.SifreTalebiniOnayla(_yapan, k.Id)))));
            }
            if (k.Durum is HesapDurumu.Aktif or HesapDurumu.Pasif)
            {
                bool aktif = k.Durum == HesapDurumu.Aktif;
                satirlar.Add(((aktif ? "Pasif yap" : "Aktif yap", aktif ? Kirmizi : Tema.IcZemin, () =>
                              {
                                  if (aktif)
                                  {
                                      Onayla("Hesap pasif yapılsın mı? Kullanıcı giriş yapamayacak.",
                                          () => _servisler.KullaniciServisi.AktiflikDegistir(_yapan, k.Id, false));
                                  }
                                  else
                                  {
                                      Yap(() => _servisler.KullaniciServisi.AktiflikDegistir(_yapan, k.Id, true));
                                  }
                              }),
                              ("Şifre sıfırla", Tema.IcZemin, () =>
                              {
                                  if (Sor("Şifre sıfırlansın mı? Kullanıcının mevcut şifresi hemen geçersiz olur."))
                                  {
                                      GeciciSifreUret(() => _servisler.KullaniciServisi.SifreSifirla(_yapan, k.Id));
                                  }
                              })));
            }
        }

        // Bir hesapta en fazla iki satır olur (örn. aktif hesap + açık şifre talebi); ilk satır en altta durur
        satirlar = satirlar.Take(2).ToList();
        _dugmeSatiri = satirlar.Count;
        for (int i = 0; i < _dugmeler.Length; i++)
        {
            int satirNo = i / 2;
            bool gorunur = satirNo < satirlar.Count;
            _dugmeler[i].Visible = gorunur;
            _islemler[i] = null;
            if (!gorunur)
            {
                continue;
            }
            var (metin, renk, islem) = i % 2 == 0 ? satirlar[satirNo].Sol : satirlar[satirNo].Sag;
            _dugmeler[i].Text = metin;
            _dugmeler[i].Renk1 = renk;
            _dugmeler[i].Renk2 = renk;
            // Tehlikeli işlemin yazısı da kırmızı tondadır
            _dugmeler[i].ForeColor = renk == Tema.TehlikeZemini ? Tema.Hata : Tema.YaziAna;
            _dugmeler[i].Invalidate();
            _islemler[i] = islem;
        }
    }

    private void Yap(Action islem)
    {
        if (_satir == null)
        {
            return;
        }
        int id = _satir.Id;
        try
        {
            islem();
            IslemYapildi?.Invoke(id);
        }
        catch (Exception ex)
        {
            HatayiGoster(ex.Message);
        }
    }

    private void Onayla(string soru, Action islem)
    {
        if (Sor(soru))
        {
            Yap(islem);
        }
    }

    private bool Sor(string soru) =>
        MessageBox.Show(FindForm(), soru, "Marsa", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes;

    // Program şifreyi üretir; müdüre bir kez gösterilir, sonra hiçbir yerde görünmez
    private void GeciciSifreUret(Func<string> islem)
    {
        if (_satir == null)
        {
            return;
        }
        KullaniciSatiri satir = _satir;
        string? sifre = null;
        Yap(() => sifre = islem());
        if (sifre != null)
        {
            using var pencere = new GeciciSifrePenceresi($"{satir.AdSoyad}  ·  kullanıcı adı: {satir.KullaniciAdi}", sifre);
            pencere.ShowDialog(FindForm());
        }
    }

    private void HatayiGoster(string? hata)
    {
        _hata.Text = hata ?? "";
        _hata.Visible = hata != null;
        PerformLayout();
    }

    private void DugmeHazirla(YuvarlakButon dugme, string metin, Color renk1, Color renk2)
    {
        dugme.Text = metin;
        dugme.Renk1 = renk1;
        dugme.Renk2 = renk2;
        dugme.KoseYaricapi = S(10);
        dugme.Font = new Font("Segoe UI Semibold", 9.5f);
        Controls.Add(dugme);
    }

    protected override void OnLayout(LayoutEventArgs e)
    {
        base.OnLayout(e);
        int x = S(16);
        int genislik = Width - 2 * x;

        // Dar kartta düğme kısa yazılır ki başlık iki satıra bölünmesin
        _btnYeni.Text = genislik < S(330) ? "+ Yeni" : "+ Yeni kullanıcı";
        int yeniGenisligi = Math.Min(genislik < S(330) ? S(90) : S(150), genislik / 2);
        _btnYeni.SetBounds(x + genislik - yeniGenisligi, S(14), yeniGenisligi, S(34));
        _lblBaslik.SetBounds(x + S(2), S(14), genislik - yeniGenisligi - S(8), S(34));

        // Düğme satırları alttan yukarı
        int y = Height - S(14);
        int yarim = (genislik - S(8)) / 2;
        for (int satir = 0; satir < 2; satir++)
        {
            if (satir >= _dugmeSatiri)
            {
                continue;
            }
            // İlk satır (en önemli) en altta
            y -= S(40);
            _dugmeler[satir * 2].SetBounds(x, y, yarim, S(40));
            _dugmeler[satir * 2 + 1].SetBounds(x + genislik - yarim, y, yarim, S(40));
            y -= S(8);
        }

        if (_hata.Text.Length > 0)
        {
            int yukseklik = _hata.GerekenYukseklik(genislik);
            y -= yukseklik;
            _hata.SetBounds(x, y, genislik, yukseklik);
            y -= S(8);
        }

        int ust = S(58);
        _kaydirma.SetBounds(S(4), ust, Width - S(8), Math.Max(0, y - ust - S(4)));
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        using var kalem = new Pen(Tema.Kenarlik);
        e.Graphics.DrawLine(kalem, S(16), S(54), Width - S(16), S(54));
    }

    // g null ise sadece yüksekliği hesaplar (KaydirmaAlani için); değilse çizer
    private int Ciz(Graphics? g, int genislik)
    {
        int x = S(12);
        int w = Math.Max(1, genislik - 2 * x);
        int y = S(10);
        float olcek = DeviceDpi / 96f;

        if (_satir == null)
        {
            if (g != null)
            {
                TextRenderer.DrawText(g, "Listeden bir kullanıcı seçin.", _yaziFontu, new Rectangle(x, y, w, S(24)),
                    Tema.YaziSoluk, TextFormatFlags.Left | TextFormatFlags.NoPrefix);
            }
            return y + S(30);
        }

        // Ad ve durum etiketi
        int adYuksekligi = IkiYanliYazi.MetinYuksekligi(_satir.AdSoyad, _adFontu, w, S(28));
        if (g != null)
        {
            IkiYanliYazi.MetinCiz(g, x, y, w, _satir.AdSoyad, _adFontu, S(28), Tema.YaziAna);
        }
        y += adYuksekligi + S(4);

        var (durumAdi, durumRengi) = HesapGorunumu.DurumBilgisi(_satir.Durum, _satir.SifreTalebiZamani != null);
        if (g != null)
        {
            using var etiketFontu = new Font("Segoe UI Semibold", 8.5f);
            int etiketGenisligi = TextRenderer.MeasureText(durumAdi, etiketFontu).Width + S(20);
            Sekiller.DurumEtiketiCiz(g, durumAdi, etiketFontu, durumRengi, new Rectangle(x, y, etiketGenisligi, S(26)), olcek);
        }
        y += S(36);

        foreach (Satir satir in _satirlar)
        {
            y += g == null
                ? IkiYanliYazi.Yukseklik(satir.Etiket, satir.Deger, _yaziFontu, w, S(28), S(12))
                : IkiYanliYazi.Ciz(g, x, y, w, satir.Etiket, satir.Deger, _yaziFontu, S(28), S(12), Tema.YaziSoluk, Tema.YaziAna);
        }
        y += S(8);

        foreach (Not not in _notlar)
        {
            int yukseklik = MesajKutusu.Yukseklik(w, not.Metin, olcek);
            if (g != null)
            {
                MesajKutusu.Ciz(g, new Rectangle(x, y, w - 1, yukseklik - 1), not.Tur, not.Metin, olcek);
            }
            y += yukseklik + S(8);
        }
        return y + S(4);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _adFontu.Dispose();
            _yaziFontu.Dispose();
        }
        base.Dispose(disposing);
    }
}
