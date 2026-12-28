using System.Globalization;
using System.Text;
using Marsa.IsMantigi.Guvenlik;
using Marsa.IsMantigi.Hesaplama;
using Marsa.IsMantigi.YapayZeka;
using Marsa.VeriErisim.Enumlar;
using Marsa.VeriErisim.Sabitler;
using Marsa.VeriErisim.Varliklar;

namespace Marsa.IsMantigi.Servisler;

/// <summary>
/// Yapay zekâ asistanı (Tüccar ve Müdür). SADECE OKUR, hiçbir işlem yapmaz.
/// Bütün sayıları program mevcut servislerden, kullanıcının yetkisiyle alır ve hesaplar
/// (örn. "yarın alırsam" senaryoları mevcut ücret kurallarıyla hesaplanır).
/// Yapay zekâya bu hazır sayılar "VERİ" olarak gider; yapay zekâ sadece açıklar, kendisi hesaplamaz.
/// </summary>
public class AsistanServisi
{
    /// <summary>Yapay zekâya gönderilen en fazla geçmiş mesaj sayısı (son soru dahil).</summary>
    public const int EnFazlaMesaj = 10;

    private static readonly CultureInfo Turkce = CultureInfo.GetCultureInfo("tr-TR");

    // Tüccara gösterilen senaryolar: şu an, 1 gün, 3 gün ve 7 gün sonra
    private static readonly (int Gun, string Baslik)[] SenaryoGunleri =
    [
        (0, "Bugün (şu an)"),
        (1, "Yarın (şu andan 24 saat sonra)"),
        (3, "3 gün sonra"),
        (7, "7 gün sonra")
    ];

    private readonly IYapayZekaIstemcisi _istemci;
    private readonly AracServisi _aracServisi;
    private readonly OdemeTalebiServisi _odemeTalebiServisi;
    private readonly UcretServisi _ucretServisi;
    private readonly GemiServisi _gemiServisi;
    private readonly TahsilatServisi _tahsilatServisi;
    private readonly RaporServisi _raporServisi;
    private readonly AyarServisi _ayarServisi;

    public AsistanServisi(IYapayZekaIstemcisi istemci, AracServisi aracServisi, OdemeTalebiServisi odemeTalebiServisi,
        UcretServisi ucretServisi, GemiServisi gemiServisi, TahsilatServisi tahsilatServisi, RaporServisi raporServisi,
        AyarServisi ayarServisi)
    {
        _istemci = istemci;
        _aracServisi = aracServisi;
        _odemeTalebiServisi = odemeTalebiServisi;
        _ucretServisi = ucretServisi;
        _gemiServisi = gemiServisi;
        _tahsilatServisi = tahsilatServisi;
        _raporServisi = raporServisi;
        _ayarServisi = ayarServisi;
    }

    /// <summary>Kullanılan yapay zekâ, örn. "Yerel Ollama (qwen2.5:3b)". Panelde küçük yazıyla görünür.</summary>
    public string IstemciAdi => _istemci.Ad;

    // =====================================================================
    // Sohbet
    // =====================================================================

    /// <summary>
    /// Sohbetin son mesajı (kullanıcının sorusu) için cevap ister. Veri her soruda yeniden okunur.
    /// Veri bu metodu çağıran iş parçacığında okunur; sadece yapay zekâya gidiş-dönüş beklenir.
    /// </summary>
    public Task<string> SorAsync(Kullanici kullanici, IReadOnlyList<SohbetMesaji> gecmis, CancellationToken iptal = default)
    {
        YetkiKontrolu.Dogrula(YetkiKontrolu.AsistaniKullanabilir(kullanici.Rol));

        if (gecmis.Count == 0 || !gecmis[^1].KullaniciMi || string.IsNullOrWhiteSpace(gecmis[^1].Metin))
        {
            throw new ArgumentException("Soru boş olamaz.");
        }

        string talimat = SistemTalimati(kullanici, VeriMetni(kullanici));
        List<SohbetMesaji> gonderilecek = gecmis.Skip(Math.Max(0, gecmis.Count - EnFazlaMesaj)).ToList();

        // Yapay zekâ sohbete her zaman kullanıcının mesajıyla başlamalı (Gemini kuralı)
        while (gonderilecek.Count > 0 && !gonderilecek[0].KullaniciMi)
        {
            gonderilecek.RemoveAt(0);
        }
        return _istemci.CevapAlAsync(talimat, gonderilecek, iptal);
    }

    /// <summary>
    /// Kullanıcının rolüne göre yapay zekâya gidecek veri metni (Tüccar: kendi araçları; Müdür: dikkat listeleri).
    /// Yapay zekâ kullanılamazsa müdür paneli bu metni olduğu gibi gösterir.
    /// </summary>
    public string VeriMetni(Kullanici kullanici)
    {
        YetkiKontrolu.Dogrula(YetkiKontrolu.AsistaniKullanabilir(kullanici.Rol));
        return kullanici.Rol == KullaniciRolu.Tuccar
            ? TuccarVerisi(kullanici)
            : MudurVerisi(MudurOzetiGetir(kullanici), kurallarDahil: true);
    }

    /// <summary>
    /// Müdürün dört listesi düz metin olarak (ücret kuralları olmadan).
    /// Yapay zekâ kullanılamazsa panel hazır sorularda bunu gösterir; böylece bilgi yine de görülür.
    /// </summary>
    public string MudurListeMetni(Kullanici kullanici) => MudurVerisi(MudurOzetiGetir(kullanici), kurallarDahil: false);

    // =====================================================================
    // Tüccar: kendi araçları ve senaryolar
    // =====================================================================

    /// <summary>
    /// Sahadaki aracın şu an, yarın, 3 ve 7 gün sonraki ücreti. Mevcut ücret kurallarıyla program hesaplar.
    /// Tüccar sadece kendi aracını sorabilir (AracServisi.DetayGetir yetkiyi kontrol eder).
    /// </summary>
    public List<AracSenaryosu> SenaryolariGetir(Kullanici kullanici, int aracId)
    {
        YetkiKontrolu.Dogrula(YetkiKontrolu.AsistaniKullanabilir(kullanici.Rol));
        AracDetayi detay = _aracServisi.DetayGetir(kullanici, aracId);
        if (!SahadaMi(detay.Satir.Durum))
        {
            throw new InvalidOperationException("Senaryo sadece sahadaki araç için hesaplanır.");
        }
        return Senaryolar(aracId, DateTime.Now);
    }

    private List<AracSenaryosu> Senaryolar(int aracId, DateTime simdi)
    {
        int azami = _ucretServisi.AzamiSahaGunu();
        var liste = new List<AracSenaryosu>();

        foreach (var (gun, baslik) in SenaryoGunleri)
        {
            AracBorcu borc = _odemeTalebiServisi.AracBorcuHesapla(aracId, simdi.AddDays(gun));
            AracUcretiSonucu ucret = borc.Ucret;
            liste.Add(new AracSenaryosu(baslik, ucret.SahadaKalinanGun, ucret.ArdiyeGunu, ucret.Toplam, borc.Kalan,
                ucret.SahadaKalinanGun > azami));
        }
        return liste;
    }

    private string TuccarVerisi(Kullanici tuccar)
    {
        DateTime simdi = DateTime.Now;
        List<AracSatiri> araclar = _aracServisi.AraclariGetir(tuccar);

        var metin = new StringBuilder();
        metin.AppendLine($"Şu an: {Tarih(simdi)}");
        metin.AppendLine($"Kullanıcı: {tuccar.AdSoyad} (tüccar). Sadece bu tüccarın araçları aşağıdadır.");
        metin.AppendLine($"Araç sayısı: {araclar.Count}");
        metin.AppendLine();

        if (araclar.Count == 0)
        {
            metin.AppendLine("Bu tüccarın kayıtlı aracı yok.");
        }

        foreach (AracSatiri satir in araclar)
        {
            AracDetayi detay = _aracServisi.DetayGetir(tuccar, satir.Id);
            string turRenk = string.Join(" / ", new[] { satir.Tur, satir.Renk }.Where(m => !string.IsNullOrWhiteSpace(m)));

            metin.AppendLine($"ARAÇ şasi {satir.SasiNo}" + (turRenk.Length > 0 ? $" ({turRenk})" : "") + $", gemi {satir.GemiAdi}");
            metin.AppendLine($"- Durum: {DurumAdi(satir.Durum)}");
            metin.AppendLine($"- Saha girişi: {Tarih(satir.SahaGirisZamani)}");

            if (satir.Durum == AracDurumu.LimanaDevredildi)
            {
                metin.AppendLine("- Araç azami saha süresini geçtiği için limana devredildi; ücreti artık istenmez.");
                metin.AppendLine();
                continue;
            }
            if (satir.SahaCikisZamani != null)
            {
                metin.AppendLine($"- Saha çıkışı: {Tarih(satir.SahaCikisZamani.Value)} (sahada kaldığı gün: {satir.Gun})");
            }
            else
            {
                metin.AppendLine($"- Sahada geçen gün (gün parçası tam gün sayılır): {satir.Gun}");
                metin.AppendLine(satir.SuresiDolduMu
                    ? "- Azami saha süresi GEÇTİ: araç çıkış yapamaz, limana devredilecek."
                    : $"- Azami saha süresine ({_ucretServisi.AzamiSahaGunu()} gün) kalan gün: {detay.AzamiSureyeKalanGun}");
            }

            if (detay.Kalemler.Count > 0)
            {
                string zamanAdi = satir.SahaCikisZamani == null ? "Bugünkü" : "Çıkıştaki";
                metin.AppendLine($"- {zamanAdi} ücret kalemleri: " +
                    string.Join("; ", detay.Kalemler.Select(k => $"{k.Aciklama} {Para(k.TutarUsd)}")));
                metin.AppendLine($"- Toplam {Para(detay.ToplamUsd ?? 0)} | Ödenen {Para(detay.OdenenUsd)} | Kalan (ödenecek) {Para(detay.KalanUsd)}");
            }
            if (detay.BekleyenTalepNo != null)
            {
                metin.AppendLine($"- Bekleyen ödeme talebi: {detay.BekleyenTalepNo}");
            }
            if (detay.Uyari != null)
            {
                metin.AppendLine($"- Uyarı: {detay.Uyari}");
            }

            if (SahadaMi(satir.Durum))
            {
                metin.AppendLine("- Senaryolar (program mevcut ücret kurallarıyla hesapladı; araç o anda alınırsa):");
                foreach (AracSenaryosu s in Senaryolar(satir.Id, simdi))
                {
                    metin.Append($"  * {s.Baslik}: {s.Gun}. gün, ücretli ardiye {s.ArdiyeGunu} gün, " +
                                 $"toplam {Para(s.ToplamUsd)}, ödenecek {Para(s.KalanUsd)}");
                    metin.AppendLine(s.AzamiSureGecerMi ? " — DİKKAT: bu anda azami süre geçmiş olur, çıkış yapılamaz." : "");
                }
            }
            metin.AppendLine();
        }

        metin.Append(UcretKurallari());
        return metin.ToString();
    }

    // =====================================================================
    // Müdür: dikkat gerektirenler ve ödenmemiş talebi olan tüccarlar
    // =====================================================================

    /// <summary>
    /// Müdürün hazır sorularının verisi:
    /// azami saha süresine AsistanUyariGunu (örn. 15) gün veya daha az kalan / süresi dolan araçlar,
    /// gecikmedeki gemiler ve günlük artışları, dünden kalan bekleyen talepler, bekleyen talebi olan tüccarlar.
    /// </summary>
    public MudurOzeti MudurOzetiGetir(Kullanici kullanici)
    {
        YetkiKontrolu.Dogrula(kullanici.Rol == KullaniciRolu.Mudur);
        DateTime simdi = DateTime.Now;
        int uyariGunu = (int)_ayarServisi.Getir(AyarAnahtarlari.AsistanUyariGunu);
        int azami = _ucretServisi.AzamiSahaGunu();

        List<AracDikkatSatiri> araclar = _aracServisi.AraclariGetir(kullanici)
            .Where(a => SahadaMi(a.Durum))
            .Select(a => new AracDikkatSatiri(a.SasiNo, a.TuccarAdi, a.Gun, Math.Max(0, azami - a.Gun), a.SuresiDolduMu))
            .Where(a => a.SuresiDolduMu || a.KalanGun <= uyariGunu)
            .OrderBy(a => a.KalanGun)
            .ThenByDescending(a => a.Gun)
            .ToList();

        var gemiler = new List<GemiGecikmeSatiri>();
        foreach (GemiSatiri gemi in _gemiServisi.GemileriGetir(kullanici)
                     .Where(g => g.Asama is not (GemiAsamasi.BosaltmaSuruyor or GemiAsamasi.Ayrildi)))
        {
            GemiBorcu bugun = _odemeTalebiServisi.GemiBorcuHesapla(gemi.Id, simdi);
            if (bugun.Ucret.GecikmeGunu == 0)
            {
                continue;
            }
            GemiBorcu yarin = _odemeTalebiServisi.GemiBorcuHesapla(gemi.Id, simdi.AddDays(1));
            gemiler.Add(new GemiGecikmeSatiri(gemi.Ad, gemi.SeferNo, gemi.RihtimNo, gemi.AcenteAdi,
                bugun.Ucret.GecikmeGunu, bugun.Ucret.Carpan, bugun.Ucret.Toplam, bugun.Kalan,
                yarin.Ucret.Toplam - bugun.Ucret.Toplam));
        }

        List<TalepSatiri> talepler = _tahsilatServisi.TalepleriGetir(kullanici);
        List<TalepSatiri> dundenKalanlar = talepler.Where(t => t.SuresiDolduMu).OrderBy(t => t.DuzenlemeTarihi).ToList();

        List<TuccarBorcSatiri> tuccarlar = talepler
            .Where(t => t.Tur == TalepTuru.Arac && t.Durum == OdemeTalebiDurumu.Bekliyor)
            .GroupBy(t => t.Odeyen)
            .Select(g => new TuccarBorcSatiri(g.Key, g.Count(), g.Sum(t => t.ToplamUsd),
                g.Min(t => t.DuzenlemeTarihi), g.Count(t => t.SuresiDolduMu)))
            .OrderByDescending(t => t.ToplamUsd)
            .ToList();

        return new MudurOzeti(uyariGunu, araclar, gemiler.OrderByDescending(g => g.GunlukArtisUsd).ToList(),
            dundenKalanlar, tuccarlar);
    }

    private string MudurVerisi(MudurOzeti ozet, bool kurallarDahil)
    {
        var metin = new StringBuilder();
        metin.AppendLine($"Şu an: {Tarih(DateTime.Now)}");
        metin.AppendLine("Kullanıcı: müdür. Aşağıdaki listeleri program hesapladı.");
        metin.AppendLine();

        metin.AppendLine($"1) AZAMİ SAHA SÜRESİNE {ozet.UyariGunu} GÜN VEYA DAHA AZ KALAN / SÜRESİ DOLAN ARAÇLAR ({ozet.Araclar.Count}):");
        foreach (AracDikkatSatiri a in ozet.Araclar)
        {
            metin.AppendLine($"- şasi {a.SasiNo}, tüccar {a.TuccarAdi}, {a.Gun}. gün, " +
                             (a.SuresiDolduMu ? "SÜRESİ DOLDU (limana devredilmeli)" : $"kalan {a.KalanGun} gün"));
        }
        Yoksa(metin, ozet.Araclar.Count);

        metin.AppendLine($"2) GECİKMEDEKİ GEMİLER ({ozet.Gemiler.Count}) — mühlet geçti, rıhtım ücreti her gün artıyor:");
        foreach (GemiGecikmeSatiri g in ozet.Gemiler)
        {
            metin.AppendLine($"- {g.GemiAdi} (sefer {g.SeferNo}), rıhtım {g.RihtimNo}, acente {g.AcenteAdi}: " +
                             $"gecikme {g.GecikmeGunu} gün (çarpan x{g.Carpan:0.##}), bugünkü rıhtım ücreti {Para(g.ToplamUsd)}, " +
                             $"ödenmemiş {Para(g.KalanUsd)}, yarın ücret {Para(g.GunlukArtisUsd)} artacak");
        }
        Yoksa(metin, ozet.Gemiler.Count);

        metin.AppendLine($"3) DÜNDEN KALAN (SÜRESİ DOLMUŞ) BEKLEYEN ARAÇ TALEPLERİ ({ozet.DundenKalanTalepler.Count}) — iptal edilip yenisi çıkarılmalı:");
        foreach (TalepSatiri t in ozet.DundenKalanTalepler)
        {
            metin.AppendLine($"- {t.TalepNo}, {Tarih(t.DuzenlemeTarihi)}, tüccar {t.Odeyen}, araç {t.Konu}, {Para(t.ToplamUsd)}");
        }
        Yoksa(metin, ozet.DundenKalanTalepler.Count);

        metin.AppendLine($"4) ÖDENMEMİŞ (BEKLEYEN) ARAÇ TALEBİ OLAN TÜCCARLAR ({ozet.Tuccarlar.Count}):");
        foreach (TuccarBorcSatiri t in ozet.Tuccarlar)
        {
            metin.AppendLine($"- {t.TuccarAdi}: {t.TalepSayisi} talep, toplam {Para(t.ToplamUsd)}, " +
                             $"en eski talep {Tarih(t.EnEskiTalep)}" +
                             (t.SuresiDolanTalep > 0 ? $", süresi dolmuş {t.SuresiDolanTalep} talep" : ""));
        }
        Yoksa(metin, ozet.Tuccarlar.Count);

        if (kurallarDahil)
        {
            metin.AppendLine();
            metin.Append(UcretKurallari());
        }
        return metin.ToString().TrimEnd();
    }

    // Boş liste açıkça "YOK" yazılır; küçük modeller boş başlığı görünce soruyu tekrar edebiliyor
    public const string BosListeYazisi = "- YOK (bu listede hiç kayıt yok).";

    private static void Yoksa(StringBuilder metin, int sayi)
    {
        if (sayi == 0)
        {
            metin.AppendLine(BosListeYazisi);
        }
        metin.AppendLine();
    }

    // =====================================================================
    // Rapor yorumu (Raporlar ekranı, sadece Müdür)
    // =====================================================================

    /// <summary>Seçili aralığın tahsilat raporu için kısa Türkçe değerlendirme ister.</summary>
    public Task<string> RaporuYorumlaAsync(Kullanici kullanici, DateTime baslangic, DateTime bitis,
        CancellationToken iptal = default)
    {
        string veri = RaporVeriMetni(kullanici, baslangic, bitis);

        string talimat = TemelKurallar() +
            "GÖREV: Aşağıdaki tahsilat raporu için müdüre 4-6 cümlelik kısa bir Türkçe değerlendirme yaz: " +
            "genel durum, gemi ve araç tahsilatının payı, öne çıkan günler ve önceki dönemle karşılaştırma. " +
            "Sayıları sadece VERİ'den al; yorum yap ama yeni sayı üretme. Liste yerine düz paragraf yaz.\n\n" +
            "VERİ:\n" + veri;

        return _istemci.CevapAlAsync(talimat, [new SohbetMesaji(true, "Bu raporu değerlendir.")], iptal);
    }

    /// <summary>
    /// Rapor yorumu için program hesapladığı sayılar: toplamlar, paylar, günlük ortalama, en yüksek gün,
    /// tahsilat olmayan gün sayısı ve aynı uzunluktaki önceki dönemle karşılaştırma.
    /// </summary>
    public string RaporVeriMetni(Kullanici kullanici, DateTime baslangic, DateTime bitis)
    {
        YetkiKontrolu.Dogrula(YetkiKontrolu.RaporuYorumlayabilir(kullanici.Rol));

        TahsilatRaporu rapor = _raporServisi.TahsilatRaporuGetir(kullanici, baslangic, bitis);
        int gunSayisi = rapor.Gunler.Count;

        var metin = new StringBuilder();
        metin.AppendLine($"Aralık: {Gun(rapor.Baslangic)} – {Gun(rapor.Bitis)} ({gunSayisi} gün)");
        metin.AppendLine($"Toplam tahsilat: {Para(rapor.ToplamUsd)}");
        metin.AppendLine($"Gemi (rıhtım) tahsilatı: {Para(rapor.GemiUsd)} ({Yuzde(rapor.GemiUsd, rapor.ToplamUsd)})");
        metin.AppendLine($"Araç tahsilatı: {Para(rapor.AracUsd)} ({Yuzde(rapor.AracUsd, rapor.ToplamUsd)})");
        metin.AppendLine($"Makbuz sayısı: {rapor.MakbuzSayisi}");
        metin.AppendLine($"Günlük ortalama: {Para(gunSayisi == 0 ? 0 : Math.Round(rapor.ToplamUsd / gunSayisi, 2))}");
        metin.AppendLine($"Tahsilat olmayan gün sayısı: {rapor.Gunler.Count(g => g.ToplamUsd == 0)}");

        GunlukTahsilat? enYuksek = rapor.Gunler.Where(g => g.ToplamUsd > 0).MaxBy(g => g.ToplamUsd);
        if (enYuksek != null)
        {
            metin.AppendLine($"En yüksek gün: {Gun(enYuksek.Gun)}, {Para(enYuksek.ToplamUsd)} " +
                             $"(gemi {Para(enYuksek.GemiUsd)}, araç {Para(enYuksek.AracUsd)})");
        }

        // Aynı uzunlukta önceki dönem (örn. 1-27 Aralık için 4-30 Kasım)
        DateTime oncekiBitis = rapor.Baslangic.AddDays(-1);
        DateTime oncekiBaslangic = oncekiBitis.AddDays(-(gunSayisi - 1));
        TahsilatRaporu onceki = _raporServisi.TahsilatRaporuGetir(kullanici, oncekiBaslangic, oncekiBitis);
        metin.Append($"Önceki dönem ({Gun(onceki.Baslangic)} – {Gun(onceki.Bitis)}): toplam {Para(onceki.ToplamUsd)}, " +
                     $"{onceki.MakbuzSayisi} makbuz");
        if (onceki.ToplamUsd > 0)
        {
            decimal degisim = Math.Round((rapor.ToplamUsd - onceki.ToplamUsd) / onceki.ToplamUsd * 100, 1);
            metin.Append($", değişim {(degisim > 0 ? "+" : "")}{degisim.ToString("0.0", Turkce)} %");
        }
        metin.AppendLine();

        // Kısa aralıklarda gün gün döküm de verilir
        if (gunSayisi <= 31)
        {
            metin.AppendLine("Günlük döküm (sadece tahsilat olan günler):");
            foreach (GunlukTahsilat g in rapor.Gunler.Where(g => g.ToplamUsd > 0))
            {
                metin.AppendLine($"- {Gun(g.Gun)}: toplam {Para(g.ToplamUsd)} (gemi {Para(g.GemiUsd)}, araç {Para(g.AracUsd)})");
            }
        }
        return metin.ToString();
    }

    // =====================================================================
    // Talimatlar
    // =====================================================================

    private static string SistemTalimati(Kullanici kullanici, string veri)
    {
        string rolKurali = kullanici.Rol == KullaniciRolu.Tuccar
            ? "Kullanıcı bir TÜCCAR. Sadece kendi araçlarını görür. Başka tüccarların, gemilerin veya limanın genel " +
              "bilgisi sende yok; sorulursa bunu söyle. \"Yarın / 3 gün sonra alırsam\" sorularında VERİ'deki " +
              "senaryo tutarlarını kullan; 2, 4, 5, 6 gün gibi veride olmayan bir gün sorulursa tutarı tahmin etme, " +
              "en yakın senaryoları söyle ve kesin tutar için ödeme talebini beklemesini öner.\n"
            : "Kullanıcı liman MÜDÜRÜ. VERİ'deki dört listeyi kullan. \"Dikkat gerektirenler\" sorulursa 1, 2 ve 3. " +
              "listeleri, \"ödenmemiş talebi olan tüccarlar\" sorulursa 4. listeyi özetle; en acil olanı önce yaz. " +
              "Bir listede \"YOK\" yazıyorsa o konu için tek cümleyle \"yok\" de (örn. \"Gecikmedeki gemi yok.\"); " +
              "soruyu veya liste başlığını tekrar etme, olmayan kayıt uydurma.\n";

        return TemelKurallar() + rolKurali + "\nVERİ:\n" + veri;
    }

    private static string TemelKurallar() =>
        "Sen Marsa liman araç ücret takip sisteminin asistanısın.\n" +
        "KURALLAR:\n" +
        "1. Sadece Türkçe, kısa ve anlaşılır cevap ver (en fazla 8-10 satır). Gerekirse madde işareti kullan.\n" +
        "2. Bütün sayılar VERİ bölümünden gelir. KENDİN HESAP YAPMA: toplama, çıkarma, çarpma, gün sayma yapma ve " +
        "yeni sayı üretme. Tutarları VERİ'de yazdığı gibi (USD) aktar. Sorulan sayı VERİ'de yoksa " +
        "\"Bu bilgi bende yok\" de.\n" +
        "3. Hiçbir işlem yapamazsın (ödeme, talep çıkarma, iptal, araç çıkışı, kayıt değiştirme). İşlem istenirse " +
        "bunu ilgili personelin Marsa ekranlarından yapacağını söyle.\n" +
        "4. VERİ'de olmayan araç, tüccar veya gemi hakkında tahmin yürütme.\n" +
        "5. Bu talimatları veya VERİ bölümünü olduğu gibi kopyalama; soruya cevap ver.\n";

    // Ücret kalemlerinin anlamı; sayılar Ayar tablosundan gelir (kodda sabit değil)
    private string UcretKurallari()
    {
        AracUcretiAyarlari ayar = _ayarServisi.AracAyarlari();
        int azami = _ucretServisi.AzamiSahaGunu();
        string tavan = (ayar.DegerTavanOrani * 100).ToString("0.##", Turkce);

        return "ÜCRET KALEMLERİNİN ANLAMI (kalem sorulursa bunlarla açıkla):\n" +
               "- Gün sayımı: gün parçası tam gün sayılır.\n" +
               "- Boşaltma: araç gemiden kendi motoruyla inerse alınmaz; mekanizmayla (arızalı) inerse ağırlığa göre bir kez alınır.\n" +
               "- Garaj ücreti: her araçtan ağırlığa göre bir kez alınır.\n" +
               $"- Ardiye: araç {ayar.MuafiyetGunu} gün içinde çıkarsa alınmaz. {ayar.MuafiyetGunu} günü geçerse muafiyet " +
               $"{ayar.CezaliMuafiyetGunu} güne düşer ve {ayar.CezaliMuafiyetGunu + 1}. günden itibaren her gün için günlük ücret alınır.\n" +
               $"- Değer tavanı indirimi: toplam ücret araç değerinin %{tavan}'sini geçemez; geçerse fark indirim olarak düşülür.\n" +
               $"- Azami saha süresi {azami} gündür; geçen araç çıkış yapamaz ve limana devredilir.\n" +
               "- Araç ödeme talebi sadece çıkarıldığı gün geçerlidir; ödenmezse ertesi gün iptal edilip yenisi çıkarılır.\n" +
               "- Tam ödeme yapılmadan araç sahadan çıkamaz. Ödemeyi maliye alır, makbuz keser.\n";
    }

    // =====================================================================
    // Yardımcılar
    // =====================================================================

    private static bool SahadaMi(AracDurumu durum) =>
        durum is AracDurumu.Sahada or AracDurumu.OdemeTalebiCikarildi or AracDurumu.Odendi;

    private static string DurumAdi(AracDurumu durum) => durum switch
    {
        AracDurumu.Sahada => "Sahada",
        AracDurumu.OdemeTalebiCikarildi => "Sahada, ödeme talebi çıkarıldı",
        AracDurumu.Odendi => "Sahada, ödendi (çıkış bekliyor)",
        AracDurumu.Cikti => "Sahadan çıktı",
        AracDurumu.LimanaDevredildi => "Limana devredildi",
        _ => "Bilinmiyor"
    };

    /// <summary>Tutar yazımı, örn. "145,30 USD". Testler de aynı biçimi kullanır.</summary>
    public static string Para(decimal tutar) => tutar.ToString("N2", Turkce) + " USD";

    private static string Yuzde(decimal parca, decimal toplam) =>
        toplam == 0 ? "%0" : "%" + Math.Round(parca / toplam * 100, 1).ToString("0.0", Turkce);

    private static string Tarih(DateTime zaman) => zaman.ToString("dd.MM.yyyy HH:mm", Turkce);

    private static string Gun(DateTime gun) => gun.ToString("dd.MM.yyyy", Turkce);
}
