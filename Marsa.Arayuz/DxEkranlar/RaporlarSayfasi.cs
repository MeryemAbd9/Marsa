using Marsa.Arayuz.Kontroller;
using Marsa.IsMantigi;
using Marsa.IsMantigi.Guvenlik;
using Marsa.IsMantigi.Servisler;
using Marsa.VeriErisim.Varliklar;

namespace Marsa.Arayuz.DxEkranlar;

/// <summary>
/// "Raporlar" sayfası (Maliye ve Müdür): üstte tarih aralığı, dört özet kartı, günlük tahsilat grafiği,
/// aralıktaki makbuzlar ve "PDF rapor al" düğmesi. Bütün sayılar RaporServisi'nden gelir; ekran hesap yapmaz.
/// </summary>
public class RaporlarSayfasi : Panel
{
    private static readonly (RaporAraligi Aralik, string Ad)[] Araliklar =
    [
        (RaporAraligi.Bugun, "Bugün"),
        (RaporAraligi.BuHafta, "Bu hafta"),
        (RaporAraligi.BuAy, "Bu ay"),
        (RaporAraligi.Ozel, "Özel aralık")
    ];

    private readonly ServisKurulumu _servisler;
    private readonly Kullanici _kullanici;

    private readonly Panel _suzgecAlani = new();
    private readonly List<YuvarlakButon> _aralikDugmeleri = [];
    private readonly TarihKutusu _txtBaslangic = new();
    private readonly TarihKutusu _txtBitis = new();
    private readonly GirisCercevesi _baslangicCercevesi;
    private readonly GirisCercevesi _bitisCercevesi;
    private readonly Label _lblTire = new() { Text = "–", TextAlign = ContentAlignment.MiddleCenter };
    private readonly YuvarlakButon _btnGoster = new();
    private readonly YuvarlakButon _btnPdf = new();

    // "YZ ile yorumla": sadece Müdür
    private const string YorumYazisi = "YZ ile yorumla";
    private readonly YuvarlakButon _btnYorum = new();
    private readonly bool _yorumYetkisi;
    private bool _yorumBekliyor;

    private readonly MesajKutusu _lblHata = new() { Tur = MesajTuru.Hata, BackColor = Tema.Zemin };
    private readonly Panel _hataAlani = new();

    private readonly TableLayoutPanel _kartAlani = new();
    private readonly IstatistikKarti _kartToplam;
    private readonly IstatistikKarti _kartGemi;
    private readonly IstatistikKarti _kartArac;
    private readonly IstatistikKarti _kartSayi;

    private readonly TahsilatGrafigiKarti _grafik = new();
    private readonly MakbuzListesiKarti _liste = new();

    private RaporAraligi _aralik = RaporAraligi.BuAy;
    private TahsilatRaporu? _rapor;

    public RaporlarSayfasi(ServisKurulumu servisler, Kullanici kullanici)
    {
        _servisler = servisler;
        _kullanici = kullanici;
        _yorumYetkisi = YetkiKontrolu.RaporuYorumlayabilir(kullanici.Rol);

        // Sayfa kaymaz: her şey pencereye sığar, sadece makbuz listesi kendi içinde kayar
        Padding = new Padding(S(16), S(16), 0, 0);

        _baslangicCercevesi = new GirisCercevesi(_txtBaslangic) { KoseYaricapi = S(10) };
        _bitisCercevesi = new GirisCercevesi(_txtBitis) { KoseYaricapi = S(10) };

        _kartToplam = YeniKart("Toplam tahsilat", "\uE8C7", Tema.KartYesil, Tema.KartYesilVurgu);
        _kartGemi = YeniKart("Gemi tahsilatı", "\uE7E3", Tema.KartMor, Tema.KartMorVurgu);
        _kartArac = YeniKart("Araç tahsilatı", "\uE804", Tema.KartMavi, Tema.KartMaviVurgu);
        _kartSayi = YeniKart("Makbuz sayısı", "\uE8A5", Tema.KartTuruncu, Tema.KartTuruncuVurgu);

        // Dock sırası: önce Fill, sonra üstten alta doğru ters sırayla
        IcerikAlaniniKur();
        KartlariKur();
        HataAlaniniKur();
        SuzgecleriKur();

        _liste.OnizlemeIstendi += MakbuzuOnizle;
        AralikDugmeleriniBoya();
    }

    /// <summary>Seçili aralığın raporunu yeniden okur (sayfa her açıldığında).</summary>
    public void Yenile() => Dene(RaporuYukle);

    // Ekran ölçeğine (DPI) göre piksel değeri
    private int S(int deger) => (int)Math.Round(deger * DeviceDpi / 96f);

    // ---------- Kurulum ----------

    // Solda grafik (%55), sağda makbuz listesi (%45)
    private void IcerikAlaniniKur()
    {
        var alan = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1 };
        alan.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 55));
        alan.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 45));
        alan.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        Controls.Add(alan);

        _grafik.Dock = DockStyle.Fill;
        _grafik.KoseYaricapi = S(16);
        _grafik.Margin = new Padding(0, 0, S(16), S(16));
        alan.Controls.Add(_grafik, 0, 0);

        _liste.Dock = DockStyle.Fill;
        _liste.KoseYaricapi = S(16);
        _liste.Margin = new Padding(0, 0, 0, S(16));
        alan.Controls.Add(_liste, 1, 0);
    }

    // Dört özet kartı yan yana, eşit genişlikte
    private void KartlariKur()
    {
        _kartAlani.Dock = DockStyle.Top;
        _kartAlani.Height = S(112);
        _kartAlani.ColumnCount = 4;
        _kartAlani.RowCount = 1;
        for (int i = 0; i < 4; i++)
        {
            _kartAlani.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25));
        }
        _kartAlani.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        Controls.Add(_kartAlani);

        IstatistikKarti[] kartlar = [_kartToplam, _kartGemi, _kartArac, _kartSayi];
        for (int i = 0; i < kartlar.Length; i++)
        {
            // Son kartın sağında boşluk olmaz (sayfanın sağ kenarı)
            kartlar[i].Margin = new Padding(0, 0, i == kartlar.Length - 1 ? 0 : S(16), S(16));
            _kartAlani.Controls.Add(kartlar[i], i, 0);
        }
    }

    private IstatistikKarti YeniKart(string baslik, string ikon, Color kartRengi, Color vurguRengi) => new()
    {
        Dock = DockStyle.Fill,
        KoseYaricapi = S(16),
        Baslik = baslik,
        Deger = "–",
        Ikon = ikon,
        IkonFontu = GirisFormu.IkonFontu(16f),
        KartRengi = kartRengi,
        VurguRengi = vurguRengi
    };

    private void HataAlaniniKur()
    {
        // Kırmızı mesaj kutusu; altında boşluk kalsın diye bir kenar payı paneli içinde durur
        _lblHata.Dock = DockStyle.Fill;
        _hataAlani.Dock = DockStyle.Top;
        _hataAlani.Padding = new Padding(0, 0, 0, S(12));
        _hataAlani.Visible = false;
        _hataAlani.Controls.Add(_lblHata);
        Controls.Add(_hataAlani);
    }

    // Aralık düğmeleri solda, özel aralığın tarih kutuları yanlarında, "PDF rapor al" sağda
    private void SuzgecleriKur()
    {
        _suzgecAlani.Dock = DockStyle.Top;
        _suzgecAlani.Height = S(54);
        Controls.Add(_suzgecAlani);

        foreach (var (aralik, ad) in Araliklar)
        {
            var dugme = new YuvarlakButon { Text = ad, Font = new Font("Segoe UI Semibold", 10f), KoseYaricapi = S(16) };
            dugme.Click += (s, e) => AralikSec(aralik);
            _aralikDugmeleri.Add(dugme);
            _suzgecAlani.Controls.Add(dugme);
        }

        _lblTire.ForeColor = Tema.YaziSoluk;
        _lblTire.Font = new Font("Segoe UI", 11f);
        _suzgecAlani.Controls.AddRange([_baslangicCercevesi, _lblTire, _bitisCercevesi]);

        // Tarih kutusunda Enter'a basınca da rapor gösterilir
        foreach (TarihKutusu kutu in new[] { _txtBaslangic, _txtBitis })
        {
            kutu.KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Enter)
                {
                    e.SuppressKeyPress = true;
                    Yenile();
                }
            };
        }

        DugmeHazirla(_btnGoster, "Göster", Tema.AktifMavi, Tema.AktifTurkuaz);
        _btnGoster.Click += (s, e) => Yenile();

        DugmeHazirla(_btnPdf, "PDF rapor al", Tema.KartYesil, Tema.KartYesil);
        _btnPdf.Click += (s, e) => Dene(PdfRaporAl);

        DugmeHazirla(_btnYorum, YorumYazisi, Tema.KartMor, Tema.AktifTurkuaz);
        _btnYorum.Visible = _yorumYetkisi;
        _btnYorum.Click += (s, e) => RaporuYorumla();

        _suzgecAlani.Layout += (s, e) => SuzgecleriYerlestir();
    }

    private void DugmeHazirla(YuvarlakButon dugme, string metin, Color renk1, Color renk2)
    {
        dugme.Text = metin;
        dugme.Renk1 = renk1;
        dugme.Renk2 = renk2;
        dugme.KoseYaricapi = S(10);
        dugme.Font = new Font("Segoe UI Semibold", 10f);
        _suzgecAlani.Controls.Add(dugme);
    }

    // Özel aralık kutuları aynı satıra sığmazsa ikinci satıra geçer (dar pencere)
    private void SuzgecleriYerlestir()
    {
        int y = S(4);
        int yukseklik = S(36);
        int x = 0;
        foreach (YuvarlakButon dugme in _aralikDugmeleri)
        {
            int genislik = TextRenderer.MeasureText(dugme.Text, dugme.Font).Width + S(28);
            dugme.SetBounds(x, y, genislik, yukseklik);
            x += genislik + S(8);
        }

        int pdfGenisligi = S(150);
        _btnPdf.SetBounds(_suzgecAlani.Width - pdfGenisligi, y, pdfGenisligi, yukseklik);

        // "YZ ile yorumla" PDF düğmesinin solunda; özel aralık kutuları bunun soluna sığmalı
        int sagDugmelerSolu = _btnPdf.Left;
        if (_yorumYetkisi)
        {
            int yorumGenisligi = S(150);
            _btnYorum.SetBounds(_btnPdf.Left - S(10) - yorumGenisligi, y, yorumGenisligi, yukseklik);
            sagDugmelerSolu = _btnYorum.Left;
        }

        bool ozel = _aralik == RaporAraligi.Ozel;
        int kutuGenisligi = S(122);
        int tireGenisligi = S(22);
        int gosterGenisligi = S(84);
        int grupGenisligi = 2 * kutuGenisligi + tireGenisligi + S(8) + gosterGenisligi;

        int grupX = x + S(8);
        int grupY = y;
        if (ozel && grupX + grupGenisligi > sagDugmelerSolu - S(16))
        {
            grupX = 0;
            grupY = y + yukseklik + S(10);
        }

        _baslangicCercevesi.SetBounds(grupX, grupY, kutuGenisligi, yukseklik);
        _lblTire.SetBounds(grupX + kutuGenisligi, grupY, tireGenisligi, yukseklik);
        _bitisCercevesi.SetBounds(grupX + kutuGenisligi + tireGenisligi, grupY, kutuGenisligi, yukseklik);
        _btnGoster.SetBounds(_bitisCercevesi.Right + S(8), grupY, gosterGenisligi, yukseklik);
        foreach (Control kontrol in new Control[] { _baslangicCercevesi, _lblTire, _bitisCercevesi, _btnGoster })
        {
            kontrol.Visible = ozel;
        }

        int gereken = (ozel ? grupY : y) + yukseklik + S(14);
        if (_suzgecAlani.Height != gereken)
        {
            _suzgecAlani.Height = gereken;
        }
    }

    // ---------- Aralık ve rapor ----------

    private void AralikSec(RaporAraligi aralik)
    {
        // Özel aralığa geçince kutular ekrandaki raporun aralığıyla dolu gelir; kullanıcı değiştirip "Göster"e basar
        if (aralik == RaporAraligi.Ozel && _rapor != null)
        {
            _txtBaslangic.Tarih = _rapor.Baslangic;
            _txtBitis.Tarih = _rapor.Bitis;
        }

        _aralik = aralik;
        AralikDugmeleriniBoya();
        _suzgecAlani.PerformLayout();
        Yenile();

        if (aralik == RaporAraligi.Ozel)
        {
            _txtBaslangic.Focus();
        }
    }

    private void AralikDugmeleriniBoya()
    {
        for (int i = 0; i < Araliklar.Length; i++)
        {
            bool secili = Araliklar[i].Aralik == _aralik;
            YuvarlakButon dugme = _aralikDugmeleri[i];
            dugme.Renk1 = secili ? Tema.AktifMavi : Tema.PanelZemini;
            dugme.Renk2 = secili ? Tema.AktifTurkuaz : Tema.PanelZemini;
            dugme.ForeColor = secili ? Tema.YaziAna : Tema.YaziSoluk;
            dugme.Invalidate();
        }
    }

    private void RaporuYukle()
    {
        bool ozel = _aralik == RaporAraligi.Ozel;
        var (baslangic, bitis) = RaporServisi.AralikHesapla(_aralik, DateTime.Now,
            ozel ? _txtBaslangic.Tarih : null, ozel ? _txtBitis.Tarih : null);
        TahsilatRaporu rapor = _servisler.RaporServisi.TahsilatRaporuGetir(_kullanici, baslangic, bitis);

        _rapor = rapor;
        KartDegeri(_kartToplam, UcretGorunumu.Para(rapor.ToplamUsd));
        KartDegeri(_kartGemi, UcretGorunumu.Para(rapor.GemiUsd));
        KartDegeri(_kartArac, UcretGorunumu.Para(rapor.AracUsd));
        KartDegeri(_kartSayi, rapor.MakbuzSayisi.ToString("N0", UcretGorunumu.Turkce));
        _grafik.Goster(rapor);
        _liste.Goster(rapor.Makbuzlar, _liste.SeciliMakbuz?.Id, hicMakbuzYok: false, bosYazi: "Bu aralıkta makbuz yok");
    }

    private static void KartDegeri(IstatistikKarti kart, string deger)
    {
        kart.Deger = deger;
        kart.Invalidate();
    }

    // Ekrandaki raporun aynısı yazdırılır (aralık, özet, makbuzlar)
    private void PdfRaporAl()
    {
        if (_rapor == null)
        {
            throw new InvalidOperationException("Önce bir rapor gösterin.");
        }
        MakbuzYazdirma.RaporuOnizle(_rapor, _kullanici.AdSoyad);
    }

    // Listede makbuza çift tıklanınca makbuzun kendisi açılır
    private void MakbuzuOnizle(int makbuzId)
    {
        Dene(() => MakbuzYazdirma.Onizle(_servisler.TahsilatServisi.MakbuzBelgesiGetir(_kullanici, makbuzId)));
    }

    // Ekrandaki rapor için yapay zekâdan kısa değerlendirme ister (sadece Müdür).
    // Sayıları program hesaplar (AsistanServisi); beklerken ekran donmaz, düğme "Yorumlanıyor…" olur.
    private async void RaporuYorumla()
    {
        if (_yorumBekliyor)
        {
            return;
        }
        if (_rapor == null)
        {
            HataGoster("Önce bir rapor gösterin.");
            return;
        }

        TahsilatRaporu rapor = _rapor;
        _yorumBekliyor = true;
        _btnYorum.Text = "Yorumlanıyor…";
        _btnYorum.Invalidate();
        _hataAlani.Visible = false;

        try
        {
            string yorum = await _servisler.AsistanServisi.RaporuYorumlaAsync(_kullanici, rapor.Baslangic, rapor.Bitis);
            if (IsDisposed)
            {
                return;
            }
            using var pencere = new YzYorumPenceresi("Tahsilat raporu: " + UcretGorunumu.Aralik(rapor.Baslangic, rapor.Bitis),
                yorum, _servisler.AsistanServisi.IstemciAdi);
            pencere.ShowDialog(FindForm());
        }
        catch (Exception ex)
        {
            // Anahtar yok, internet yok, Ollama kapalı...: program çökmez, mesaj görünür
            if (!IsDisposed)
            {
                HataGoster("Yapay zekâ yorumu alınamadı: " + ex.Message);
            }
        }
        finally
        {
            _yorumBekliyor = false;
            if (!IsDisposed)
            {
                _btnYorum.Text = YorumYazisi;
                _btnYorum.Invalidate();
            }
        }
    }

    // Hata olursa uygulama kapanmaz, mesaj süzgeçlerin altında görünür (ekrandaki eski rapor kalır)
    private void Dene(Action islem)
    {
        try
        {
            _hataAlani.Visible = false;
            islem();
        }
        catch (Exception ex)
        {
            HataGoster("İşlem yapılamadı: " + ex.Message);
        }
    }

    private void HataGoster(string mesaj)
    {
        _lblHata.Text = mesaj;
        int genislik = Math.Max(S(300), ClientSize.Width - Padding.Horizontal);
        _hataAlani.Height = _lblHata.GerekenYukseklik(genislik) + _hataAlani.Padding.Vertical;
        _hataAlani.Visible = true;
    }
}
