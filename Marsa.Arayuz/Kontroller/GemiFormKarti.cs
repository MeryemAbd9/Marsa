using System.Globalization;
using Marsa.IsMantigi;
using Marsa.IsMantigi.Servisler;
using Marsa.VeriErisim.Varliklar;

namespace Marsa.Arayuz.Kontroller;

/// <summary>
/// Yeni gemi kaydı ve bilgi düzeltme formu.
/// </summary>
public class GemiFormKarti : YuvarlakPanel
{
    // Açılır listelerde görünen yazı ve kaydın numarası
    private record Secenek(int Id, string Ad)
    {
        public override string ToString() => Ad;
    }

    private static readonly CultureInfo Turkce = CultureInfo.GetCultureInfo("tr-TR");

    private readonly ServisKurulumu _servisler;
    private readonly Kullanici _kullanici;

    private readonly List<(Label Etiket, GirisCercevesi Cerceve)> _alanlar = [];
    private readonly Label _lblBaslik;
    private readonly Label _lblHata;
    private readonly TextBox _txtAd = new() { MaxLength = 100 };
    private readonly TextBox _txtSeferNo = new() { MaxLength = 50 };
    private readonly TextBox _txtAgirlik = new() { MaxLength = 12, PlaceholderText = "örn. 5000 veya 5000,5" };
    private readonly AcilirListe _cmbRihtim = new();
    private readonly AcilirListe _cmbAcente = new();
    private readonly TextBox _txtYeniAcente = new() { MaxLength = 100, PlaceholderText = "Yeni acente adı" };
    private readonly ZamanKutusu _zaman = new();
    private readonly GirisCercevesi _acenteCercevesi;
    private readonly GirisCercevesi _yeniAcenteCercevesi;
    private readonly YuvarlakButon _btnAcente = new();
    private readonly YuvarlakButon _btnKaydet = new();
    private readonly YuvarlakButon _btnVazgec = new();

    private int? _duzeltilenId;
    private bool _acenteEkleniyor;

    /// <summary>Kayıt başarılı olunca geminin numarasıyla çalışır.</summary>
    public event Action<int>? Kaydedildi;

    public event EventHandler? Vazgecildi;

    public GemiFormKarti(ServisKurulumu servisler, Kullanici kullanici)
    {
        _servisler = servisler;
        _kullanici = kullanici;
        DolguRengi = Tema.PanelZemini;
        KenarRengi = Tema.Kenarlik;

        // Bütün kontroller eklenene kadar yerleşim hesaplanmaz
        SuspendLayout();
        _lblBaslik = YeniEtiket(13f, FontStyle.Bold, Tema.YaziAna);

        AlanEkle("Gemi adı", _txtAd);
        AlanEkle("Sefer no", _txtSeferNo);
        AlanEkle("Boş ağırlık (ton)", _txtAgirlik);
        AlanEkle("Rıhtım", _cmbRihtim);
        _acenteCercevesi = AlanEkle("Acente", _cmbAcente);

        // Yeni acente kutusu, açılır listenin yerinde görünür
        _yeniAcenteCercevesi = new GirisCercevesi(_txtYeniAcente) { KoseYaricapi = S(10) };
        Controls.Add(_yeniAcenteCercevesi);

        AlanEkle("Yanaşma zamanı", _zaman);

        DugmeEkle(_btnAcente, "+ Yeni", Tema.Kenarlik, Tema.Kenarlik, (s, e) => AcenteModu(!_acenteEkleniyor));
        DugmeEkle(_btnKaydet, "Kaydet", Tema.AktifMavi, Tema.AktifTurkuaz, BtnKaydet_Click);
        DugmeEkle(_btnVazgec, "Vazgeç", Tema.Kenarlik, Tema.Kenarlik, (s, e) => Vazgecildi?.Invoke(this, EventArgs.Empty));

        _lblHata = YeniEtiket(9f, FontStyle.Regular, Tema.Hata);
        ResumeLayout();
    }

    /// <summary>Formu açar: detay verilmezse yeni kayıt, verilirse düzeltme.</summary>
    public void Ac(GemiDetayi? duzeltilecek)
    {
        _duzeltilenId = duzeltilecek?.Satir.Id;
        GemiBilgisi? bilgi = duzeltilecek?.Bilgi;

        _lblBaslik.Text = duzeltilecek == null ? "Yeni gemi" : "Bilgileri düzelt";
        _lblHata.Text = "";
        _txtAd.Text = bilgi?.Ad ?? "";
        _txtSeferNo.Text = bilgi?.SeferNo ?? "";
        _txtAgirlik.Text = bilgi?.BosAgirlikTon.ToString("0.####", Turkce) ?? "";
        _zaman.Zaman = bilgi?.YanasmaZamani ?? DateTime.Now;

        IEnumerable<Secenek> rihtimlar = _servisler.GemiServisi.RihtimlariGetir(_kullanici)
            .Select(r => new Secenek(r.Id, r.GemiAdi == null
                ? $"Rıhtım {r.Numara} (boş)"
                : $"Rıhtım {r.Numara} (dolu: {r.GemiAdi})"));
        ListeyiDoldur(_cmbRihtim, rihtimlar, bilgi?.RihtimId);
        AcenteleriDoldur(bilgi?.AcenteId);
        AcenteModu(false);
        _txtAd.Focus();
    }

    // Ekran ölçeğine (DPI) göre piksel değeri
    private int S(int deger) => (int)Math.Round(deger * DeviceDpi / 96f);

    private void AcenteleriDoldur(int? seciliId) =>
        ListeyiDoldur(_cmbAcente, _servisler.TanimServisi.Acenteler().Select(a => new Secenek(a.Id, a.Ad)), seciliId);

    private static void ListeyiDoldur(ComboBox liste, IEnumerable<Secenek> secenekler, int? seciliId)
    {
        liste.Items.Clear();
        liste.Items.AddRange(secenekler.ToArray());
        liste.SelectedItem = liste.Items.Cast<Secenek>().FirstOrDefault(s => s.Id == seciliId);
    }

    private static int SeciliId(ComboBox liste) => (liste.SelectedItem as Secenek)?.Id ?? 0;

    // Acente ya listeden seçilir ya da adı yazılıp gemiyle birlikte kaydedilir
    private void AcenteModu(bool ekleniyor)
    {
        _acenteEkleniyor = ekleniyor;
        _txtYeniAcente.Clear();
        _acenteCercevesi.Visible = !ekleniyor;
        _yeniAcenteCercevesi.Visible = ekleniyor;
        _btnAcente.Text = ekleniyor ? "Listeden" : "+ Yeni";
        _btnAcente.Invalidate();
        if (ekleniyor)
        {
            _txtYeniAcente.Focus();
        }
    }

    private void BtnKaydet_Click(object? sender, EventArgs e)
    {
        try
        {
            // "5.000" yazısı 5 mi 5000 mi belli olmadığı için nokta kabul edilmez
            if (!decimal.TryParse(_txtAgirlik.Text.Trim(), NumberStyles.AllowDecimalPoint, Turkce, out decimal agirlik))
            {
                throw new ArgumentException("Boş ağırlığı noktasız yazın (örn. 5000 veya 5000,5).");
            }
            DateTime yanasma = _zaman.Zaman;

            if (_acenteEkleniyor)
            {
                Acente acente = _servisler.TanimServisi.AcenteEkle(_kullanici, _txtYeniAcente.Text, null);
                AcenteleriDoldur(acente.Id);
                AcenteModu(false);
            }

            var bilgi = new GemiBilgisi(_txtAd.Text, _txtSeferNo.Text, agirlik,
                SeciliId(_cmbRihtim), SeciliId(_cmbAcente), yanasma);
            Kaydedildi?.Invoke(GemiyiKaydet(bilgi));
        }
        catch (Exception ex)
        {
            _lblHata.Text = ex.Message;
        }
    }

    private int GemiyiKaydet(GemiBilgisi bilgi)
    {
        if (_duzeltilenId == null)
        {
            return _servisler.GemiServisi.Kaydet(_kullanici, bilgi).Id;
        }
        _servisler.GemiServisi.Duzelt(_kullanici, _duzeltilenId.Value, bilgi);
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
        Controls.Add(etiket);
        return etiket;
    }

    private GirisCercevesi AlanEkle(string ad, Control icKontrol)
    {
        Label etiket = YeniEtiket(9f, FontStyle.Regular, Tema.YaziSoluk);
        etiket.Text = ad;

        var cerceve = new GirisCercevesi(icKontrol) { KoseYaricapi = S(10) };
        Controls.Add(cerceve);
        _alanlar.Add((etiket, cerceve));
        return cerceve;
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

    protected override void OnLayout(LayoutEventArgs e)
    {
        base.OnLayout(e);

        int x = S(16);
        int genislik = Width - 2 * x;
        _lblBaslik.SetBounds(x, S(12), genislik, S(28));

        int y = S(44);
        foreach (var (etiket, cerceve) in _alanlar)
        {
            etiket.SetBounds(x, y, genislik, S(20));
            cerceve.SetBounds(x, y + S(21), genislik, S(36));
            y += S(62);
        }

        // Acente satırının sağında ekleme düğmesi durur
        int dugmeGenisligi = S(76);
        _acenteCercevesi.Width = genislik - dugmeGenisligi - S(8);
        _yeniAcenteCercevesi.Bounds = _acenteCercevesi.Bounds;
        _btnAcente.SetBounds(x + genislik - dugmeGenisligi, _acenteCercevesi.Top, dugmeGenisligi, S(36));

        _lblHata.SetBounds(x, y, genislik, S(38));
        y += S(42);
        int yarim = (genislik - S(8)) / 2;
        _btnVazgec.SetBounds(x, y, yarim, S(40));
        _btnKaydet.SetBounds(x + genislik - yarim, y, yarim, S(40));
    }
}
