using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Columns;
using DevExpress.XtraGrid.Views.Base;
using DevExpress.XtraGrid.Views.Grid;
using Marsa.Arayuz.Kontroller;
using Marsa.IsMantigi;
using Marsa.IsMantigi.Servisler;
using Marsa.VeriErisim.Varliklar;

namespace Marsa.Arayuz.DxEkranlar;

/// <summary>
/// Seçili ödeme talebinin bilgileri, kalemleri ve kullanıcının rolüne göre "Ödeme al", "İptal et", "Makbuzu göster" düğmeleri.
/// Bilgiler ve kalemler kendi içinde kayan alanda; mesaj kutusu ve düğmeler altta sabit durur.
/// Hangi düğmenin görüneceğine iş mantığı (TahsilatServisi) karar verir.
/// </summary>
public class TalepDetayKarti : YuvarlakPanel
{
    private const TextFormatFlags Sol = TextFormatFlags.Left | TextFormatFlags.VerticalCenter
                                      | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis;

    private const int KalemSatiri = 28;
    private const int BilgiSatiri = 20;
    private const int ToplamSatiri = 28;

    private readonly ServisKurulumu _servisler;
    private readonly Kullanici _kullanici;

    private readonly Font _baslikFontu = new("Segoe UI", 13f, FontStyle.Bold);
    private readonly Font _araBaslikFontu = new("Segoe UI Semibold", 10f);
    private readonly Font _yaziFontu = new("Segoe UI", 9.5f);
    private readonly Font _toplamFontu = new("Segoe UI Semibold", 11f);
    private readonly Font _etiketFontu = new("Segoe UI Semibold", 8.5f);

    private readonly KaydirmaAlani _kaydirma = new();
    private readonly GridControl _kalemGrid;
    private readonly GridView _kalemGorunumu;
    private readonly GridColumn _gunSutunu;
    private readonly GridColumn _birimSutunu;
    private readonly MesajKutusu _mesaj = new();
    private readonly YuvarlakButon _btnOde = new();
    private readonly YuvarlakButon _btnIptal = new();
    private readonly YuvarlakButon _btnMakbuz = new();

    // Görünecek alt kontroller alttan yukarıya sırayla; yükseklik null ise mesaj kutusu (yazıya göre)
    private List<(Control Kontrol, int? Yukseklik)> _altKontroller = [];
    private TalepDetayi? _detay;
    private int _toplamUst;

    /// <summary>
    /// Ödeme alındı veya talep iptal edildi; sayfa kendini yeniler.
    /// Ödeme alındıysa kesilen makbuzun numarası verilir, iptalde null.
    /// </summary>
    public event Action<int?>? IslemYapildi;

    /// <summary>"Makbuzu göster" düğmesine basıldı (makbuzun numarası).</summary>
    public event Action<int>? MakbuzIstendi;

    /// <summary>Kalemler grid'ine verilen satır.</summary>
    public sealed record KalemGorunumu(KalemSatiri Kalem)
    {
        public string Aciklama => Kalem.Aciklama;
        public string Miktar => Kalem.Miktar.ToString(UcretGorunumu.Turkce);
        public string Birim => Kalem.BirimFiyatUsd.ToString("N2", UcretGorunumu.Turkce);
        public string Tutar => Kalem.TutarUsd.ToString("N2", UcretGorunumu.Turkce);
    }

    public TalepDetayKarti(ServisKurulumu servisler, Kullanici kullanici)
    {
        _servisler = servisler;
        _kullanici = kullanici;
        DolguRengi = Tema.PanelZemini;
        KenarRengi = Tema.Kenarlik;

        // İçeriğin boyu genişliğe bağlı: dar kartta değerler alt satıra geçer
        _kaydirma.YukseklikHesabi = genislik => _detay == null ? 0 : IcerikYuksekligi(_detay, genislik);
        _kaydirma.Icerik.Paint += Icerik_Paint;
        Controls.Add(_kaydirma);

        (_kalemGrid, _kalemGorunumu) = DxTema.YeniGrid(DeviceDpi, 9f);
        _kalemGrid.Dock = DockStyle.None;
        _kalemGorunumu.RowHeight = S(KalemSatiri);
        _kalemGorunumu.ColumnPanelRowHeight = S(KalemSatiri);
        // Dar kartta yazıya daha çok yer kalsın diye hücre boşluğu küçük
        _kalemGorunumu.UserCellPadding = new Padding(S(6), 0, S(6), 0);
        // Açıklamanın en küçük genişliği az tutulur: dar kartta tablo karttan taşmasın, açıklama "..." ile kısalır
        // (fare üstüne gelince tamamı ipucu olarak görünür). Önce Birim ve Gün gizlenir, Tutar her zaman tam görünür.
        DxTema.SutunEkle(_kalemGorunumu, nameof(KalemGorunumu.Aciklama), "Açıklama", 190, enAz: 100);
        _gunSutunu = DxTema.SutunEkle(_kalemGorunumu, nameof(KalemGorunumu.Miktar), "Gün", 40, sagaYasli: true, ornekMetin: "000");
        _birimSutunu = DxTema.SutunEkle(_kalemGorunumu, nameof(KalemGorunumu.Birim), "Birim", 65, sagaYasli: true, ornekMetin: "000,00");
        DxTema.SutunEkle(_kalemGorunumu, nameof(KalemGorunumu.Tutar), "Tutar", 75, sagaYasli: true, ornekMetin: "00.000,00");
        // Tablo bütün satırları gösterecek kadar uzun; kendi kaydırma çubuğu olmaz (kart kayar)
        _kalemGorunumu.VertScrollVisibility = ScrollVisibility.Never;
        // Kart daralınca açıklama kesilmesin diye önce birim, sonra gün gizlenir (tutar her zaman görünür)
        _kalemGrid.SizeChanged += (s, e) => DxTema.SutunlariSigdir(_kalemGorunumu, _birimSutunu, _gunSutunu);
        _kaydirma.Icerik.Controls.Add(_kalemGrid);
        // Olay, tablo panele eklendikten sonra bağlanır (eklerken Layout çalışır, tablo henüz hazır olmayabilir)
        _kaydirma.Icerik.Layout += (s, e) => TabloyuYerlestir();

        Controls.Add(_mesaj);

        DugmeHazirla(_btnOde, "Ödeme al", Tema.AktifMavi, Tema.AktifTurkuaz, 10.5f);
        DugmeHazirla(_btnIptal, "Talebi iptal et", Tema.Kenarlik, Tema.Kenarlik, 9.5f);
        DugmeHazirla(_btnMakbuz, "Makbuzu göster", Tema.KartYesil, Tema.KartYesil, 9.5f);
        _btnOde.Click += (s, e) => Dene(OdemeAl);
        _btnIptal.Click += (s, e) => Dene(IptalEt);
        _btnMakbuz.Click += (s, e) => MakbuzIstendi?.Invoke(_detay!.MakbuzId!.Value);

        Goster(null);
    }

    /// <summary>
    /// Seçili talebi gösterir; seçim yoksa null verilir. Hata verilirse uyarı yerine kırmızı kutuda yazılır.
    /// </summary>
    public void Goster(TalepDetayi? detay, string? hata = null)
    {
        bool yeniTalep = detay?.Satir.Id != _detay?.Satir.Id;
        _detay = detay;

        _kalemGrid.DataSource = detay?.Kalemler.Select(k => new KalemGorunumu(k)).ToList();

        // Ödeme alabilen ama talep ödenemiyorsa nedeni turuncu kutuda yazılır
        _mesaj.Text = hata ?? detay?.OdemeEngeli ?? "";
        _mesaj.Tur = hata != null ? MesajTuru.Hata : MesajTuru.Uyari;

        _altKontroller = [];
        GorunurYap(_btnIptal, detay?.IptalEdilebilirMi == true, 34);
        GorunurYap(_btnMakbuz, detay?.MakbuzId != null, 34);
        GorunurYap(_btnOde, detay?.OdenebilirMi == true, 40);
        GorunurYap(_mesaj, detay != null && _mesaj.Text != "", null);

        // Seçim yokken kartın ortasındaki "Listeden bir talep seçin" yazısı görünsün
        _kaydirma.Visible = detay != null;
        PerformLayout();
        _kaydirma.Yenile();
        if (yeniTalep)
        {
            _kaydirma.BasaDon();
        }

        TabloyuYerlestir();
        Invalidate();
    }

    private void GorunurYap(Control kontrol, bool gorunsun, int? yukseklik)
    {
        kontrol.Visible = gorunsun;
        if (gorunsun)
        {
            _altKontroller.Add((kontrol, yukseklik));
        }
    }

    // Ekran ölçeğine (DPI) göre piksel değeri
    private int S(int deger) => (int)Math.Round(deger * DeviceDpi / 96f);

    private void DugmeHazirla(YuvarlakButon dugme, string metin, Color renk1, Color renk2, float boyut)
    {
        dugme.Text = metin;
        dugme.Renk1 = renk1;
        dugme.Renk2 = renk2;
        dugme.KoseYaricapi = S(10);
        dugme.Font = new Font("Segoe UI Semibold", boyut);
        Controls.Add(dugme);
    }

    private void OdemeAl()
    {
        TalepSatiri talep = _detay!.Satir;
        if (!OnayAl($"{talep.TalepNo} numaralı talep için {talep.Odeyen} adına {UcretGorunumu.Para(talep.ToplamUsd)} " +
                    "tahsil edilecek ve makbuz kesilecek."))
        {
            return;
        }

        Makbuz makbuz = _servisler.MakbuzServisi.OdemeAl(_kullanici, talep.Id);
        IslemYapildi?.Invoke(makbuz.Id);
    }

    private void IptalEt()
    {
        TalepSatiri talep = _detay!.Satir;
        if (!OnayAl($"{talep.TalepNo} numaralı talep iptal edilecek."))
        {
            return;
        }

        _servisler.OdemeTalebiServisi.IptalEt(_kullanici, talep.Id);
        IslemYapildi?.Invoke(null);
    }

    // Hata olursa mesaj kartın altında kırmızı kutuda görünür
    private void Dene(Action islem)
    {
        if (_detay == null)
        {
            return;
        }

        try
        {
            islem();
        }
        catch (Exception ex)
        {
            Goster(_detay, ex.Message);
        }
    }

    private bool OnayAl(string metin)
    {
        return MessageBox.Show(FindForm(), metin + "\nBu işlem geri alınamaz. Devam edilsin mi?", "Marsa",
            MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes;
    }

    // Üstte çizilen bilgi satırları (etiket, değer)
    private static List<(string Etiket, string Deger)> BilgiSatirlari(TalepDetayi detay)
    {
        TalepSatiri talep = detay.Satir;
        var satirlar = new List<(string, string)>
        {
            ("Tür", talep.Tur == TalepTuru.Arac ? "Araç ücreti" : "Rıhtım ücreti"),
            ("Ödeyen", talep.Odeyen),
            (talep.Tur == TalepTuru.Arac ? "Şasi no" : "Gemi", talep.Konu),
            ("Düzenlenme", UcretGorunumu.Tarih(talep.DuzenlemeTarihi)),
            ("Düzenleyen", detay.DuzenleyenAdi)
        };
        if (detay.MakbuzNo != null)
        {
            satirlar.Add(("Makbuz", detay.MakbuzNo));
        }
        return satirlar;
    }

    // Satırın genişliği: kayan içerikten iki yanda 12 piksel eksik
    private int SatirGenisligi(int icerikGenisligi) => icerikGenisligi - S(24);

    // Bilgi satırları dar kartta alt satıra geçebilir; bu yüzden yükseklik genişliğe göre ölçülür
    private int BilgiYuksekligi(TalepDetayi detay, int satirGenisligi) =>
        BilgiSatirlari(detay).Sum(s =>
            IkiYanliYazi.Yukseklik(s.Etiket, s.Deger, _yaziFontu, satirGenisligi, S(BilgiSatiri), S(12)));

    // Kalemler tablosunun başladığı yer (kayan alanın içinde): başlık + durum + bilgi satırları + "Kalemler" başlığı
    private int TabloUstu(TalepDetayi detay, int icerikGenisligi) =>
        S(10 + 30 + 30) + BilgiYuksekligi(detay, SatirGenisligi(icerikGenisligi)) + S(6 + 26);

    // Başlık + satırlar; her satırın altındaki 1 piksellik çizgi de sayılır (sayılmazsa son satır sığmıyordu)
    private int TabloYuksekligi(TalepDetayi detay) =>
        (S(KalemSatiri) + 1) * (detay.Kalemler.Count + 1) + S(2);

    private string ToplamYazisi(TalepDetayi detay) => UcretGorunumu.Para(detay.Satir.ToplamUsd);

    // Verilen genişlikte kayan içeriğin toplam yüksekliği: tablo + altındaki toplam satırı
    private int IcerikYuksekligi(TalepDetayi detay, int icerikGenisligi) =>
        TabloUstu(detay, icerikGenisligi) + TabloYuksekligi(detay) + S(6)
        + IkiYanliYazi.Yukseklik("Toplam", ToplamYazisi(detay), _toplamFontu, SatirGenisligi(icerikGenisligi),
            S(ToplamSatiri), S(12))
        + S(10);

    // Alt kontroller karttan, kayan alan kalan yerden
    protected override void OnLayout(LayoutEventArgs e)
    {
        base.OnLayout(e);

        int alt = Height - S(14);
        foreach (var (kontrol, yukseklik) in _altKontroller)
        {
            int genislik = Width - S(32);
            int h = yukseklik == null ? _mesaj.GerekenYukseklik(genislik) : S(yukseklik.Value);
            alt -= h;
            kontrol.SetBounds(S(16), alt, genislik, h);
            alt -= S(8);
        }

        // Yuvarlak köşelere değmesin diye kenarlardan biraz içeride
        _kaydirma.SetBounds(S(4), S(6), Width - S(8), Math.Max(0, alt - S(6)));
    }

    private void TabloyuYerlestir()
    {
        if (_detay == null)
        {
            return;
        }
        int ust = TabloUstu(_detay, _kaydirma.Icerik.Width);
        int yukseklik = TabloYuksekligi(_detay);
        _kalemGrid.SetBounds(S(12), ust, SatirGenisligi(_kaydirma.Icerik.Width), yukseklik);
        _toplamUst = ust + yukseklik + S(6);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        if (_detay == null)
        {
            TextRenderer.DrawText(e.Graphics, "Listeden bir talep seçin", _yaziFontu, ClientRectangle, Tema.YaziSoluk,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }
    }

    private void Icerik_Paint(object? sender, PaintEventArgs e)
    {
        if (_detay == null)
        {
            return;
        }

        Graphics g = e.Graphics;
        int y = S(10);
        // Talep no dar kartta sığmazsa yazı biraz küçülür (kesilmez)
        Rectangle baslikAlani = Satir(y, 28);
        using (Font baslikFontu = Sekiller.SiganFont(g, _detay.Satir.TalepNo, _baslikFontu.Name, _baslikFontu.Size,
                   _baslikFontu.Style, baslikAlani.Width))
        {
            TextRenderer.DrawText(g, _detay.Satir.TalepNo, baslikFontu, baslikAlani, Tema.YaziAna, Sol);
        }
        y += S(30);

        var (durumAdi, durumRengi) = UcretGorunumu.DurumBilgisi(_detay.Satir.Durum, _detay.Satir.SuresiDolduMu);
        Sekiller.DurumEtiketiCiz(g, durumAdi, _etiketFontu, durumRengi, Satir(y, 24), DeviceDpi / 96f);
        y += S(30);

        // Değer yan yana sığmazsa etiketin altına geçer (Ciz kapladığı yüksekliği döndürür)
        int satirGenisligi = SatirGenisligi(_kaydirma.Icerik.Width);
        foreach (var (etiket, deger) in BilgiSatirlari(_detay))
        {
            y += IkiYanliYazi.Ciz(g, S(12), y, satirGenisligi, etiket, deger, _yaziFontu, S(BilgiSatiri), S(12),
                Tema.YaziSoluk, Tema.YaziAna);
        }
        y += S(6);

        TextRenderer.DrawText(g, "Kalemler (USD)", _araBaslikFontu, Satir(y, 24), Tema.Vurgu, Sol);
        IkiYanliYazi.Ciz(g, S(12), _toplamUst, satirGenisligi, "Toplam", ToplamYazisi(_detay), _toplamFontu,
            S(ToplamSatiri), S(12), Tema.YaziSoluk, Tema.YaziAna);
    }

    private Rectangle Satir(int y, int yukseklik) => new(S(12), y, _kaydirma.Icerik.Width - S(24), S(yukseklik));

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _baslikFontu.Dispose();
            _araBaslikFontu.Dispose();
            _yaziFontu.Dispose();
            _toplamFontu.Dispose();
            _etiketFontu.Dispose();
        }
        base.Dispose(disposing);
    }
}
