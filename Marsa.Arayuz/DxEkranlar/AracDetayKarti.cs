using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Views.Grid;
using Marsa.Arayuz.Kontroller;
using Marsa.IsMantigi;
using Marsa.IsMantigi.Servisler;
using Marsa.VeriErisim.Enumlar;
using Marsa.VeriErisim.Varliklar;

namespace Marsa.Arayuz.DxEkranlar;

/// <summary>
/// Seçili aracın bilgileri, bugünkü (çıktıysa çıkıştaki) ücreti ve rolüne göre düğmeler:
/// "Ödeme talebi çıkar", "Çıkış yap", "Limana devret", "Bilgileri düzelt".
/// Hangi düğmenin görüneceğine iş mantığı (AracServisi.DetayGetir) karar verir.
/// </summary>
public class AracDetayKarti : YuvarlakPanel
{
    private const TextFormatFlags Sol = TextFormatFlags.Left | TextFormatFlags.VerticalCenter
                                      | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis;
    private const TextFormatFlags Sag = TextFormatFlags.Right | TextFormatFlags.VerticalCenter
                                      | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis;

    private const int BilgiSatiri = 19;
    private const int KalemSatiri = 26;

    private readonly ServisKurulumu _servisler;
    private readonly Kullanici _kullanici;

    private readonly Font _baslikFontu = new("Segoe UI", 13f, FontStyle.Bold);
    private readonly Font _araBaslikFontu = new("Segoe UI Semibold", 10f);
    private readonly Font _yaziFontu = new("Segoe UI", 9f);
    private readonly Font _toplamFontu = new("Segoe UI Semibold", 10.5f);
    private readonly Font _etiketFontu = new("Segoe UI Semibold", 8.5f);

    private readonly GridControl _kalemGrid;
    private readonly Label _lblBilgi = new();
    private readonly ZamanKutusu _zaman = new();
    private readonly GirisCercevesi _zamanCercevesi;
    private readonly YuvarlakButon _btnTalep = new();
    private readonly YuvarlakButon _btnCikis = new();
    private readonly YuvarlakButon _btnDevret = new();
    private readonly YuvarlakButon _btnDuzelt = new();

    // Görünecek alt kontroller alttan yukarıya sırayla (Visible, sayfa gizliyken hep false okunur)
    private List<(Control Kontrol, int Yukseklik)> _altKontroller = [];
    private int _toplamUst;

    /// <summary>Gösterilen araç; seçim yoksa null.</summary>
    public AracDetayi? Detay { get; private set; }

    /// <summary>Talep çıktı, araç çıktı veya devredildi: sayfa yenilenir ve mesaj gösterilir.</summary>
    public event Action<string>? IslemYapildi;

    /// <summary>"Bilgileri düzelt" düğmesine basıldı.</summary>
    public event Action<AracDetayi>? DuzeltIstendi;

    /// <summary>Kalemler grid'ine verilen satır.</summary>
    public sealed record KalemGorunumu(KalemSatiri Kalem)
    {
        public string Aciklama => Kalem.Aciklama;
        public string Miktar => Kalem.Miktar.ToString(UcretGorunumu.Turkce);
        public string Tutar => Kalem.TutarUsd.ToString("N2", UcretGorunumu.Turkce);
    }

    public AracDetayKarti(ServisKurulumu servisler, Kullanici kullanici)
    {
        _servisler = servisler;
        _kullanici = kullanici;
        DolguRengi = Tema.PanelZemini;
        KenarRengi = Tema.Kenarlik;

        GridView gorunum;
        (_kalemGrid, gorunum) = DxTema.YeniGrid(DeviceDpi, 9f);
        _kalemGrid.Dock = DockStyle.None;
        gorunum.RowHeight = S(KalemSatiri);
        gorunum.ColumnPanelRowHeight = S(KalemSatiri);
        DxTema.SutunEkle(gorunum, nameof(KalemGorunumu.Aciklama), "Kalem", 170);
        DxTema.SutunEkle(gorunum, nameof(KalemGorunumu.Miktar), "Gün", 40, sagaYasli: true, ornekMetin: "000");
        DxTema.SutunEkle(gorunum, nameof(KalemGorunumu.Tutar), "Tutar", 80, sagaYasli: true, ornekMetin: "0.000,00");
        Controls.Add(_kalemGrid);

        _lblBilgi.Font = new Font("Segoe UI", 9f);
        _lblBilgi.BackColor = Color.Transparent;
        _lblBilgi.UseMnemonic = false;
        _lblBilgi.TextAlign = ContentAlignment.MiddleLeft;
        Controls.Add(_lblBilgi);

        _zamanCercevesi = new GirisCercevesi(_zaman) { KoseYaricapi = S(10) };
        Controls.Add(_zamanCercevesi);

        DugmeHazirla(_btnTalep, "Ödeme talebi çıkar", Tema.AktifMavi, Tema.AktifTurkuaz, 10.5f);
        DugmeHazirla(_btnCikis, "Çıkış yap", Tema.AktifMavi, Tema.AktifTurkuaz, 10.5f);
        DugmeHazirla(_btnDevret, "Limana devret", Tema.KartMor, Tema.KartMor, 10f);
        DugmeHazirla(_btnDuzelt, "Bilgileri düzelt", Tema.Kenarlik, Tema.Kenarlik, 9.5f);
        _btnTalep.Click += (s, e) => Dene(TalepCikar);
        _btnCikis.Click += (s, e) => Dene(CikisYap);
        _btnDevret.Click += (s, e) => Dene(LimanaDevret);
        _btnDuzelt.Click += (s, e) => DuzeltIstendi?.Invoke(Detay!);

        Goster(null);
    }

    /// <summary>
    /// Seçili aracı gösterir; seçim yoksa null verilir.
    /// Mesaj verilirse (işlem sonucu veya hata) uyarının yerine o yazılır.
    /// </summary>
    public void Goster(AracDetayi? detay, string? mesaj = null, bool hataMi = false)
    {
        Detay = detay;

        bool ucretVar = detay?.ToplamUsd != null;
        _kalemGrid.DataSource = ucretVar ? detay!.Kalemler.Select(k => new KalemGorunumu(k)).ToList() : null;
        _kalemGrid.Visible = ucretVar;

        bool talep = detay?.TalepCikarilabilirMi == true;
        bool cikis = detay?.CikisYapilabilirMi == true;
        bool devir = detay?.DevredilebilirMi == true;
        bool duzelt = detay?.DuzeltilebilirMi == true;

        // Mesaj yoksa: önce iş mantığının uyarısı; hiç düğme yoksa kullanıcının yapamadığı işlemin nedeni
        string? bilgi = mesaj ?? detay?.Uyari;
        if (bilgi == null && detay != null && !(talep || cikis || devir || duzelt) && !BittiMi(detay))
        {
            bilgi = new[] { detay.TalepEngeli, detay.CikisEngeli, detay.DevirEngeli, detay.DuzeltmeEngeli }
                .FirstOrDefault(e => e != null);
        }
        _lblBilgi.Text = bilgi ?? "";
        _lblBilgi.ForeColor = hataMi ? Tema.Hata : mesaj != null ? Tema.Radar : Tema.KartTuruncuVurgu;

        if (cikis)
        {
            _zaman.Zaman = DateTime.Now;
        }

        _altKontroller = [];
        GorunurYap(_btnDuzelt, duzelt, 34);
        GorunurYap(_btnDevret, devir, 40);
        GorunurYap(_btnCikis, cikis, 40);
        GorunurYap(_zamanCercevesi, cikis, 36);
        GorunurYap(_btnTalep, talep, 40);
        GorunurYap(_lblBilgi, _lblBilgi.Text != "", 48);

        PerformLayout();
        Invalidate();
    }

    // Çıkmış veya devredilmiş araçta yapılacak işlem kalmaz; nedenini yazmaya gerek yok (etiket zaten söyler)
    private static bool BittiMi(AracDetayi detay) =>
        detay.Satir.Durum is AracDurumu.Cikti or AracDurumu.LimanaDevredildi;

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

    // ---------- İşlemler ----------

    // Talep geri alınabilir (iptal edilir), bu yüzden onay sorulmaz
    private void TalepCikar()
    {
        OdemeTalebi talep = _servisler.OdemeTalebiServisi.AracIcinOlustur(_kullanici, Detay!.Satir.SasiNo);
        IslemYapildi?.Invoke($"{talep.TalepNo} numaralı talep çıkarıldı ({UcretGorunumu.Para(talep.ToplamUsd)}). " +
                             "Bugün ödenmesi gerekir.");
    }

    private void CikisYap()
    {
        DateTime zaman = _zaman.Zaman;
        string sasiNo = Detay!.Satir.SasiNo;
        if (!OnayAl($"{sasiNo} şasi numaralı araç {UcretGorunumu.Tarih(zaman)} zamanında sahadan çıkacak."))
        {
            return;
        }

        _servisler.AracServisi.CikisYap(_kullanici, sasiNo, zaman);
        IslemYapildi?.Invoke("Araç çıkış yaptı.");
    }

    private void LimanaDevret()
    {
        string sasiNo = Detay!.Satir.SasiNo;
        if (!OnayAl($"{sasiNo} şasi numaralı araç azami saha süresini geçtiği için limana devredilecek."))
        {
            return;
        }

        _servisler.AracServisi.LimanaDevret(_kullanici, sasiNo);
        IslemYapildi?.Invoke("Araç limana devredildi.");
    }

    // Hata olursa mesaj kartın altında kırmızı görünür
    private void Dene(Action islem)
    {
        if (Detay == null)
        {
            return;
        }

        try
        {
            islem();
        }
        catch (Exception ex)
        {
            Goster(Detay, ex.Message, hataMi: true);
        }
    }

    private bool OnayAl(string metin)
    {
        return MessageBox.Show(FindForm(), metin + "\nBu işlem geri alınamaz. Devam edilsin mi?", "Marsa",
            MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes;
    }

    // ---------- Çizim ----------

    // Üstte çizilen bilgi satırları (etiket, değer)
    private static List<(string Etiket, string Deger)> BilgiSatirlari(AracDetayi detay)
    {
        AracSatiri arac = detay.Satir;
        var satirlar = new List<(string, string)>
        {
            ("Araç", AracGorunumu.AracAdi(arac.Tur, arac.Renk)),
            ("Ağırlık", AracGorunumu.Ton(arac.AgirlikTon)),
            ("Değer", UcretGorunumu.Para(arac.DegerUsd)),
            ("Boşaltma", AracGorunumu.YontemAdi(arac.BosaltmaYontemi)),
            ("Gemi", detay.GemiSeferNo.Length == 0 ? arac.GemiAdi : $"{arac.GemiAdi} (sefer {detay.GemiSeferNo})"),
            ("Tüccar", arac.TuccarAdi),
            ("Saha girişi", UcretGorunumu.Tarih(arac.SahaGirisZamani))
        };
        if (arac.SahaCikisZamani != null)
        {
            satirlar.Add(("Çıkış", UcretGorunumu.Tarih(arac.SahaCikisZamani.Value)));
        }

        string gun = $"{arac.Gun} gün";
        if (detay.AzamiSureyeKalanGun != null)
        {
            gun += $" (devre {detay.AzamiSureyeKalanGun} gün kaldı)";
        }
        satirlar.Add((arac.SahaCikisZamani == null ? "Sahada" : "Sahada kaldı", gun));

        if (detay.BekleyenTalepNo != null)
        {
            satirlar.Add(("Bekleyen talep", detay.BekleyenTalepNo));
        }
        return satirlar;
    }

    // Kalemler tablosunun başladığı yer: şasi no + durum + bilgi satırları + "Ücret" başlığı
    private int UstYukseklik(AracDetayi detay) =>
        S(12 + 30 + 30 + 6 + 26) + BilgiSatirlari(detay).Count * S(BilgiSatiri);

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

        if (Detay != null)
        {
            // Tablo bütün kalemleri kaydırmadan gösterecek yükseklikte; altına toplamlar çizilir
            int ust = UstYukseklik(Detay);
            int yukseklik = S(KalemSatiri) * (Detay.Kalemler.Count + 1) + S(2);
            _kalemGrid.SetBounds(S(16), ust, Width - S(32), yukseklik);
            _toplamUst = ust + yukseklik + S(6);
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        Graphics g = e.Graphics;
        if (Detay == null)
        {
            TextRenderer.DrawText(g, "Listeden bir araç seçin", _yaziFontu, ClientRectangle, Tema.YaziSoluk,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            return;
        }

        int y = S(12);
        TextRenderer.DrawText(g, Detay.Satir.SasiNo, _baslikFontu, Satir(y, 28), Tema.YaziAna, Sol);
        y += S(30);

        var (durumAdi, durumRengi) = AracGorunumu.DurumBilgisi(Detay.Satir.Durum, Detay.Satir.SuresiDolduMu);
        Sekiller.DurumEtiketiCiz(g, durumAdi, _etiketFontu, durumRengi, Satir(y, 24), DeviceDpi / 96f);
        y += S(30);

        foreach (var (etiket, deger) in BilgiSatirlari(Detay))
        {
            IkiYanli(g, Satir(y, BilgiSatiri), etiket, deger, _yaziFontu, Tema.YaziAna);
            y += S(BilgiSatiri);
        }
        y += S(6);

        if (Detay.ToplamUsd == null)
        {
            TextRenderer.DrawText(g, "Limana devredilen aracın ücreti istenmez.", _yaziFontu, Satir(y, 24), Tema.YaziSoluk, Sol);
            return;
        }

        string baslik = Detay.Satir.SahaCikisZamani == null ? "Bugünkü ücret (USD)" : "Çıkıştaki ücret (USD)";
        TextRenderer.DrawText(g, baslik, _araBaslikFontu, Satir(y, 24), Tema.Vurgu, Sol);

        // Tablonun altında toplam, ödenen ve kalan
        IkiYanli(g, Satir(_toplamUst, 22), "Toplam", UcretGorunumu.Para(Detay.ToplamUsd.Value), _toplamFontu, Tema.YaziAna);
        IkiYanli(g, Satir(_toplamUst + S(22), BilgiSatiri), "Ödenen", UcretGorunumu.Para(Detay.OdenenUsd), _yaziFontu, Tema.YaziAna);
        IkiYanli(g, Satir(_toplamUst + S(22 + BilgiSatiri), BilgiSatiri), "Kalan", UcretGorunumu.Para(Detay.KalanUsd), _yaziFontu,
            Detay.KalanUsd > 0 ? Tema.KartTuruncuVurgu : Tema.Radar);
    }

    // Solda soluk etiket, sağda değer
    private void IkiYanli(Graphics g, Rectangle satir, string etiket, string deger, Font font, Color degerRengi)
    {
        int etiketGenisligi = Sekiller.YaziGenisligi(g, etiket, font) + S(12);
        TextRenderer.DrawText(g, etiket, font, satir, Tema.YaziSoluk, Sol);
        TextRenderer.DrawText(g, deger, font,
            new Rectangle(satir.X + etiketGenisligi, satir.Y, satir.Width - etiketGenisligi, satir.Height), degerRengi, Sag);
    }

    private Rectangle Satir(int y, int yukseklik) => new(S(16), y, Width - S(32), S(yukseklik));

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
