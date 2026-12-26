using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using Marsa.Arayuz.Kontroller;
using Marsa.IsMantigi;
using Marsa.IsMantigi.Servisler;
using Marsa.VeriErisim.Varliklar;

namespace Marsa.Arayuz.DxEkranlar;

/// <summary>
/// Seçili ödeme talebinin bilgileri, kalemleri ve kullanıcının rolüne göre "Ödeme al", "İptal et", "Makbuzu göster" düğmeleri.
/// Hangi düğmenin görüneceğine iş mantığı (TahsilatServisi) karar verir.
/// </summary>
public class TalepDetayKarti : YuvarlakPanel
{
    private const TextFormatFlags Sol = TextFormatFlags.Left | TextFormatFlags.VerticalCenter
                                      | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis;
    private const TextFormatFlags Sag = TextFormatFlags.Right | TextFormatFlags.VerticalCenter
                                      | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis;

    private readonly ServisKurulumu _servisler;
    private readonly Kullanici _kullanici;

    private readonly Font _baslikFontu = new("Segoe UI", 13f, FontStyle.Bold);
    private readonly Font _araBaslikFontu = new("Segoe UI Semibold", 10f);
    private readonly Font _yaziFontu = new("Segoe UI", 9.5f);
    private readonly Font _etiketFontu = new("Segoe UI Semibold", 8.5f);

    private readonly GridControl _kalemGrid;
    private readonly Label _lblToplam = new();
    private readonly Label _lblUyari = new();
    private readonly YuvarlakButon _btnOde = new();
    private readonly YuvarlakButon _btnIptal = new();
    private readonly YuvarlakButon _btnMakbuz = new();

    // Görünecek alt kontroller alttan yukarıya sırayla (Visible, sayfa gizliyken hep false okunur)
    private List<(Control Kontrol, int Yukseklik)> _altKontroller = [];
    private TalepDetayi? _detay;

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

        GridView gorunum;
        (_kalemGrid, gorunum) = DxTema.YeniGrid(DeviceDpi, 9f);
        _kalemGrid.Dock = DockStyle.None;
        gorunum.RowHeight = S(30);
        gorunum.ColumnPanelRowHeight = S(28);
        DxTema.SutunEkle(gorunum, nameof(KalemGorunumu.Aciklama), "Açıklama", 190);
        DxTema.SutunEkle(gorunum, nameof(KalemGorunumu.Miktar), "Gün", 40, sagaYasli: true);
        DxTema.SutunEkle(gorunum, nameof(KalemGorunumu.Birim), "Birim", 65, sagaYasli: true);
        DxTema.SutunEkle(gorunum, nameof(KalemGorunumu.Tutar), "Tutar", 75, sagaYasli: true);
        Controls.Add(_kalemGrid);

        _lblToplam.Font = new Font("Segoe UI Semibold", 11f);
        _lblToplam.ForeColor = Tema.YaziAna;
        _lblToplam.BackColor = Color.Transparent;
        _lblToplam.TextAlign = ContentAlignment.MiddleRight;
        _lblToplam.UseMnemonic = false;
        Controls.Add(_lblToplam);

        _lblUyari.Font = new Font("Segoe UI", 9f);
        _lblUyari.BackColor = Color.Transparent;
        _lblUyari.UseMnemonic = false;
        _lblUyari.TextAlign = ContentAlignment.MiddleLeft;
        Controls.Add(_lblUyari);

        DugmeHazirla(_btnOde, "Ödeme al", Tema.AktifMavi, Tema.AktifTurkuaz, 10.5f);
        DugmeHazirla(_btnIptal, "Talebi iptal et", Tema.Kenarlik, Tema.Kenarlik, 9.5f);
        DugmeHazirla(_btnMakbuz, "Makbuzu göster", Tema.KartYesil, Tema.KartYesil, 9.5f);
        _btnOde.Click += (s, e) => Dene(OdemeAl);
        _btnIptal.Click += (s, e) => Dene(IptalEt);
        _btnMakbuz.Click += (s, e) => MakbuzIstendi?.Invoke(_detay!.MakbuzId!.Value);

        Goster(null);
    }

    /// <summary>
    /// Seçili talebi gösterir; seçim yoksa null verilir. Hata verilirse uyarı yerine kırmızı yazılır.
    /// </summary>
    public void Goster(TalepDetayi? detay, string? hata = null)
    {
        _detay = detay;

        _kalemGrid.DataSource = detay?.Kalemler.Select(k => new KalemGorunumu(k)).ToList();
        _lblToplam.Text = detay == null ? "" : "Toplam: " + UcretGorunumu.Para(detay.Satir.ToplamUsd);

        // Ödeme alabilen ama talep ödenemiyorsa nedeni turuncu yazılır
        _lblUyari.Text = hata ?? detay?.OdemeEngeli ?? "";
        _lblUyari.ForeColor = hata != null ? Tema.Hata : Tema.KartTuruncuVurgu;

        _altKontroller = [];
        GorunurYap(_btnIptal, detay?.IptalEdilebilirMi == true, 34);
        GorunurYap(_btnMakbuz, detay?.MakbuzId != null, 34);
        GorunurYap(_btnOde, detay?.OdenebilirMi == true, 40);
        GorunurYap(_lblUyari, detay != null && _lblUyari.Text != "", 48);
        GorunurYap(_lblToplam, detay != null, 28);
        _kalemGrid.Visible = detay != null;

        PerformLayout();
        Invalidate();
    }

    private void GorunurYap(Control kontrol, bool gorunsun, int yukseklik)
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

    // Hata olursa mesaj kartın altında kırmızı görünür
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
    private List<(string Etiket, string Deger)> BilgiSatirlari(TalepDetayi detay)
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

    // Kalemler tablosunun başladığı yer: başlık + durum + bilgi satırları + "Kalemler" başlığı
    private int UstYukseklik(TalepDetayi detay) => S(12 + 30 + 30 + 6 + 26) + BilgiSatirlari(detay).Count * S(20);

    protected override void OnLayout(LayoutEventArgs e)
    {
        base.OnLayout(e);

        int alt = Height - S(14);
        foreach (var (kontrol, yukseklik) in _altKontroller)
        {
            alt -= S(yukseklik);
            kontrol.SetBounds(S(16), alt, Width - S(32), S(yukseklik));
            alt -= S(8);
        }

        if (_detay != null)
        {
            int ust = UstYukseklik(_detay);
            _kalemGrid.SetBounds(S(16), ust, Width - S(32), Math.Max(S(70), alt - ust));
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        Graphics g = e.Graphics;
        if (_detay == null)
        {
            TextRenderer.DrawText(g, "Listeden bir talep seçin", _yaziFontu, ClientRectangle, Tema.YaziSoluk,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            return;
        }

        int y = S(12);
        TextRenderer.DrawText(g, _detay.Satir.TalepNo, _baslikFontu, Satir(y, 28), Tema.YaziAna, Sol);
        y += S(30);

        var (durumAdi, durumRengi) = UcretGorunumu.DurumBilgisi(_detay.Satir.Durum, _detay.Satir.SuresiDolduMu);
        Sekiller.DurumEtiketiCiz(g, durumAdi, _etiketFontu, durumRengi, Satir(y, 24), DeviceDpi / 96f);
        y += S(30);

        foreach (var (etiket, deger) in BilgiSatirlari(_detay))
        {
            Rectangle satir = Satir(y, 20);
            int etiketGenisligi = Sekiller.YaziGenisligi(g, etiket, _yaziFontu) + S(12);
            TextRenderer.DrawText(g, etiket, _yaziFontu, satir, Tema.YaziSoluk, Sol);
            TextRenderer.DrawText(g, deger, _yaziFontu,
                new Rectangle(satir.X + etiketGenisligi, satir.Y, satir.Width - etiketGenisligi, satir.Height),
                Tema.YaziAna, Sag);
            y += S(20);
        }
        y += S(6);

        TextRenderer.DrawText(g, "Kalemler (USD)", _araBaslikFontu, Satir(y, 24), Tema.Vurgu, Sol);
    }

    private Rectangle Satir(int y, int yukseklik) => new(S(16), y, Width - S(32), S(yukseklik));

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _baslikFontu.Dispose();
            _araBaslikFontu.Dispose();
            _yaziFontu.Dispose();
            _etiketFontu.Dispose();
        }
        base.Dispose(disposing);
    }
}
