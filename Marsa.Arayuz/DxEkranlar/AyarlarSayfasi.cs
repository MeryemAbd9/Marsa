using System.Globalization;
using Marsa.Arayuz.Kontroller;
using Marsa.IsMantigi;
using Marsa.IsMantigi.Guvenlik;
using Marsa.IsMantigi.Servisler;
using Marsa.VeriErisim.Enumlar;
using Marsa.VeriErisim.Varliklar;

namespace Marsa.Arayuz.DxEkranlar;

/// <summary>
/// "Ayarlar" sayfası (sadece Müdür): Kullanıcılar, Tüccarlar, Acenteler ve Tarifeler sekmeleri.
/// Kullanıcılar: kayıt başvuruları ve şifre talepleri en üstte; ekleme, onay, aktif/pasif, şifre sıfırlama.
/// Tüccarlar ve acenteler: listeleme, ekleme, düzenleme ve silme (sadece hiçbir kayda bağlı değilse; kuralı
/// TanimServisi kontrol eder). Tarifeler: sadece okunur. Kullanıcılar silinmez, pasif yapılır.
/// </summary>
public class AyarlarSayfasi : Panel
{
    // ---------- Tablo satırları (ekranda görünen yazılar hazır) ----------
    // public: DevExpress tablosu özellikleri okuyabilsin diye

    public sealed record KullaniciGridSatiri(KullaniciSatiri K) : IAyarSatiri
    {
        public int Id => K.Id;
        public string AdSoyad => K.AdSoyad;
        public string KullaniciAdi => K.KullaniciAdi;
        public string Rol => HesapGorunumu.RolAdi(K.Rol);
        public string Durum => HesapGorunumu.DurumBilgisi(K.Durum, K.SifreTalebiZamani != null).Ad;
        public string Bilgi => BilgiYazisi(K);
    }

    public sealed record TuccarGridSatiri(TuccarSatiri T) : IAyarSatiri
    {
        public int Id => T.Id;
        public string AdSoyad => T.AdSoyad;
        public string Telefon => T.Telefon ?? "—";
        public string VergiNo => T.VergiKimlikNo ?? "—";
        public string Arac => T.AracSayisi.ToString();
        public string Hesap => T.HesapSayisi.ToString();
    }

    public sealed record AcenteGridSatiri(AcenteSatiri A) : IAyarSatiri
    {
        public int Id => A.Id;
        public string Ad => A.Ad;
        public string Telefon => A.Telefon ?? "—";
        public string Gemi => A.GemiSayisi.ToString();
    }

    public sealed record TarifeGridSatiri(TarifeSatiri T) : IAyarSatiri
    {
        public int Id => T.Id;
        public string Tur => UcretGorunumu.UcretTuruAdi(T.UcretTuru);
        public string Agirlik => AgirlikAraligi(T.MinAgirlikTon, T.MaxAgirlikTon);
        public string Gun => GunAraligi(T.BaslangicGunu, T.BitisGunu);
        public string Fiyat => UcretGorunumu.Para(T.BirimFiyatUsd) + (T.UcretTuru == UcretTuru.Ardiye ? " / gün" : "");
        public string Gecerlilik => UcretGorunumu.Gun(T.GecerlilikBaslangici);
    }

    // Açılır listelerde görünen yazı ve değeri
    private sealed record Secenek(int Id, string Ad)
    {
        public override string ToString() => Ad;
    }

    private static readonly CultureInfo Turkce = CultureInfo.GetCultureInfo("tr-TR");

    private readonly ServisKurulumu _servisler;
    private readonly Kullanici _kullanici;

    private readonly Panel _sekmeAlani = new();
    private readonly List<(YuvarlakButon Sekme, Control Alan)> _sekmeler = [];
    private readonly MesajKutusu _lblHata = new() { Tur = MesajTuru.Hata, BackColor = Tema.Zemin };
    private readonly Panel _hataAlani = new();

    // Kullanıcılar
    private readonly AyarListesiKarti _kullaniciListesi = new() { Baslik = "Kullanıcılar", SayiYazisi = n => $"{n} hesap" };
    private readonly KullaniciDetayKarti _kullaniciDetayi;
    private readonly TanimFormKarti _kullaniciFormu = new();
    private readonly IpucluMetinKutusu _txtKullaniciAd = new() { MaxLength = 100 };
    private readonly IpucluMetinKutusu _txtKullaniciAdi = new() { MaxLength = 30, Ipucu = "örn. ahmet.yilmaz" };
    private readonly AcilirListe _cmbRol = new();
    private readonly AcilirListe _cmbTuccar = new();
    private readonly GirisCercevesi _tuccarCercevesi;
    private List<KullaniciSatiri> _kullanicilar = [];

    // Tüccarlar
    private readonly AyarListesiKarti _tuccarListesi = new() { Baslik = "Tüccarlar", SayiYazisi = n => $"{n} tüccar" };
    private readonly TanimFormKarti _tuccarFormu = new();
    private readonly TextBox _txtTuccarAd = new() { MaxLength = 100 };
    private readonly IpucluMetinKutusu _txtTuccarTelefon = new() { MaxLength = 30, Ipucu = "İsteğe bağlı" };
    private readonly IpucluMetinKutusu _txtTuccarVergi = new() { MaxLength = 24, Ipucu = "İsteğe bağlı; sadece rakam" };
    private List<TuccarSatiri> _tuccarlar = [];
    private int? _duzenlenenTuccarId;

    // Acenteler
    private readonly AyarListesiKarti _acenteListesi = new() { Baslik = "Acenteler", SayiYazisi = n => $"{n} acente" };
    private readonly TanimFormKarti _acenteFormu = new();
    private readonly TextBox _txtAcenteAd = new() { MaxLength = 100 };
    private readonly IpucluMetinKutusu _txtAcenteTelefon = new() { MaxLength = 30, Ipucu = "İsteğe bağlı" };
    private List<AcenteSatiri> _acenteler = [];
    private int? _duzenlenenAcenteId;

    // Tarifeler
    private readonly AyarListesiKarti _tarifeListesi = new() { Baslik = "Tarifeler", SayiYazisi = n => $"{n} tarife satırı" };

    /// <summary>Onay bekleyen kayıt başvurusu + şifre talebi sayısı değişince (üst çubuktaki zil için).</summary>
    public event Action<int>? BekleyenSayisiDegisti;

    public AyarlarSayfasi(ServisKurulumu servisler, Kullanici kullanici)
    {
        _servisler = servisler;
        _kullanici = kullanici;
        Padding = new Padding(S(16), S(16), 0, 0);

        _kullaniciDetayi = new KullaniciDetayKarti(servisler, kullanici);
        _tuccarCercevesi = KullaniciFormunuKur();
        TuccarFormunuKur();
        AcenteFormunuKur();
        ListeleriKur();

        // Dock sırası: önce Fill, sonra üstten alta doğru ters sırayla
        var icerik = new Panel { Dock = DockStyle.Fill };
        Controls.Add(icerik);
        Control kullanicilarAlani = IkiSutunluAlan(_kullaniciListesi, _kullaniciDetayi, _kullaniciFormu);
        Control tuccarlarAlani = IkiSutunluAlan(_tuccarListesi, _tuccarFormu);
        Control acentelerAlani = IkiSutunluAlan(_acenteListesi, _acenteFormu);
        Control tarifelerAlani = TarifeAlani();
        icerik.Controls.AddRange([kullanicilarAlani, tuccarlarAlani, acentelerAlani, tarifelerAlani]);

        HataEtiketiniKur();
        _sekmeAlani.Dock = DockStyle.Top;
        _sekmeAlani.Height = S(46);
        Controls.Add(_sekmeAlani);
        SekmeEkle("Kullanıcılar", kullanicilarAlani);
        SekmeEkle("Tüccarlar", tuccarlarAlani);
        SekmeEkle("Acenteler", acentelerAlani);
        SekmeEkle("Tarifeler", tarifelerAlani);
#if DEBUG
        OrnekVeriDugmesiniEkle();
#endif

        _kullaniciListesi.SecimDegisti += (s, e) => KullaniciDetayiniGoster();
        _kullaniciDetayi.IslemYapildi += id => KullanicilariYenile(id);
        _kullaniciDetayi.YeniKullaniciIstendi += (s, e) => KullaniciFormunuAc();
        _tuccarListesi.SecimDegisti += (s, e) => TuccarFormunuDoldur(_tuccarListesi.SeciliId);
        _acenteListesi.SecimDegisti += (s, e) => AcenteFormunuDoldur(_acenteListesi.SeciliId);

        SekmeSec(0);
    }

    /// <summary>Bütün sekmelerin bilgilerini yeniden okur.</summary>
    public void Yenile()
    {
        Dene(() =>
        {
            KullanicilariOku(_kullaniciListesi.SeciliId);
            TuccarlariYenile(_tuccarListesi.SeciliId);
            AcenteleriYenile(_acenteListesi.SeciliId);
            _tarifeListesi.Goster(_servisler.YonetimServisi.TarifeleriGetir(_kullanici)
                .Select(t => new TarifeGridSatiri(t)).ToList(), null, "Tarife yok");
        });
    }

    /// <summary>Kullanıcılar sekmesini açar (zile basılınca); bekleyenler listenin en üstündedir.</summary>
    public void KullanicilarSekmesiniAc()
    {
        SekmeSec(0);
        KullanicilariYenile(_kullanicilar.FirstOrDefault(k => k.OnayBekliyorMu)?.Id);
    }

    // Ekran ölçeğine (DPI) göre piksel değeri
    private int S(int deger) => (int)Math.Round(deger * DeviceDpi / 96f);

    // ---------- Kurulum ----------

    private void ListeleriKur()
    {
        var durum = _kullaniciListesi.SutunEkle(nameof(KullaniciGridSatiri.Durum), "Durum", 110, ornekMetin: "Onay bekliyor");
        _kullaniciListesi.EtiketSutunu(durum, satir =>
        {
            KullaniciSatiri k = ((KullaniciGridSatiri)satir).K;
            return HesapGorunumu.DurumBilgisi(k.Durum, k.SifreTalebiZamani != null);
        });
        _kullaniciListesi.SutunEkle(nameof(KullaniciGridSatiri.AdSoyad), "Ad soyad", 150, enAz: 120);
        _kullaniciListesi.SutunEkle(nameof(KullaniciGridSatiri.KullaniciAdi), "Kullanıcı adı", 110, enAz: 100, gizlenmeSirasi: 2);
        _kullaniciListesi.SutunEkle(nameof(KullaniciGridSatiri.Rol), "Rol", 110, ornekMetin: "Saha sorumlusu", gizlenmeSirasi: 3);
        _kullaniciListesi.SutunEkle(nameof(KullaniciGridSatiri.Bilgi), "Bilgi", 190, enAz: 140, gizlenmeSirasi: 1);

        _tuccarListesi.SutunEkle(nameof(TuccarGridSatiri.AdSoyad), "Ad soyad / firma", 170, enAz: 130);
        _tuccarListesi.SutunEkle(nameof(TuccarGridSatiri.VergiNo), "Vergi / Kimlik No", 130, ornekMetin: "00000000000");
        _tuccarListesi.SutunEkle(nameof(TuccarGridSatiri.Telefon), "Telefon", 110, enAz: 100, gizlenmeSirasi: 1);
        _tuccarListesi.SutunEkle(nameof(TuccarGridSatiri.Arac), "Araç", 50, sagaYasli: true, gizlenmeSirasi: 2);
        _tuccarListesi.SutunEkle(nameof(TuccarGridSatiri.Hesap), "Hesap", 55, sagaYasli: true, gizlenmeSirasi: 3);

        _acenteListesi.SutunEkle(nameof(AcenteGridSatiri.Ad), "Acente", 200, enAz: 140);
        _acenteListesi.SutunEkle(nameof(AcenteGridSatiri.Telefon), "Telefon", 120, enAz: 100, gizlenmeSirasi: 1);
        _acenteListesi.SutunEkle(nameof(AcenteGridSatiri.Gemi), "Gemi", 55, sagaYasli: true, gizlenmeSirasi: 2);

        _tarifeListesi.SutunEkle(nameof(TarifeGridSatiri.Tur), "Ücret türü", 100, ornekMetin: "Boşaltma");
        _tarifeListesi.SutunEkle(nameof(TarifeGridSatiri.Agirlik), "Ağırlık", 130, ornekMetin: "0,00 – 00,00 ton");
        _tarifeListesi.SutunEkle(nameof(TarifeGridSatiri.Gun), "Gün aralığı", 130, ornekMetin: "000. gün ve sonrası", gizlenmeSirasi: 2);
        _tarifeListesi.SutunEkle(nameof(TarifeGridSatiri.Fiyat), "Birim fiyat", 120, sagaYasli: true, ornekMetin: "00,00 USD / gün");
        _tarifeListesi.SutunEkle(nameof(TarifeGridSatiri.Gecerlilik), "Geçerlilik başlangıcı", 120, ornekMetin: "00.00.0000",
            gizlenmeSirasi: 1);
    }

    // Yeni kullanıcı formu; Tüccar rolü seçilince tüccar listesi açılır
    private GirisCercevesi KullaniciFormunuKur()
    {
        _kullaniciFormu.Baslik = "Yeni kullanıcı";
        _kullaniciFormu.Aciklama = "Şifreyi program üretir ve size bir kez gösterir. Kullanıcı ilk girişte kendi şifresini belirler.";
        _kullaniciFormu.KaydetYazisi = "Ekle";
        _kullaniciFormu.IkinciDugmeYazisi = "Vazgeç";
        _kullaniciFormu.AlanEkle("Ad soyad", _txtKullaniciAd);
        _kullaniciFormu.AlanEkle("Kullanıcı adı", _txtKullaniciAdi);
        _kullaniciFormu.AlanEkle("Rol", _cmbRol);
        GirisCercevesi tuccarCercevesi = _kullaniciFormu.AlanEkle("Bağlı olduğu tüccar", _cmbTuccar);
        _kullaniciFormu.Visible = false;

        foreach (KullaniciRolu rol in Enum.GetValues<KullaniciRolu>())
        {
            _cmbRol.Items.Add(new Secenek((int)rol, HesapGorunumu.RolAdi(rol)));
        }
        _cmbRol.SelectedIndexChanged += (s, e) =>
            _kullaniciFormu.AlanGorunur(tuccarCercevesi, (_cmbRol.SelectedItem as Secenek)?.Id == (int)KullaniciRolu.Tuccar);

        _kullaniciFormu.KaydetIstendi += (s, e) => KullaniciEkle();
        _kullaniciFormu.IkinciDugmeIstendi += (s, e) => KullaniciFormunuKapat(null);
        return tuccarCercevesi;
    }

    private void TuccarFormunuKur()
    {
        _tuccarFormu.AlanEkle("Ad soyad / firma adı", _txtTuccarAd);
        _tuccarFormu.AlanEkle("Telefon", _txtTuccarTelefon);
        _tuccarFormu.AlanEkle("Vergi / Kimlik No", _txtTuccarVergi);
        _tuccarFormu.KaydetIstendi += (s, e) => TuccarKaydet();
        _tuccarFormu.SilIstendi += (s, e) => TuccarSil();
        _tuccarFormu.IkinciDugmeIstendi += (s, e) =>
        {
            // Düzenlerken "+ Yeni", yeni kayıtta "Vazgeç" (seçili tüccara döner)
            if (_duzenlenenTuccarId == null)
            {
                TuccarFormunuDoldur(_tuccarListesi.SeciliId);
            }
            else
            {
                TuccarFormunuDoldur(null);
            }
        };
    }

    private void AcenteFormunuKur()
    {
        _acenteFormu.AlanEkle("Acente adı", _txtAcenteAd);
        _acenteFormu.AlanEkle("Telefon", _txtAcenteTelefon);
        _acenteFormu.KaydetIstendi += (s, e) => AcenteKaydet();
        _acenteFormu.SilIstendi += (s, e) => AcenteSil();
        _acenteFormu.IkinciDugmeIstendi += (s, e) =>
        {
            if (_duzenlenenAcenteId == null)
            {
                AcenteFormunuDoldur(_acenteListesi.SeciliId);
            }
            else
            {
                AcenteFormunuDoldur(null);
            }
        };
    }

    // Diğer sayfalardaki gibi: liste %67, sağdaki kart %33. Sağ hücrede birden fazla kart olabilir (biri görünür).
    private TableLayoutPanel IkiSutunluAlan(YuvarlakPanel liste, params YuvarlakPanel[] kartlar)
    {
        var alan = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Visible = false };
        alan.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 200f / 3));
        alan.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / 3));
        alan.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        liste.Dock = DockStyle.Fill;
        liste.KoseYaricapi = S(16);
        liste.Margin = new Padding(0, 0, S(16), S(16));
        alan.Controls.Add(liste, 0, 0);

        var sag = new Panel { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 0, S(16)) };
        foreach (YuvarlakPanel kart in kartlar)
        {
            kart.Dock = DockStyle.Fill;
            kart.KoseYaricapi = S(16);
            sag.Controls.Add(kart);
        }
        alan.Controls.Add(sag, 1, 0);
        return alan;
    }

    // Tarifeler: tablo tam genişlikte, altında "sadece okunur" notu
    private Panel TarifeAlani()
    {
        var alan = new Panel { Dock = DockStyle.Fill, Visible = false, Padding = new Padding(0, 0, S(16), S(16)) };
        _tarifeListesi.Dock = DockStyle.Fill;
        _tarifeListesi.KoseYaricapi = S(16);
        alan.Controls.Add(_tarifeListesi);

        var not = new MesajKutusu
        {
            Tur = MesajTuru.Bilgi,
            BackColor = Tema.Zemin,
            Text = "Tarifeler bu ekranda sadece okunur. Bütün fiyatlar örnektir (gerçek liman fiyatı değildir). " +
                   "Ağırlık aralığı: alt sınır hariç, üst sınır dahil."
        };
        var notAlani = new Panel { Dock = DockStyle.Bottom, Padding = new Padding(0, S(12), 0, 0) };
        not.Dock = DockStyle.Fill;
        notAlani.Controls.Add(not);
        alan.Controls.Add(notAlani);
        // Yükseklik dıştaki alan boyut değiştirince hesaplanır; notun kendi Resize'ında değişirse
        // yerleşim kayar ve not tablonun arkasında kalır
        alan.Resize += (s, e) =>
            notAlani.Height = not.GerekenYukseklik(Math.Max(S(200), alan.ClientSize.Width - alan.Padding.Horizontal)) + S(12);
        return alan;
    }

    private void HataEtiketiniKur()
    {
        _lblHata.Dock = DockStyle.Fill;
        _hataAlani.Dock = DockStyle.Top;
        _hataAlani.Padding = new Padding(0, 0, S(16), S(12));
        _hataAlani.Visible = false;
        _hataAlani.Controls.Add(_lblHata);
        Controls.Add(_hataAlani);
    }

    private void SekmeEkle(string metin, Control alan)
    {
        int sira = _sekmeler.Count;
        var sekme = new YuvarlakButon
        {
            Text = metin,
            Font = new Font("Segoe UI Semibold", 10f),
            KoseYaricapi = S(16)
        };
        sekme.SetBounds(sira * S(150), 0, S(140), S(34));
        sekme.Click += (s, e) => SekmeSec(sira);
        _sekmeAlani.Controls.Add(sekme);
        _sekmeler.Add((sekme, alan));
    }

#if DEBUG
    // SADECE Debug: sunum için boş veritabanına örnek veri yükleyen düğme (Release/setup sürümünde bu kod hiç yoktur)
    private void OrnekVeriDugmesiniEkle()
    {
        var dugme = new YuvarlakButon
        {
            Text = "Örnek verileri yükle",
            Font = new Font("Segoe UI Semibold", 10f),
            KoseYaricapi = S(16),
            Renk1 = Tema.IcZemin,
            Renk2 = Tema.IcZemin,
            ForeColor = Tema.YaziSoluk
        };
        dugme.SetBounds(_sekmeler.Count * S(150) + S(24), 0, S(190), S(34));
        dugme.Click += (s, e) => OrnekVerileriYukle(dugme);
        _sekmeAlani.Controls.Add(dugme);
    }

    private void OrnekVerileriYukle(Control dugme)
    {
        Dene(() =>
        {
            string? engel = _servisler.OrnekVeriServisi.YuklemeEngeli(_kullanici);
            if (engel != null)
            {
                throw new InvalidOperationException(engel);
            }

            if (MessageBox.Show(FindForm(), "Sunum için örnek veriler eklenecek. Bu işlem geri alınmaz. Devam edilsin mi?",
                    "Marsa", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
            {
                return;
            }

            OrnekVeriSonucu sonuc;
            Cursor = Cursors.WaitCursor;
            try
            {
                sonuc = _servisler.OrnekVeriServisi.Yukle(_kullanici);
            }
            finally
            {
                Cursor = Cursors.Default;
            }

            dugme.Visible = false;
            Yenile();
            using var pencere = new OrnekVeriSonucPenceresi(sonuc);
            pencere.ShowDialog(FindForm());
        });
    }
#endif

    private void SekmeSec(int secilen)
    {
        for (int i = 0; i < _sekmeler.Count; i++)
        {
            var (sekme, alan) = _sekmeler[i];
            bool secili = i == secilen;
            sekme.Renk1 = secili ? Tema.SeciliZemin : Tema.PanelZemini;
            sekme.Renk2 = sekme.Renk1;
            sekme.ForeColor = secili ? Tema.YaziAna : Tema.YaziSoluk;
            sekme.Invalidate();
            alan.Visible = secili;
        }
    }

    // ---------- Kullanıcılar ----------

    private void KullanicilariYenile(int? secilecekId) => Dene(() => KullanicilariOku(secilecekId));

    private void KullanicilariOku(int? secilecekId)
    {
        _kullanicilar = _servisler.YonetimServisi.KullanicilariGetir(_kullanici);
        int bekleyen = _kullanicilar.Count(k => k.OnayBekliyorMu);
        _kullaniciListesi.Vurgu = bekleyen > 0 ? $"{bekleyen} onay bekliyor" : "";
        _kullaniciListesi.Goster(_kullanicilar.Select(k => new KullaniciGridSatiri(k)).ToList(),
            secilecekId, "Kullanıcı yok");
        BekleyenSayisiDegisti?.Invoke(bekleyen);
    }

    private void KullaniciDetayiniGoster()
    {
        _kullaniciDetayi.Goster(_kullanicilar.FirstOrDefault(k => k.Id == _kullaniciListesi.SeciliId));
    }

    private void KullaniciFormunuAc()
    {
        Dene(() =>
        {
            _txtKullaniciAd.Clear();
            _txtKullaniciAdi.Clear();
            _cmbRol.SelectedIndex = -1;
            _cmbTuccar.Items.Clear();
            _cmbTuccar.Items.AddRange(_servisler.TanimServisi.Tuccarlar()
                .Select(t => (object)new Secenek(t.Id, t.VergiKimlikNo == null ? t.AdSoyad : $"{t.AdSoyad} ({t.VergiKimlikNo})"))
                .ToArray());
            _kullaniciFormu.AlanGorunur(_tuccarCercevesi, false);
            _kullaniciFormu.MesajGoster(null);
            _kullaniciDetayi.Visible = false;
            _kullaniciFormu.Visible = true;
            _kullaniciFormu.BasaDon();
        });
    }

    private void KullaniciFormunuKapat(int? secilecekId)
    {
        _kullaniciFormu.Visible = false;
        _kullaniciDetayi.Visible = true;
        if (secilecekId != null)
        {
            KullanicilariYenile(secilecekId);
        }
    }

    private void KullaniciEkle()
    {
        try
        {
            var rol = (KullaniciRolu)((_cmbRol.SelectedItem as Secenek)?.Id ?? 0);
            int? tuccarId = rol == KullaniciRolu.Tuccar ? (_cmbTuccar.SelectedItem as Secenek)?.Id : null;
            YeniKullaniciSonucu sonuc = _servisler.KullaniciServisi.Ekle(_kullanici, _txtKullaniciAd.Text,
                _txtKullaniciAdi.Text, rol, tuccarId);

            KullaniciFormunuKapat(sonuc.Kullanici.Id);
            using var pencere = new GeciciSifrePenceresi(
                $"{sonuc.Kullanici.AdSoyad}  ·  kullanıcı adı: {sonuc.Kullanici.KullaniciAdi}", sonuc.GeciciSifre);
            pencere.ShowDialog(FindForm());
        }
        catch (Exception ex)
        {
            _kullaniciFormu.MesajGoster(ex.Message);
        }
    }

    // "Bilgi" sütunu: müdürün dikkat etmesi gereken kısa not
    private static string BilgiYazisi(KullaniciSatiri k)
    {
        if (k.Durum == HesapDurumu.OnayBekliyor)
        {
            if (k.TuccarinDigerHesapSayisi > 0)
            {
                return $"Bu tüccarın zaten {k.TuccarinDigerHesapSayisi} hesabı var";
            }
            return k.TuccarAracSayisi > 0 ? $"Mevcut tüccar kaydı ({k.TuccarAracSayisi} araç)" : "Yeni tüccar kaydı";
        }
        if (k.SifreTalebiZamani != null)
        {
            return "Şifre talebi: " + UcretGorunumu.Tarih(k.SifreTalebiZamani.Value);
        }
        if (k.SifreDegistirmeli)
        {
            return "Geçici şifre (henüz değiştirmedi)";
        }
        return k.TuccarAdi ?? "";
    }

    // ---------- Tüccarlar ----------

    private void TuccarlariYenile(int? secilecekId)
    {
        _tuccarlar = _servisler.YonetimServisi.TuccarlariGetir(_kullanici);
        _tuccarListesi.Goster(_tuccarlar.Select(t => new TuccarGridSatiri(t)).ToList(), secilecekId,
            "Henüz tüccar yok");
    }

    // Seçili tüccar düzenleme için forma gelir; id null ise form yeni kayıt için boşalır
    private void TuccarFormunuDoldur(int? id)
    {
        TuccarSatiri? t = _tuccarlar.FirstOrDefault(x => x.Id == id);
        _duzenlenenTuccarId = t?.Id;
        _tuccarFormu.Baslik = t == null ? "Yeni tüccar" : "Tüccarı düzenle";
        _tuccarFormu.Aciklama = t == null
            ? "Vergi / Kimlik No isteğe bağlıdır; yazılırsa başka tüccarda olmamalıdır."
            : $"{t.AracSayisi} araç · {t.HesapSayisi} hesap";
        _tuccarFormu.IkinciDugmeYazisi = t == null ? "Vazgeç" : "+ Yeni";
        _tuccarFormu.KaydetYazisi = t == null ? "Ekle" : "Kaydet";
        _tuccarFormu.SilGorunur = t != null && YetkiKontrolu.TanimSilebilir(_kullanici.Rol);
        _txtTuccarAd.Text = t?.AdSoyad ?? "";
        _txtTuccarTelefon.Text = t?.Telefon ?? "";
        _txtTuccarVergi.Text = t?.VergiKimlikNo ?? "";
        _tuccarFormu.MesajGoster(null);
        if (t == null)
        {
            _tuccarFormu.BasaDon();
        }
    }

    private void TuccarKaydet()
    {
        try
        {
            int id;
            if (_duzenlenenTuccarId == null)
            {
                id = _servisler.TanimServisi.TuccarEkle(_kullanici, _txtTuccarAd.Text, _txtTuccarTelefon.Text, _txtTuccarVergi.Text).Id;
            }
            else
            {
                id = _duzenlenenTuccarId.Value;
                _servisler.TanimServisi.TuccarDuzelt(_kullanici, id, _txtTuccarAd.Text, _txtTuccarTelefon.Text, _txtTuccarVergi.Text);
            }
            TuccarlariYenile(id);
            _tuccarFormu.MesajGoster("Kaydedildi.", MesajTuru.Basari);
        }
        catch (Exception ex)
        {
            _tuccarFormu.MesajGoster(ex.Message);
        }
    }

    // Seçili tüccarı siler: önce onay sorulur; bağlı kaydı varsa servis anlaşılır mesajla durdurur
    private void TuccarSil()
    {
        TuccarSatiri? t = _tuccarlar.FirstOrDefault(x => x.Id == _duzenlenenTuccarId);
        if (t == null)
        {
            return;
        }
        try
        {
            if (!EminMisiniz($"\"{t.AdSoyad}\" tüccarı silinsin mi?"))
            {
                return;
            }
            _servisler.TanimServisi.TuccarSil(_kullanici, t.Id);
            TuccarlariYenile(null);
            TuccarFormunuDoldur(_tuccarListesi.SeciliId);
            _tuccarFormu.MesajGoster($"\"{t.AdSoyad}\" silindi.", MesajTuru.Basari);
        }
        catch (Exception ex)
        {
            _tuccarFormu.MesajGoster(ex.Message);
        }
    }

    // ---------- Acenteler ----------

    private void AcenteleriYenile(int? secilecekId)
    {
        _acenteler = _servisler.YonetimServisi.AcenteleriGetir(_kullanici);
        _acenteListesi.Goster(_acenteler.Select(a => new AcenteGridSatiri(a)).ToList(), secilecekId,
            "Henüz acente yok");
    }

    private void AcenteFormunuDoldur(int? id)
    {
        AcenteSatiri? a = _acenteler.FirstOrDefault(x => x.Id == id);
        _duzenlenenAcenteId = a?.Id;
        _acenteFormu.Baslik = a == null ? "Yeni acente" : "Acenteyi düzenle";
        _acenteFormu.Aciklama = a == null ? "" : $"{a.GemiSayisi} gemi";
        _acenteFormu.IkinciDugmeYazisi = a == null ? "Vazgeç" : "+ Yeni";
        _acenteFormu.KaydetYazisi = a == null ? "Ekle" : "Kaydet";
        _acenteFormu.SilGorunur = a != null && YetkiKontrolu.TanimSilebilir(_kullanici.Rol);
        _txtAcenteAd.Text = a?.Ad ?? "";
        _txtAcenteTelefon.Text = a?.Telefon ?? "";
        _acenteFormu.MesajGoster(null);
        if (a == null)
        {
            _acenteFormu.BasaDon();
        }
    }

    private void AcenteKaydet()
    {
        try
        {
            int id;
            if (_duzenlenenAcenteId == null)
            {
                id = _servisler.TanimServisi.AcenteEkle(_kullanici, _txtAcenteAd.Text, _txtAcenteTelefon.Text).Id;
            }
            else
            {
                id = _duzenlenenAcenteId.Value;
                _servisler.TanimServisi.AcenteDuzelt(_kullanici, id, _txtAcenteAd.Text, _txtAcenteTelefon.Text);
            }
            AcenteleriYenile(id);
            _acenteFormu.MesajGoster("Kaydedildi.", MesajTuru.Basari);
        }
        catch (Exception ex)
        {
            _acenteFormu.MesajGoster(ex.Message);
        }
    }

    private void AcenteSil()
    {
        AcenteSatiri? a = _acenteler.FirstOrDefault(x => x.Id == _duzenlenenAcenteId);
        if (a == null)
        {
            return;
        }
        try
        {
            if (!EminMisiniz($"\"{a.Ad}\" acentesi silinsin mi?"))
            {
                return;
            }
            _servisler.TanimServisi.AcenteSil(_kullanici, a.Id);
            AcenteleriYenile(null);
            AcenteFormunuDoldur(_acenteListesi.SeciliId);
            _acenteFormu.MesajGoster($"\"{a.Ad}\" silindi.", MesajTuru.Basari);
        }
        catch (Exception ex)
        {
            _acenteFormu.MesajGoster(ex.Message);
        }
    }

    // Silmeden önce onay: varsayılan düğme "Hayır" (yanlışlıkla Enter'a basılırsa silinmez)
    private bool EminMisiniz(string soru) =>
        MessageBox.Show(FindForm(), soru + "\nEmin misiniz? Bu işlem geri alınamaz.", "Marsa", MessageBoxButtons.YesNo,
            MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) == DialogResult.Yes;

    // ---------- Tarife yazıları ----------

    private static string Sayi(decimal sayi) => sayi.ToString("0.##", Turkce);

    // Ağırlık aralığı: alt sınır hariç, üst sınır dahil (Max boşsa "ve üzeri")
    private static string AgirlikAraligi(decimal? min, decimal? max) => (min, max) switch
    {
        (null or 0, null) => "Tümü",
        (_, null) => $"{Sayi(min!.Value)} ton üzeri",
        (null or 0, _) => $"{Sayi(max.Value)} tona kadar",
        _ => $"{Sayi(min!.Value)} – {Sayi(max.Value)} ton"
    };

    private static string GunAraligi(int? baslangic, int? bitis) => (baslangic, bitis) switch
    {
        (null, null) => "—",
        (_, null) => $"{baslangic}. gün ve sonrası",
        (null, _) => $"{bitis}. güne kadar",
        _ => $"{baslangic}. – {bitis}. gün"
    };

    // ---------- Hata ----------

    // Hata olursa uygulama kapanmaz, mesaj sekmelerin altında görünür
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
