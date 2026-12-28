using System.Globalization;
using Marsa.Arayuz.Kontroller;
using Marsa.IsMantigi;
using Marsa.IsMantigi.Servisler;
using Marsa.VeriErisim.Enumlar;
using Marsa.VeriErisim.Varliklar;

namespace Marsa.Arayuz.DxEkranlar;

/// <summary>
/// Yeni araç kaydı ve bilgi düzeltme formu. Tüccar listede yoksa "+ Yeni" ile araçla birlikte eklenir.
/// Bütün kurallar AracServisi'nde; form sadece hatayı kırmızı mesaj kutusunda gösterir.
/// Alanlar kendi içinde kayan alanda; hata kutusu ve Kaydet / Vazgeç düğmeleri altta sabit durur.
/// </summary>
public class AracFormKarti : YuvarlakPanel
{
    // Açılır listelerde görünen yazı ve kaydın numarası
    private sealed record Secenek(int Id, string Ad)
    {
        public override string ToString() => Ad;
    }

    private static readonly CultureInfo Turkce = CultureInfo.GetCultureInfo("tr-TR");

    private readonly ServisKurulumu _servisler;
    private readonly Kullanici _kullanici;

    // Satır satır alanlar; bir satırda bir veya iki alan olabilir
    private readonly List<List<(Label Etiket, Control Kutu)>> _satirlar = [];
    // Tab ile aşağıdaki kutuya geçilince alan kutuyu gösterecek kadar kayar
    private readonly KaydirmaAlani _kaydirma = new() { OdaklananiGoster = true };
    private readonly Label _lblBaslik;
    private readonly MesajKutusu _hata = new() { Tur = MesajTuru.Hata, Visible = false };
    private readonly TextBox _txtSasiNo = new() { MaxLength = 30, CharacterCasing = CharacterCasing.Upper };
    private readonly AcilirListe _cmbGemi = new();
    private readonly AcilirListe _cmbTuccar = new();
    private readonly IpucluMetinKutusu _txtYeniTuccar = new() { MaxLength = 100, Ipucu = "Yeni tüccarın adı soyadı" };
    private readonly IpucluMetinKutusu _txtYeniTelefon = new() { MaxLength = 30, Ipucu = "Telefon" };
    private readonly IpucluMetinKutusu _txtYeniVergi = new() { MaxLength = 24, Ipucu = "Sadece rakam" };
    private readonly GirisCercevesi _yeniVergiCercevesi;
    private readonly List<(Label Etiket, Control Kutu)> _yeniVergiSatiri;
    private readonly TextBox _txtAgirlik = new() { MaxLength = 12 };
    private readonly TextBox _txtDeger = new() { MaxLength = 15 };
    private readonly AcilirListe _cmbYontem = new();
    private readonly TextBox _txtTur = new() { MaxLength = 50 };
    private readonly TextBox _txtRenk = new() { MaxLength = 30 };
    private readonly ZamanKutusu _zaman = new();
    private readonly GirisCercevesi _tuccarCercevesi;
    private readonly GirisCercevesi _yeniTuccarCercevesi;
    private readonly GirisCercevesi _yeniTelefonCercevesi;
    private readonly YuvarlakButon _btnTuccar = new();
    private readonly YuvarlakButon _btnKaydet = new();
    private readonly YuvarlakButon _btnVazgec = new();

    private int? _duzeltilenId;
    private bool _tuccarEkleniyor;

    /// <summary>Kayıt başarılı olunca aracın numarasıyla çalışır.</summary>
    public event Action<int>? Kaydedildi;

    public event EventHandler? Vazgecildi;

    public AracFormKarti(ServisKurulumu servisler, Kullanici kullanici)
    {
        _servisler = servisler;
        _kullanici = kullanici;
        DolguRengi = Tema.PanelZemini;
        KenarRengi = Tema.Kenarlik;

        // Bütün kontroller eklenene kadar yerleşim hesaplanmaz
        SuspendLayout();
        Controls.Add(_kaydirma);
        _lblBaslik = YeniEtiket(13f, FontStyle.Bold, Tema.YaziAna);

        SatirEkle(("Şasi no", _txtSasiNo));
        SatirEkle(("Geldiği gemi", _cmbGemi));
        _tuccarCercevesi = SatirEkle(("Tüccar", _cmbTuccar))[0];
        // Sadece "+ Yeni" tüccar modunda görünen satır
        _yeniVergiCercevesi = SatirEkle(("Yeni tüccarın Vergi / Kimlik No (isteğe bağlı)", _txtYeniVergi))[0];
        _yeniVergiSatiri = _satirlar[^1];
        SatirEkle(("Ağırlık (ton)", _txtAgirlik), ("Araç değeri (USD)", _txtDeger));
        SatirEkle(("Boşaltma yöntemi", _cmbYontem));
        SatirEkle(("Tür (isteğe bağlı)", _txtTur), ("Renk (isteğe bağlı)", _txtRenk));
        SatirEkle(("Saha giriş zamanı", _zaman));

        // Yeni tüccar kutuları, açılır listenin yerinde görünür
        _yeniTuccarCercevesi = new GirisCercevesi(_txtYeniTuccar) { KoseYaricapi = S(10) };
        _yeniTelefonCercevesi = new GirisCercevesi(_txtYeniTelefon) { KoseYaricapi = S(10) };
        _kaydirma.Icerik.Controls.Add(_yeniTuccarCercevesi);
        _kaydirma.Icerik.Controls.Add(_yeniTelefonCercevesi);

        _cmbYontem.Items.AddRange(
        [
            new Secenek((int)BosaltmaYontemi.KendiMotoruyla, AracGorunumu.YontemAdi(BosaltmaYontemi.KendiMotoruyla)),
            new Secenek((int)BosaltmaYontemi.Mekanizmayla, AracGorunumu.YontemAdi(BosaltmaYontemi.Mekanizmayla))
        ]);

        DugmeEkle(_btnTuccar, "+ Yeni", Tema.Kenarlik, Tema.Kenarlik, (s, e) => TuccarModu(!_tuccarEkleniyor));
        _kaydirma.Icerik.Controls.Add(_btnTuccar);
        DugmeEkle(_btnKaydet, "Kaydet", Tema.AktifMavi, Tema.AktifTurkuaz, BtnKaydet_Click);
        DugmeEkle(_btnVazgec, "Vazgeç", Tema.Kenarlik, Tema.Kenarlik, (s, e) => Vazgecildi?.Invoke(this, EventArgs.Empty));

        Controls.Add(_hata);

        // SuspendLayout sadece bu kartı durdurur, içteki kayan paneli durdurmaz: panele her kontrol eklendiğinde
        // Layout olayı çalışır. Bu yüzden olay, bütün alanlar oluşturulduktan sonra bağlanır.
        _kaydirma.Icerik.Layout += (s, e) => Yerlesim(_kaydirma.Icerik.Width, uygula: true);
        // Dar kartta iki alanlı satırlar alt alta dizildiği için içeriğin boyu genişliğe bağlıdır
        _kaydirma.YukseklikHesabi = genislik => Yerlesim(genislik, uygula: false);
        ResumeLayout();
    }

    /// <summary>Formu açar: detay verilmezse yeni kayıt, verilirse düzeltme.</summary>
    public void Ac(AracDetayi? duzeltilecek)
    {
        _duzeltilenId = duzeltilecek?.Satir.Id;
        AracBilgisi? bilgi = duzeltilecek?.Bilgi;
        AracFormSecenekleri secenekler = _servisler.AracServisi.FormSecenekleri(_kullanici, _duzeltilenId);

        _lblBaslik.Text = duzeltilecek == null ? "Yeni araç" : "Bilgileri düzelt";
        HatayiGoster(null);
        _kaydirma.BasaDon();
        _txtSasiNo.Text = bilgi?.SasiNo ?? "";
        _txtAgirlik.Text = bilgi?.AgirlikTon.ToString("0.####", Turkce) ?? "";
        _txtDeger.Text = bilgi?.DegerUsd.ToString("0.##", Turkce) ?? "";
        _txtTur.Text = bilgi?.Tur ?? "";
        _txtRenk.Text = bilgi?.Renk ?? "";
        _zaman.Zaman = bilgi?.SahaGirisZamani ?? DateTime.Now;

        ListeyiDoldur(_cmbGemi, secenekler.Gemiler.Select(g => new Secenek(g.Id, g.Ad)), bilgi?.GemiId);
        ListeyiDoldur(_cmbTuccar, secenekler.Tuccarlar.Select(t => new Secenek(t.Id, t.Ad)), bilgi?.TuccarId);
        // Yeni kayıtta yöntem seçilmemiş gelir (0 = seçilmemiş): kullanıcı bilerek seçsin
        _cmbYontem.SelectedItem = _cmbYontem.Items.Cast<Secenek>().FirstOrDefault(s => s.Id == (int?)bilgi?.BosaltmaYontemi);

        // Tek gemi varsa yeni kayıtta o seçili gelir
        if (bilgi == null && _cmbGemi.Items.Count == 1)
        {
            _cmbGemi.SelectedIndex = 0;
        }

        TuccarModu(false);
        _txtSasiNo.Focus();
    }

    // Ekran ölçeğine (DPI) göre piksel değeri
    private int S(int deger) => (int)Math.Round(deger * DeviceDpi / 96f);

    private static void ListeyiDoldur(ComboBox liste, IEnumerable<Secenek> secenekler, int? seciliId)
    {
        liste.Items.Clear();
        liste.Items.AddRange(secenekler.ToArray());
        liste.SelectedItem = liste.Items.Cast<Secenek>().FirstOrDefault(s => s.Id == seciliId);
    }

    private static int SeciliId(ComboBox liste) => (liste.SelectedItem as Secenek)?.Id ?? 0;

    // Tüccar ya listeden seçilir ya da adı yazılıp araçla birlikte kaydedilir
    private void TuccarModu(bool ekleniyor)
    {
        _tuccarEkleniyor = ekleniyor;
        _txtYeniTuccar.Clear();
        _txtYeniTelefon.Clear();
        _txtYeniVergi.Clear();
        _tuccarCercevesi.Visible = !ekleniyor;
        _yeniTuccarCercevesi.Visible = ekleniyor;
        _yeniTelefonCercevesi.Visible = ekleniyor;
        _yeniVergiCercevesi.Visible = ekleniyor;
        _yeniVergiSatiri[0].Etiket.Visible = ekleniyor;
        // Vergi satırı eklenip çıkınca alanların yeri ve kayan alanın boyu değişir
        _kaydirma.Icerik.PerformLayout();
        _kaydirma.Yenile();
        _btnTuccar.Text = ekleniyor ? "Listeden" : "+ Yeni";
        _btnTuccar.Invalidate();
        if (ekleniyor)
        {
            _txtYeniTuccar.Focus();
        }
    }

    private void BtnKaydet_Click(object? sender, EventArgs e)
    {
        try
        {
            // "1.500" yazısı 1,5 mi 1500 mü belli olmadığı için nokta kabul edilmez
            decimal agirlik = SayiOku(_txtAgirlik, "Ağırlığı noktasız yazın (örn. 1,5 veya 12).");
            decimal deger = SayiOku(_txtDeger, "Araç değerini noktasız yazın (örn. 15000 veya 15000,50).");
            DateTime giris = _zaman.Zaman;

            if (_tuccarEkleniyor)
            {
                Tuccar tuccar = _servisler.TanimServisi.TuccarEkle(_kullanici, _txtYeniTuccar.Text,
                    string.IsNullOrWhiteSpace(_txtYeniTelefon.Text) ? null : _txtYeniTelefon.Text, _txtYeniVergi.Text);
                ListeyiDoldur(_cmbTuccar, _servisler.AracServisi.FormSecenekleri(_kullanici, _duzeltilenId).Tuccarlar
                    .Select(t => new Secenek(t.Id, t.Ad)), tuccar.Id);
                TuccarModu(false);
            }

            var bilgi = new AracBilgisi(_txtSasiNo.Text, _txtTur.Text, _txtRenk.Text, agirlik, deger,
                (BosaltmaYontemi)SeciliId(_cmbYontem), SeciliId(_cmbGemi), SeciliId(_cmbTuccar), giris);
            Kaydedildi?.Invoke(AraciKaydet(bilgi));
        }
        catch (Exception ex)
        {
            HatayiGoster(ex.Message);
        }
    }

    // Hata, düğmelerin hemen üstünde kırmızı kutuda görünür; null verilirse kutu gizlenir
    private void HatayiGoster(string? hata)
    {
        _hata.Text = hata ?? "";
        _hata.Visible = hata != null;
        PerformLayout();
    }

    private static decimal SayiOku(TextBox kutu, string hata)
    {
        if (!decimal.TryParse(kutu.Text.Trim(), NumberStyles.AllowDecimalPoint, Turkce, out decimal sayi))
        {
            throw new ArgumentException(hata);
        }
        return sayi;
    }

    private int AraciKaydet(AracBilgisi bilgi)
    {
        if (_duzeltilenId == null)
        {
            return _servisler.AracServisi.Kaydet(_kullanici, bilgi).Id;
        }
        _servisler.AracServisi.Duzelt(_kullanici, _duzeltilenId.Value, bilgi);
        return _duzeltilenId.Value;
    }

    private Label YeniEtiket(float boyut, FontStyle stil, Color renk)
    {
        var etiket = new Label
        {
            Font = new Font("Segoe UI", boyut, stil),
            ForeColor = renk,
            BackColor = Color.Transparent,
            UseMnemonic = false,
            TextAlign = ContentAlignment.MiddleLeft
        };
        _kaydirma.Icerik.Controls.Add(etiket);
        return etiket;
    }

    // Bir satıra bir veya iki alan ekler; çerçeveleri sırayla verir
    private List<GirisCercevesi> SatirEkle(params (string Ad, Control IcKontrol)[] alanlar)
    {
        var satir = new List<(Label, Control)>();
        var cerceveler = new List<GirisCercevesi>();
        foreach (var (ad, icKontrol) in alanlar)
        {
            Label etiket = YeniEtiket(9f, FontStyle.Regular, Tema.YaziSoluk);
            etiket.Text = ad;

            var cerceve = new GirisCercevesi(icKontrol) { KoseYaricapi = S(10) };
            _kaydirma.Icerik.Controls.Add(cerceve);
            satir.Add((etiket, cerceve));
            cerceveler.Add(cerceve);
        }
        _satirlar.Add(satir);
        return cerceveler;
    }

    private void DugmeEkle(YuvarlakButon dugme, string metin, Color renk1, Color renk2, EventHandler tiklaninca)
    {
        dugme.Text = metin;
        dugme.Renk1 = renk1;
        dugme.Renk2 = renk2;
        dugme.KoseYaricapi = S(10);
        dugme.Font = new Font("Segoe UI Semibold", 9.5f);
        dugme.Click += tiklaninca;
        Controls.Add(dugme);
    }

    // Düğmeler ve hata kutusu kartın altında sabit; kayan alan üstte kalan yerde
    protected override void OnLayout(LayoutEventArgs e)
    {
        base.OnLayout(e);

        int x = S(16);
        int genislik = Width - 2 * x;
        int y = Height - S(14) - S(40);
        int yarim = (genislik - S(8)) / 2;
        _btnVazgec.SetBounds(x, y, yarim, S(40));
        _btnKaydet.SetBounds(x + genislik - yarim, y, yarim, S(40));

        // Visible, sayfa gizliyken hep false okunduğu için yazıya bakılır
        if (_hata.Text.Length > 0)
        {
            int yukseklik = _hata.GerekenYukseklik(genislik);
            y -= S(8) + yukseklik;
            _hata.SetBounds(x, y, genislik, yukseklik);
        }

        // Yuvarlak köşelere değmesin diye kenarlardan biraz içeride
        _kaydirma.SetBounds(S(4), S(6), Width - S(8), Math.Max(0, y - S(14)));
    }

    // Kayan alanın içindeki başlık ve alanlar (kartın kenarından 16 piksel içeride).
    // Verilen genişlikte içeriğin yüksekliğini döndürür; uygula false ise sadece ölçer, kontrolleri taşımaz.
    private int Yerlesim(int icerikGenisligi, bool uygula)
    {
        int x = S(12);
        int genislik = icerikGenisligi - 2 * x;
        if (uygula)
        {
            _lblBaslik.SetBounds(x, S(6), genislik, S(28));
        }

        int y = S(38);
        foreach (var satir in _satirlar)
        {
            // Vergi / Kimlik No satırı sadece yeni tüccar eklenirken yer kaplar
            if (satir == _yeniVergiSatiri && !_tuccarEkleniyor)
            {
                continue;
            }

            // İki alanlı satırda alanlar yan yana, aralarında 8 piksel.
            // Kart dar olup etiketler sığmıyorsa alanlar alt alta dizilir.
            int yanYanaGenislik = (genislik - (satir.Count - 1) * S(8)) / satir.Count;
            bool yanYana = satir.Count == 1 || satir.All(a => EtiketGenisligi(a.Etiket) + S(4) <= yanYanaGenislik);
            for (int i = 0; i < satir.Count; i++)
            {
                int alanX = yanYana ? x + i * (yanYanaGenislik + S(8)) : x;
                int alanGenisligi = yanYana ? yanYanaGenislik : genislik;
                if (uygula)
                {
                    satir[i].Etiket.SetBounds(alanX, y, alanGenisligi, S(20));
                    satir[i].Kutu.SetBounds(alanX, y + S(21), alanGenisligi, S(36));
                }
                if (!yanYana && i < satir.Count - 1)
                {
                    y += S(62);
                }
            }
            y += S(62);
        }

        if (uygula)
        {
            // Tüccar satırının sağında ekleme düğmesi durur; yeni tüccar modunda ad ve telefon yan yana
            int dugmeGenisligi = S(76);
            _tuccarCercevesi.Width = genislik - dugmeGenisligi - S(8);
            _btnTuccar.SetBounds(x + genislik - dugmeGenisligi, _tuccarCercevesi.Top, dugmeGenisligi, S(36));
            int adGenisligi = (_tuccarCercevesi.Width - S(8)) * 3 / 5;
            _yeniTuccarCercevesi.SetBounds(x, _tuccarCercevesi.Top, adGenisligi, S(36));
            _yeniTelefonCercevesi.SetBounds(x + adGenisligi + S(8), _tuccarCercevesi.Top,
                _tuccarCercevesi.Width - adGenisligi - S(8), S(36));
        }

        return y + S(4);
    }

    // Etiket yazısının tek satırda kapladığı genişlik
    private static int EtiketGenisligi(Label etiket) =>
        TextRenderer.MeasureText(etiket.Text, etiket.Font, Size.Empty, TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix).Width;
}
