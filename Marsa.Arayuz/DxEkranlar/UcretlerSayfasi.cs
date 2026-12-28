using Marsa.Arayuz.Kontroller;
using Marsa.IsMantigi;
using Marsa.IsMantigi.Guvenlik;
using Marsa.IsMantigi.Servisler;
using Marsa.VeriErisim.Enumlar;
using Marsa.VeriErisim.Varliklar;

namespace Marsa.Arayuz.DxEkranlar;

/// <summary>
/// "Ücretler" sayfası: "Ödeme talepleri" ve "Makbuzlar" sekmeleri, arama ve süzgeçler.
/// Servis, rolün görebildiği her şeyi verir; süzgeçler ekranda (bellekte) uygulanır.
/// </summary>
public class UcretlerSayfasi : Panel
{
    private static readonly string[] Durumlar = ["Tümü", "Bekliyor", "Ödendi", "İptal edildi"];
    private static readonly string[] Turler = ["Tümü", "Araç", "Gemi"];
    private static readonly string[] Tarihler = ["Tümü", "Bugün", "Son 7 gün", "Bu ay"];

    // Süzgeç satırında "Durum" kutusunun payı (yüzde)
    private const float DurumSutunuYuzdesi = 22;

    private readonly ServisKurulumu _servisler;
    private readonly Kullanici _kullanici;
    private readonly bool _makbuzlariGorur;

    private readonly Panel _sekmeAlani = new();
    private readonly YuvarlakButon _sekmeTalepler = new();
    private readonly YuvarlakButon _sekmeMakbuzlar = new();
    private readonly TableLayoutPanel _suzgecAlani = new();
    private readonly IpucluMetinKutusu _txtArama = new();
    private readonly AcilirListe _cmbDurum = new();
    private readonly AcilirListe _cmbTur = new();
    private readonly AcilirListe _cmbTarih = new();
    private readonly MesajKutusu _lblHata = new() { Tur = MesajTuru.Hata, BackColor = Tema.Zemin };
    private readonly Panel _hataAlani = new();

    private readonly TableLayoutPanel _talepAlani = new();
    private readonly TableLayoutPanel _makbuzAlani = new();
    private readonly TalepListesiKarti _talepListesi = new();
    private readonly TalepDetayKarti _talepDetayi;
    private readonly MakbuzListesiKarti _makbuzListesi = new();
    private readonly MakbuzOzetKarti _makbuzOzeti = new();

    private List<TalepSatiri> _talepler = [];
    private List<MakbuzSatiri> _makbuzlar = [];
    private bool _makbuzSekmesi;

    public UcretlerSayfasi(ServisKurulumu servisler, Kullanici kullanici)
    {
        _servisler = servisler;
        _kullanici = kullanici;
        _makbuzlariGorur = YetkiKontrolu.MakbuzlariGorebilir(kullanici.Rol);

        // Sayfa kaymaz: her şey pencereye sığar, sadece listeler ve sağdaki kart kendi içinde kayar
        Padding = new Padding(S(16), S(16), 0, 0);

        _talepDetayi = new TalepDetayKarti(servisler, kullanici);

        // Dock sırası: önce Fill, sonra üstten alta doğru ters sırayla
        IcerikAlanlariniKur();
        HataEtiketiniKur();
        SuzgecleriKur();
        SekmeleriKur();

        _talepListesi.SecimDegisti += (s, e) => TalepDetayiniYenile();
        _talepDetayi.IslemYapildi += IslemSonrasi;
        _talepDetayi.MakbuzIstendi += MakbuzuOnizle;
        _makbuzListesi.SecimDegisti += (s, e) => _makbuzOzeti.Goster(_makbuzListesi.SeciliMakbuz);
        _makbuzListesi.OnizlemeIstendi += MakbuzuOnizle;
        _makbuzOzeti.OnizlemeIstendi += MakbuzuOnizle;

        SekmeSec(makbuzSekmesi: false);
    }

    /// <summary>Sayfadaki bütün bilgileri yeniden okur. Numara verilirse o talep seçilir.</summary>
    public void Yenile(int? secilecekTalepId = null)
    {
        Dene(() =>
        {
            _talepler = _servisler.TahsilatServisi.TalepleriGetir(_kullanici);
            _makbuzlar = _makbuzlariGorur ? _servisler.TahsilatServisi.MakbuzlariGetir(_kullanici) : [];
            SuzgecleriUygula(secilecekTalepId);
        });
    }

    // Ekran ölçeğine (DPI) göre piksel değeri
    private int S(int deger) => (int)Math.Round(deger * DeviceDpi / 96f);

    // ---------- Kurulum ----------

    private void IcerikAlanlariniKur()
    {
        var icerik = new Panel { Dock = DockStyle.Fill };
        Controls.Add(icerik);

        IkiSutunluAlan(_talepAlani, _talepListesi, _talepDetayi);
        IkiSutunluAlan(_makbuzAlani, _makbuzListesi, _makbuzOzeti);
        icerik.Controls.Add(_talepAlani);
        icerik.Controls.Add(_makbuzAlani);
    }

    // Gemiler sayfasındaki gibi: liste %67, sağdaki kart %33
    private void IkiSutunluAlan(TableLayoutPanel alan, YuvarlakPanel liste, YuvarlakPanel kart)
    {
        alan.Dock = DockStyle.Fill;
        alan.ColumnCount = 2;
        alan.RowCount = 1;
        alan.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 200f / 3));
        alan.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / 3));
        alan.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        liste.Dock = DockStyle.Fill;
        liste.KoseYaricapi = S(16);
        liste.Margin = new Padding(0, 0, S(16), S(16));
        alan.Controls.Add(liste, 0, 0);

        kart.Dock = DockStyle.Fill;
        kart.KoseYaricapi = S(16);
        kart.Margin = new Padding(0, 0, 0, S(16));
        alan.Controls.Add(kart, 1, 0);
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

    // Arama kutusu (geniş) ve üç açılır liste
    private void SuzgecleriKur()
    {
        _suzgecAlani.Dock = DockStyle.Top;
        _suzgecAlani.Height = S(54);
        _suzgecAlani.ColumnCount = 4;
        _suzgecAlani.RowCount = 1;
        // Oranla paylaşılır: pencere daralınca arama kutusu da listeler de birlikte daralır, arama ezilmez
        _suzgecAlani.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 43));
        _suzgecAlani.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, DurumSutunuYuzdesi));
        _suzgecAlani.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 16));
        _suzgecAlani.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 19));
        _suzgecAlani.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        Controls.Add(_suzgecAlani);

        // Hazır PlaceholderText koyu zeminde çok soluk kaldığı için ipucu kendi rengimizle çizilir
        _txtArama.Ipucu = "Ara: talep no, makbuz no, şasi no, gemi, tüccar veya acente";
        _txtArama.IpucuRengi = Tema.YaziSoluk;
        _txtArama.TextChanged += (s, e) => SuzgecleriUygula(null);
        _suzgecAlani.Controls.Add(Cerceve(_txtArama), 0, 0);

        ListeHazirla(_cmbDurum, "Durum", Durumlar, 1, 1);
        ListeHazirla(_cmbTur, "Tür", Turler, 0, 2);
        ListeHazirla(_cmbTarih, "Tarih", Tarihler, 0, 3);
    }

    private void ListeHazirla(AcilirListe liste, string baslik, string[] secenekler, int varsayilan, int sutun)
    {
        // "Durum: Bekliyor" gibi görünsün diye başlık her seçeneğin önüne yazılır
        liste.Items.AddRange(secenekler.Select(s => (object)$"{baslik}: {s}").ToArray());
        liste.SelectedIndex = varsayilan;
        liste.SelectedIndexChanged += (s, e) => SuzgecleriUygula(null);
        _suzgecAlani.Controls.Add(Cerceve(liste), sutun, 0);
    }

    private GirisCercevesi Cerceve(Control icKontrol) => new(icKontrol)
    {
        Dock = DockStyle.Fill,
        KoseYaricapi = S(10),
        Margin = new Padding(0, S(4), S(16), S(12))
    };

    private void SekmeleriKur()
    {
        _sekmeAlani.Dock = DockStyle.Top;
        _sekmeAlani.Height = S(46);
        Controls.Add(_sekmeAlani);

        SekmeHazirla(_sekmeTalepler, "Ödeme talepleri", 0, () => SekmeSec(makbuzSekmesi: false));

        // Saha sorumlusu makbuz görmez (K1): sekme hiç eklenmez
        if (_makbuzlariGorur)
        {
            SekmeHazirla(_sekmeMakbuzlar, "Makbuzlar", S(168), () => SekmeSec(makbuzSekmesi: true));
        }
    }

    private void SekmeHazirla(YuvarlakButon sekme, string metin, int x, Action secildi)
    {
        sekme.Text = metin;
        sekme.Font = new Font("Segoe UI Semibold", 10f);
        sekme.KoseYaricapi = S(16);
        sekme.SetBounds(x, 0, S(156), S(34));
        sekme.Click += (s, e) => secildi();
        _sekmeAlani.Controls.Add(sekme);
    }

    // ---------- Sekme ve süzgeçler ----------

    private void SekmeSec(bool makbuzSekmesi)
    {
        _makbuzSekmesi = makbuzSekmesi;
        SekmeBoya(_sekmeTalepler, !makbuzSekmesi);
        SekmeBoya(_sekmeMakbuzlar, makbuzSekmesi);

        _talepAlani.Visible = !makbuzSekmesi;
        _makbuzAlani.Visible = makbuzSekmesi;

        // Makbuzların hepsi ödenmiş olduğu için durum süzgeci makbuz sekmesinde gizlenir.
        // Sütunlar yüzdelik (Percent) olduğu için burada piksel değil yüzde verilir (SuzgecleriKur'daki 22 ile aynı);
        // eskiden S(190) yazılıyordu: "yüzde 190" sayılıp Tür ve Tarih kutularını "T..." olacak kadar daraltıyordu.
        _suzgecAlani.ColumnStyles[1].Width = makbuzSekmesi ? 0 : DurumSutunuYuzdesi;
        _cmbDurum.Parent!.Visible = !makbuzSekmesi;
    }

    private static void SekmeBoya(YuvarlakButon sekme, bool secili)
    {
        sekme.Renk1 = secili ? Tema.AktifMavi : Tema.PanelZemini;
        sekme.Renk2 = secili ? Tema.AktifTurkuaz : Tema.PanelZemini;
        sekme.ForeColor = secili ? Tema.YaziAna : Tema.YaziSoluk;
        sekme.Invalidate();
    }

    private void SuzgecleriUygula(int? secilecekTalepId)
    {
        string aranan = _txtArama.Text.Trim();
        int? seciliTalep = secilecekTalepId ?? _talepListesi.SeciliTalepId;

        List<TalepSatiri> talepler = _talepler
            .Where(t => DurumUyuyor(t) && TurUyuyor(t.Tur) && TarihUyuyor(t.DuzenlemeTarihi))
            .Where(t => aranan.Length == 0
                     || UcretGorunumu.IcindeGeciyor(t.TalepNo, aranan)
                     || UcretGorunumu.IcindeGeciyor(t.Konu, aranan)
                     || UcretGorunumu.IcindeGeciyor(t.Odeyen, aranan))
            .ToList();
        _talepListesi.Goster(talepler, seciliTalep, hicTalepYok: _talepler.Count == 0);

        List<MakbuzSatiri> makbuzlar = _makbuzlar
            .Where(m => TurUyuyor(m.Tur) && TarihUyuyor(m.OdemeTarihi))
            .Where(m => aranan.Length == 0
                     || UcretGorunumu.IcindeGeciyor(m.MakbuzNo, aranan)
                     || UcretGorunumu.IcindeGeciyor(m.TalepNo, aranan)
                     || UcretGorunumu.IcindeGeciyor(m.Konu, aranan)
                     || UcretGorunumu.IcindeGeciyor(m.Odeyen, aranan))
            .ToList();
        _makbuzListesi.Goster(makbuzlar, _makbuzListesi.SeciliMakbuz?.Id, hicMakbuzYok: _makbuzlar.Count == 0);
    }

    private bool DurumUyuyor(TalepSatiri talep) => _cmbDurum.SelectedIndex switch
    {
        1 => talep.Durum == OdemeTalebiDurumu.Bekliyor,
        2 => talep.Durum == OdemeTalebiDurumu.Odendi,
        3 => talep.Durum == OdemeTalebiDurumu.IptalEdildi,
        _ => true
    };

    private bool TurUyuyor(TalepTuru tur) => _cmbTur.SelectedIndex switch
    {
        1 => tur == TalepTuru.Arac,
        2 => tur == TalepTuru.Gemi,
        _ => true
    };

    private bool TarihUyuyor(DateTime tarih)
    {
        DateTime bugun = DateTime.Today;
        return _cmbTarih.SelectedIndex switch
        {
            1 => tarih.Date == bugun,
            2 => tarih.Date > bugun.AddDays(-7),
            3 => tarih.Year == bugun.Year && tarih.Month == bugun.Month,
            _ => true
        };
    }

    // ---------- Detay, işlemler, makbuz ----------

    private void TalepDetayiniYenile()
    {
        Dene(() =>
        {
            int? id = _talepListesi.SeciliTalepId;
            _talepDetayi.Goster(id == null ? null : _servisler.TahsilatServisi.TalepDetayiGetir(_kullanici, id.Value));
        });
    }

    // Ödeme alındıysa makbuz önizlemesi hemen açılır (K7)
    private void IslemSonrasi(int? makbuzId)
    {
        int? talepId = _talepListesi.SeciliTalepId;
        Yenile(talepId);

        if (makbuzId != null)
        {
            MakbuzuOnizle(makbuzId.Value);
        }
    }

    private void MakbuzuOnizle(int makbuzId)
    {
        Dene(() => MakbuzYazdirma.Onizle(_servisler.TahsilatServisi.MakbuzBelgesiGetir(_kullanici, makbuzId)));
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
