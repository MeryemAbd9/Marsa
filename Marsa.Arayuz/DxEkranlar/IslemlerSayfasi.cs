using Marsa.Arayuz.Kontroller;
using Marsa.IsMantigi;
using Marsa.IsMantigi.Guvenlik;
using Marsa.IsMantigi.Servisler;
using Marsa.VeriErisim.Enumlar;
using Marsa.VeriErisim.Varliklar;

namespace Marsa.Arayuz.DxEkranlar;

/// <summary>
/// "İşlemler" sayfası: sahadaki araçlar. Solda liste (arama ve süzgeçler), sağda seçilen aracın detayı
/// veya yeni araç / düzeltme formu. Servis rolün görebildiği araçları verir; süzgeçler ekranda uygulanır.
/// </summary>
public class IslemlerSayfasi : Panel
{
    private const string TumGemiler = "Gemi: Tümü";

    private readonly ServisKurulumu _servisler;
    private readonly Kullanici _kullanici;
    private readonly bool _kayitYapar;

    // Durum süzgecinin seçenekleri: görünen ad ve araca uyup uymadığı
    private readonly List<(string Ad, Func<AracSatiri, bool> Uyar)> _durumlar =
    [
        ("Durum: Sahadakiler", a => a.Durum is AracDurumu.Sahada or AracDurumu.OdemeTalebiCikarildi or AracDurumu.Odendi),
        ("Durum: Tümü", a => true),
        ("Durum: Sahada", a => a.Durum == AracDurumu.Sahada),
        ("Durum: Talep çıkarıldı", a => a.Durum == AracDurumu.OdemeTalebiCikarildi),
        ("Durum: Ödendi", a => a.Durum == AracDurumu.Odendi),
        ("Durum: Çıktı", a => a.Durum == AracDurumu.Cikti),
        ("Durum: Limana devredildi", a => a.Durum == AracDurumu.LimanaDevredildi)
    ];

    private readonly TableLayoutPanel _suzgecAlani = new();
    private readonly IpucluMetinKutusu _txtArama = new();
    private readonly AcilirListe _cmbDurum = new();
    private readonly AcilirListe _cmbGemi = new();
    private readonly YuvarlakButon _btnYeni = new();
    private readonly MesajKutusu _lblHata = new() { Tur = MesajTuru.Hata, BackColor = Tema.Zemin };
    private readonly Panel _hataAlani = new();

    private readonly AracListesiKarti _liste = new();
    private readonly AracDetayKarti _detay;
    private readonly AracFormKarti _form;

    private List<AracSatiri> _araclar = [];

    // Sayfa gizliyken Visible hep false okunduğu için formun açık olduğu ayrıca tutulur
    private bool _formAcik;

    // Gemi listesi doldurulurken süzgeç her değişiklikte tekrar çalışmasın
    private bool _gemilerDolduruluyor;

    public IslemlerSayfasi(ServisKurulumu servisler, Kullanici kullanici)
    {
        _servisler = servisler;
        _kullanici = kullanici;
        _kayitYapar = YetkiKontrolu.AracKaydiYapabilir(kullanici.Rol);

        // 180 günü geçen araçları sadece devredebilen (Müdür) ayrıca süzer
        if (YetkiKontrolu.LimanaDevredebilir(kullanici.Rol))
        {
            _durumlar.Add(("Durum: Süresi dolanlar", a => a.SuresiDolduMu));
        }

        // Sayfa kaymaz: her şey pencereye sığar, sadece liste ve sağdaki kart kendi içinde kayar
        Padding = new Padding(S(16), S(16), 0, 0);

        _detay = new AracDetayKarti(servisler, kullanici);
        _form = new AracFormKarti(servisler, kullanici);

        // Dock sırası: önce Fill, sonra üstten alta doğru ters sırayla
        IcerikAlaniniKur();
        HataEtiketiniKur();
        SuzgecleriKur();

        _liste.SecimDegisti += (s, e) => DetayiYenile();
        _detay.IslemYapildi += mesaj => IslemSonrasi(_liste.SeciliAracId, mesaj);
        _detay.DuzeltIstendi += detay => Dene(() => FormuAc(detay));
        _form.Kaydedildi += id => { FormuKapat(); IslemSonrasi(id, "Araç bilgileri kaydedildi."); };
        _form.Vazgecildi += (s, e) => { FormuKapat(); DetayiYenile(); };

        FormuKapat();
    }

    /// <summary>Araçları yeniden okur. Numara verilirse o araç seçilir.</summary>
    public void Yenile(int? secilecekAracId = null)
    {
        Dene(() =>
        {
            _araclar = _servisler.AracServisi.AraclariGetir(_kullanici);
            GemileriDoldur();
            SuzgecleriUygula(secilecekAracId);
        });
    }

    // Ekran ölçeğine (DPI) göre piksel değeri
    private int S(int deger) => (int)Math.Round(deger * DeviceDpi / 96f);

    // ---------- Kurulum ----------

    // Gemiler sayfasındaki gibi: liste %67, sağdaki kart %33 (detay ve form aynı yerde, biri görünür)
    private void IcerikAlaniniKur()
    {
        var alan = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1 };
        alan.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 200f / 3));
        alan.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / 3));
        alan.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        Controls.Add(alan);

        _liste.Dock = DockStyle.Fill;
        _liste.KoseYaricapi = S(16);
        _liste.Margin = new Padding(0, 0, S(16), S(16));
        alan.Controls.Add(_liste, 0, 0);

        var sag = new Panel { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 0, S(16)) };
        foreach (YuvarlakPanel kart in new YuvarlakPanel[] { _detay, _form })
        {
            kart.Dock = DockStyle.Fill;
            kart.KoseYaricapi = S(16);
            sag.Controls.Add(kart);
        }
        alan.Controls.Add(sag, 1, 0);
    }

    private void HataEtiketiniKur()
    {
        // Kırmızı mesaj kutusu; altında boşluk kalsın diye bir kenar payı paneli içinde durur
        _lblHata.Dock = DockStyle.Fill;
        _hataAlani.Dock = DockStyle.Top;
        _hataAlani.Padding = new Padding(0, 0, S(16), S(12));
        _hataAlani.Visible = false;
        _hataAlani.Controls.Add(_lblHata);
        Controls.Add(_hataAlani);
    }

    // Arama kutusu (geniş), durum ve gemi listeleri, "+ Yeni araç" düğmesi (sadece kayıt yapabilene)
    private void SuzgecleriKur()
    {
        _suzgecAlani.Dock = DockStyle.Top;
        _suzgecAlani.Height = S(54);
        _suzgecAlani.ColumnCount = 4;
        _suzgecAlani.RowCount = 1;
        // Oranla paylaşılır: pencere daralınca arama kutusu da listeler de birlikte daralır, arama ezilmez
        _suzgecAlani.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 44));
        _suzgecAlani.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 30));
        _suzgecAlani.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 26));
        _suzgecAlani.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, _kayitYapar ? S(150) : 0));
        _suzgecAlani.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        Controls.Add(_suzgecAlani);

        _txtArama.Ipucu = $"Ara: tam şasi no veya son {AracServisi.SonHaneSayisi} hanesi";
        _txtArama.IpucuRengi = Tema.YaziSoluk;
        _txtArama.CharacterCasing = CharacterCasing.Upper;
        _txtArama.MaxLength = 30;
        _txtArama.TextChanged += (s, e) => Dene(() => SuzgecleriUygula(null));
        // Enter'a basılınca kısa yazı için uyarı gösterilir (yazarken gösterilmez)
        _txtArama.KeyDown += (s, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true; // Windows'un "bip" sesi çıkmasın
                Dene(() => SuzgecleriUygula(null, enterBasildi: true));
            }
        };
        _suzgecAlani.Controls.Add(Cerceve(_txtArama), 0, 0);

        _cmbDurum.Items.AddRange(_durumlar.Select(d => (object)d.Ad).ToArray());
        _cmbDurum.SelectedIndex = 0;
        _cmbDurum.SelectedIndexChanged += (s, e) => Dene(() => SuzgecleriUygula(null));
        _suzgecAlani.Controls.Add(Cerceve(_cmbDurum), 1, 0);

        _cmbGemi.Items.Add(TumGemiler);
        _cmbGemi.SelectedIndex = 0;
        _cmbGemi.SelectedIndexChanged += (s, e) =>
        {
            if (!_gemilerDolduruluyor)
            {
                Dene(() => SuzgecleriUygula(null));
            }
        };
        _suzgecAlani.Controls.Add(Cerceve(_cmbGemi), 2, 0);

        if (_kayitYapar)
        {
            _btnYeni.Text = "+  Yeni araç";
            _btnYeni.Renk1 = Tema.AktifMavi;
            _btnYeni.Renk2 = Tema.AktifTurkuaz;
            _btnYeni.KoseYaricapi = S(10);
            _btnYeni.Font = new Font("Segoe UI Semibold", 10f);
            _btnYeni.Dock = DockStyle.Fill;
            _btnYeni.Margin = new Padding(0, S(4), S(16), S(12));
            _btnYeni.Click += (s, e) => Dene(() => FormuAc(null));
            _suzgecAlani.Controls.Add(_btnYeni, 3, 0);
        }
    }

    private GirisCercevesi Cerceve(Control icKontrol) => new(icKontrol)
    {
        Dock = DockStyle.Fill,
        KoseYaricapi = S(10),
        Margin = new Padding(0, S(4), S(16), S(12))
    };

    // Gemi listesi, listedeki araçların gemilerinden oluşur; seçili gemi korunur
    private void GemileriDoldur()
    {
        string? secili = _cmbGemi.SelectedItem as string;
        string[] gemiler = _araclar.Select(a => a.GemiAdi).Distinct()
            .OrderBy(g => g, StringComparer.Create(UcretGorunumu.Turkce, true)).ToArray();

        _gemilerDolduruluyor = true;
        _cmbGemi.BeginUpdate();
        _cmbGemi.Items.Clear();
        _cmbGemi.Items.Add(TumGemiler);
        _cmbGemi.Items.AddRange(gemiler.Select(g => (object)("Gemi: " + g)).ToArray());
        int sira = _cmbGemi.Items.IndexOf(secili ?? TumGemiler);
        _cmbGemi.SelectedIndex = Math.Max(0, sira);
        _cmbGemi.EndUpdate();
        _gemilerDolduruluyor = false;
    }

    // ---------- Arama ve süzgeçler ----------

    // A1: kutu boşsa süzgeçlere göre liste; yazı varsa tam şasi no veya son 6 hane (süzgeçlerden bağımsız).
    // 6 haneden kısa yazıda arama yapılmaz, liste süzgeçlere göre kalır; Enter'a basılırsa turuncu uyarı çıkar.
    private void SuzgecleriUygula(int? secilecekAracId, bool enterBasildi = false)
    {
        int? secili = secilecekAracId ?? _liste.SeciliAracId;
        string aranan = _txtArama.Text.Trim();

        if (aranan.Length >= AracServisi.SonHaneSayisi)
        {
            // 6 hane veya tam şasi no: sonuç kendiliğinden gelir; yoksa mavi bilgi kutusu
            List<AracSatiri> bulunan = _servisler.AracServisi.SasiNoIleAra(_kullanici, aranan);
            _liste.Goster(bulunan, secili, "Bu şasi numarasıyla araç bulunamadı.", MesajTuru.Bilgi);
            return;
        }

        if (aranan.Length > 0 && enterBasildi)
        {
            _liste.Goster([], secili,
                $"Tam şasi numarasını veya son {AracServisi.SonHaneSayisi} hanesini yazın.", MesajTuru.Uyari);
            return;
        }

        Func<AracSatiri, bool> durumUyar = _durumlar[Math.Max(0, _cmbDurum.SelectedIndex)].Uyar;
        string? gemi = _cmbGemi.SelectedIndex > 0 ? ((string)_cmbGemi.SelectedItem!)["Gemi: ".Length..] : null;

        List<AracSatiri> araclar = _araclar
            .Where(a => durumUyar(a) && (gemi == null || a.GemiAdi == gemi))
            .ToList();
        _liste.Goster(araclar, secili, _araclar.Count == 0 ? "Henüz araç kaydı yok" : "Bu süzgeçlere uyan araç yok");
    }

    // ---------- Detay, form, işlemler ----------

    private void DetayiYenile()
    {
        if (_formAcik)
        {
            return;
        }

        Dene(() =>
        {
            int? id = _liste.SeciliAracId;
            _detay.Goster(id == null ? null : _servisler.AracServisi.DetayGetir(_kullanici, id.Value));
        });
    }

    private void FormuAc(AracDetayi? duzeltilecek)
    {
        _form.Ac(duzeltilecek);
        _formAcik = true;
        _detay.Visible = false;
        _form.Visible = true;
        _form.BringToFront();
    }

    private void FormuKapat()
    {
        _formAcik = false;
        _form.Visible = false;
        _detay.Visible = true;
        _detay.BringToFront();
    }

    // İşlemden sonra liste yenilenir, araç seçili kalır ve mesaj detayın altında yeşil görünür.
    // Kaydedilen araç süzgeçlere uymuyorsa (örn. arama) görünsün diye arama temizlenir.
    private void IslemSonrasi(int? aracId, string mesaj)
    {
        if (aracId != null && _txtArama.Text.Length > 0)
        {
            _txtArama.Text = "";
        }
        Yenile(aracId);

        if (aracId != null && _liste.SeciliAracId == aracId && _detay.Detay != null)
        {
            _detay.Goster(_detay.Detay, mesaj);
        }
    }

    // Hata olursa uygulama kapanmaz, mesaj sayfanın üstünde görünür
    private void Dene(Action islem)
    {
        try
        {
            _hataAlani.Visible = false;
            islem();
        }
        catch (Exception ex)
        {
            _lblHata.Text = "İşlem yapılamadı: " + ex.Message;
            int genislik = Math.Max(S(300), ClientSize.Width - Padding.Horizontal - S(16));
            _hataAlani.Height = _lblHata.GerekenYukseklik(genislik) + _hataAlani.Padding.Vertical;
            _hataAlani.Visible = true;
        }
    }
}
