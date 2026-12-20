using System.Globalization;
using Marsa.IsMantigi;
using Marsa.IsMantigi.Guvenlik;
using Marsa.IsMantigi.Hesaplama;
using Marsa.IsMantigi.Servisler;
using Marsa.VeriErisim.Varliklar;

namespace Marsa.Arayuz.Kontroller;

/// <summary>
/// Seçili geminin bilgileri, dört adımı, ücret dökümü ve sıradaki işlemin düğmesi.
/// </summary>
public class GemiDetayKarti : YuvarlakPanel
{
    private const TextFormatFlags Sol = TextFormatFlags.Left | TextFormatFlags.VerticalCenter
                                      | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis;
    private const TextFormatFlags Sag = TextFormatFlags.Right | TextFormatFlags.VerticalCenter
                                      | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis;

    private static readonly CultureInfo Turkce = CultureInfo.GetCultureInfo("tr-TR");

    private readonly ServisKurulumu _servisler;
    private readonly Kullanici _kullanici;

    private readonly Font _baslikFontu = new("Segoe UI", 13f, FontStyle.Bold);
    private readonly Font _araBaslikFontu = new("Segoe UI Semibold", 10f);
    private readonly Font _yaziFontu = new("Segoe UI", 9.5f);
    private readonly Font _etiketFontu = new("Segoe UI Semibold", 8.5f);

    private readonly Label _lblBilgi = new();
    private readonly ZamanKutusu _zaman = new();
    private readonly GirisCercevesi _zamanCercevesi;
    private readonly YuvarlakButon _btnIslem = new();
    private readonly YuvarlakButon _btnDuzelt = new();

    // Görünecek kontroller alttan yukarıya sırayla (Visible, sayfa gizliyken hep false okunur)
    private List<(Control Kontrol, int Yukseklik)> _altKontroller = [];
    private GemiDetayi? _detay;

    /// <summary>Bir işlem başarıyla yapılınca çalışır; sayfa kendini yeniler.</summary>
    public event EventHandler? IslemYapildi;

    /// <summary>"Bilgileri düzelt" düğmesine basılınca çalışır.</summary>
    public event Action<GemiDetayi>? DuzeltmeIstendi;

    public GemiDetayKarti(ServisKurulumu servisler, Kullanici kullanici)
    {
        _servisler = servisler;
        _kullanici = kullanici;
        DolguRengi = Tema.PanelZemini;
        KenarRengi = Tema.Kenarlik;

        _lblBilgi.Font = new Font("Segoe UI", 9f);
        _lblBilgi.BackColor = Color.Transparent;
        _lblBilgi.UseMnemonic = false;
        _lblBilgi.TextAlign = ContentAlignment.BottomLeft;
        Controls.Add(_lblBilgi);

        _zamanCercevesi = new GirisCercevesi(_zaman) { KoseYaricapi = S(10) };
        Controls.Add(_zamanCercevesi);

        _btnIslem.Renk1 = Tema.AktifMavi;
        _btnIslem.Renk2 = Tema.AktifTurkuaz;
        _btnIslem.KoseYaricapi = S(10);
        _btnIslem.Font = new Font("Segoe UI Semibold", 10.5f);
        _btnIslem.Click += BtnIslem_Click;
        Controls.Add(_btnIslem);

        _btnDuzelt.Text = "Bilgileri düzelt";
        _btnDuzelt.Renk1 = Tema.Kenarlik;
        _btnDuzelt.Renk2 = Tema.Kenarlik;
        _btnDuzelt.KoseYaricapi = S(10);
        _btnDuzelt.Font = new Font("Segoe UI Semibold", 9.5f);
        _btnDuzelt.Click += (s, e) => DuzeltmeIstendi?.Invoke(_detay!);
        Controls.Add(_btnDuzelt);

        Goster(null);
    }

    /// <summary>Seçili gemiyi gösterir; seçim yoksa null verilir.</summary>
    public void Goster(GemiDetayi? detay)
    {
        _detay = detay;
        _zaman.Zaman = DateTime.Now;

        bool kaydeder = YetkiKontrolu.GemiKaydiYapabilir(_kullanici.Rol);
        bool talepCikarir = YetkiKontrolu.TalepCikarabilir(_kullanici.Rol);

        // Sadece sıradaki adımın düğmesi ve sadece yetkisi olana görünür
        string islemAdi = detay?.Satir.Asama switch
        {
            GemiAsamasi.BosaltmaSuruyor when kaydeder => "Boşaltma bitti",
            GemiAsamasi.TalepGerekli when talepCikarir => detay!.Borc!.Odenen > 0 ? "Fark için talep çıkar" : "Ödeme talebi çıkar",
            GemiAsamasi.OdemeBekliyor when talepCikarir => "Talebi iptal et",
            GemiAsamasi.AyrilisaHazir when kaydeder => "Gemi ayrıldı",
            _ => ""
        };
        bool zamanGerekli = kaydeder && detay?.Satir.Asama is GemiAsamasi.BosaltmaSuruyor or GemiAsamasi.AyrilisaHazir;

        _btnIslem.Text = islemAdi;
        _btnIslem.Invalidate();
        BilgiYaz(detay == null ? "" : SiradakiAdim(detay), Tema.YaziSoluk);

        _altKontroller = [];
        GorunurYap(_btnDuzelt, kaydeder && detay?.DuzeltilebilirMi == true, 32);
        GorunurYap(_btnIslem, islemAdi != "", 40);
        GorunurYap(_zamanCercevesi, zamanGerekli, 36);
        GorunurYap(_lblBilgi, detay != null, 36);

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

    private void BilgiYaz(string metin, Color renk)
    {
        _lblBilgi.Text = metin;
        _lblBilgi.ForeColor = renk;
    }

    private static string SiradakiAdim(GemiDetayi detay)
    {
        switch (detay.Satir.Asama)
        {
            case GemiAsamasi.BosaltmaSuruyor:
                return "Sıradaki adım: boşaltma bitiş zamanı (Rıhtım gözetmeni).";

            case GemiAsamasi.TalepGerekli:
                return detay.Borc!.Odenen > 0
                    ? "Ödemeden sonra ücret arttı. Sıradaki adım: fark için talep (Saha sorumlusu)."
                    : "Sıradaki adım: ödeme talebi (Saha sorumlusu).";

            case GemiAsamasi.OdemeBekliyor:
                OdemeTalebi talep = detay.Borc!.BekleyenTalep!;
                bool ucretDegisti = Math.Round(talep.ToplamUsd, 2, MidpointRounding.AwayFromZero) != detay.Borc.Kalan;
                return ucretDegisti
                    ? $"{talep.TalepNo}: {Para(talep.ToplamUsd)}. Ücret arttı; talebi iptal edip yenisini çıkarın."
                    : $"{talep.TalepNo}: {Para(talep.ToplamUsd)} ödeme bekliyor (Maliye).";

            case GemiAsamasi.AyrilisaHazir:
                return "Ücret ödendi. Sıradaki adım: ayrılış zamanı (Rıhtım gözetmeni).";

            default:
                return "Geminin bütün işlemleri tamamlandı.";
        }
    }

    private void BtnIslem_Click(object? sender, EventArgs e)
    {
        if (_detay == null)
        {
            return;
        }

        try
        {
            if (IslemiYap(_detay))
            {
                IslemYapildi?.Invoke(this, EventArgs.Empty);
            }
        }
        catch (Exception ex)
        {
            BilgiYaz(ex.Message, Tema.Hata);
        }
    }

    // Kullanıcı onay penceresinde vazgeçerse false döner
    private bool IslemiYap(GemiDetayi detay)
    {
        int id = detay.Satir.Id;
        switch (detay.Satir.Asama)
        {
            case GemiAsamasi.BosaltmaSuruyor:
                DateTime bitis = _zaman.Zaman;
                if (!OnayAl($"Boşaltma bitişi {Tarih(bitis)} olarak kaydedilecek."))
                {
                    return false;
                }
                _servisler.GemiServisi.BosaltmaBitti(_kullanici, id, bitis);
                return true;

            case GemiAsamasi.TalepGerekli:
                _servisler.OdemeTalebiServisi.GemiIcinOlustur(_kullanici, id);
                return true;

            case GemiAsamasi.OdemeBekliyor:
                OdemeTalebi talep = detay.Borc!.BekleyenTalep!;
                if (!OnayAl($"{talep.TalepNo} numaralı talep iptal edilecek."))
                {
                    return false;
                }
                _servisler.OdemeTalebiServisi.IptalEt(_kullanici, talep.Id);
                return true;

            case GemiAsamasi.AyrilisaHazir:
                DateTime ayrilis = _zaman.Zaman;
                if (!OnayAl($"Ayrılış {Tarih(ayrilis)} olarak kaydedilecek."))
                {
                    return false;
                }
                _servisler.GemiServisi.Ayrildi(_kullanici, id, ayrilis);
                return true;

            default:
                return false;
        }
    }

    private bool OnayAl(string metin)
    {
        return MessageBox.Show(FindForm(), metin + "\nBu işlem geri alınamaz. Devam edilsin mi?", "Marsa",
            MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes;
    }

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
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        Graphics g = e.Graphics;
        if (_detay == null)
        {
            TextRenderer.DrawText(g, "Listeden bir gemi seçin", _yaziFontu, ClientRectangle, Tema.YaziSoluk,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            return;
        }

        int y = S(12);
        TextRenderer.DrawText(g, _detay.Satir.Ad, _baslikFontu, Satir(y, 28), Tema.YaziAna, Sol);
        y += S(30);

        var (asamaAdi, asamaRengi) = GemiGorunumu.AsamaBilgisi(_detay.Satir.Asama);
        Sekiller.DurumEtiketiCiz(g, asamaAdi, _etiketFontu, asamaRengi, Satir(y, 24), DeviceDpi / 96f);
        y += S(30);

        BilgiSatiri(g, ref y, "Sefer no", _detay.Satir.SeferNo);
        BilgiSatiri(g, ref y, "Rıhtım", _detay.Satir.RihtimNo.ToString());
        BilgiSatiri(g, ref y, "Acente", _detay.Satir.AcenteAdi);
        BilgiSatiri(g, ref y, "Boş ağırlık", _detay.Bilgi.BosAgirlikTon.ToString("#,0.####", Turkce) + " ton");
        y += S(6);

        AdimlariCiz(g, ref y, _detay);
        y += S(6);
        UcretiCiz(g, ref y, _detay);
    }

    private Rectangle Satir(int y, int yukseklik) => new(S(16), y, Width - S(32), S(yukseklik));

    // Etiket solda, değer sağda
    private void BilgiSatiri(Graphics g, ref int y, string etiket, string deger, Color? renk = null)
    {
        Rectangle satir = Satir(y, 20);
        int etiketGenisligi = Sekiller.YaziGenisligi(g, etiket, _yaziFontu) + S(8);
        TextRenderer.DrawText(g, etiket, _yaziFontu, satir, Tema.YaziSoluk, Sol);
        TextRenderer.DrawText(g, deger, _yaziFontu,
            new Rectangle(satir.X + etiketGenisligi, satir.Y, satir.Width - etiketGenisligi, satir.Height),
            renk ?? Tema.YaziAna, Sag);
        y += S(20);
    }

    // Yapılan adımın noktası dolu, sıradakilerin içi boştur
    private void AdimlariCiz(Graphics g, ref int y, GemiDetayi detay)
    {
        bool odendi = detay.Satir.Asama is GemiAsamasi.AyrilisaHazir or GemiAsamasi.Ayrildi;
        (string Ad, bool Bitti, string Bilgi)[] adimlar =
        [
            ("Yanaştı", true, Tarih(detay.Bilgi.YanasmaZamani)),
            ("Boşaltma bitti", detay.BosaltmaBitisZamani != null, Tarih(detay.BosaltmaBitisZamani)),
            ("Ücret ödendi", odendi, odendi ? Para(detay.Borc!.Odenen) : "-"),
            ("Ayrıldı", detay.AyrilisZamani != null, Tarih(detay.AyrilisZamani))
        ];

        int x = S(16);
        int cap = S(10);
        int satirYuksekligi = S(23);
        int orta = satirYuksekligi / 2;

        using var cizgi = new Pen(Tema.Kenarlik, S(2));
        g.DrawLine(cizgi, x + cap / 2, y + orta, x + cap / 2, y + orta + satirYuksekligi * (adimlar.Length - 1));

        using var dolu = new SolidBrush(Tema.Radar);
        using var bos = new SolidBrush(Tema.PanelZemini);
        using var kenar = new Pen(Tema.YaziSoluk, 1.5f);
        foreach (var (ad, bitti, bilgi) in adimlar)
        {
            var nokta = new Rectangle(x, y + orta - cap / 2, cap, cap);
            g.FillEllipse(bitti ? dolu : bos, nokta);
            if (!bitti)
            {
                g.DrawEllipse(kenar, nokta);
            }

            var yazi = new Rectangle(x + S(20), y, Width - S(36) - x, satirYuksekligi);
            TextRenderer.DrawText(g, ad, _yaziFontu, yazi, bitti ? Tema.YaziAna : Tema.YaziSoluk, Sol);
            TextRenderer.DrawText(g, bilgi, _yaziFontu, yazi, Tema.YaziSoluk, Sag);
            y += satirYuksekligi;
        }
    }

    private void UcretiCiz(Graphics g, ref int y, GemiDetayi detay)
    {
        string baslik = detay.AyrilisZamani == null ? "Rıhtım ücreti (şu ana kadar)" : "Rıhtım ücreti";
        TextRenderer.DrawText(g, baslik, _araBaslikFontu, Satir(y, 24), Tema.Vurgu, Sol);
        y += S(24);

        if (detay.Borc == null)
        {
            TextRenderer.DrawText(g, "Boşaltma bitince hesaplanır.", _yaziFontu, Satir(y, 20), Tema.YaziSoluk, Sol);
            return;
        }

        RihtimUcretiSonucu ucret = detay.Borc.Ucret;
        string gecikme = ucret.GecikmeGunu > 0
            ? $"Gecikme ({ucret.GecikmeGunu} gün ×{ucret.Carpan.ToString("0.##", Turkce)})"
            : "Gecikme";

        BilgiSatiri(g, ref y, $"Boşaltma ({ucret.BosaltmaGunu} gün)", Para(ucret.BosaltmaUcreti));
        BilgiSatiri(g, ref y, gecikme, Para(ucret.GecikmeUcreti));
        BilgiSatiri(g, ref y, "Toplam", Para(ucret.Toplam));
        BilgiSatiri(g, ref y, "Ödenen", Para(detay.Borc.Odenen));
        BilgiSatiri(g, ref y, "Kalan", Para(detay.Borc.Kalan), detay.Borc.Kalan > 0 ? Tema.KartTuruncuVurgu : Tema.Radar);
    }

    private static string Para(decimal tutar) => tutar.ToString("N2", Turkce) + " USD";

    private static string Tarih(DateTime? zaman) =>
        zaman?.ToString("dd.MM.yyyy HH:mm", CultureInfo.InvariantCulture) ?? "-";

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
