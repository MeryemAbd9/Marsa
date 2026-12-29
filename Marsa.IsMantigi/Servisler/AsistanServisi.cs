using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;
using Marsa.IsMantigi.Guvenlik;
using Marsa.IsMantigi.Hesaplama;
using Marsa.IsMantigi.YapayZeka;
using Marsa.VeriErisim.Enumlar;
using Marsa.VeriErisim.Sabitler;
using Marsa.VeriErisim.Varliklar;

namespace Marsa.IsMantigi.Servisler;

/// <summary>
/// Yapay zekâ asistanı (Tüccar ve Müdür). SADECE OKUR, hiçbir işlem yapmaz.
/// Bütün sayıları program mevcut servislerden, kullanıcının yetkisiyle alır ve hesaplar.
/// Hazır sorularda liste, tutarlar ve toplam doğrudan programdan gelir; yapay zekâ altına sadece
/// 1-2 cümlelik kısa bir yorum yazar. Serbest sorularda yapay zekâya sadece sorunun gerektirdiği veri gider
/// ve yapay zekânın yazdığı tutarlar programın tutarlarıyla karşılaştırılır.
/// </summary>
public partial class AsistanServisi
{
    /// <summary>Yapay zekâya gönderilen en fazla geçmiş mesaj sayısı (son soru dahil). Kısa geçmiş = kısa istem = hızlı cevap.</summary>
    public const int EnFazlaMesaj = 6;

    /// <summary>Hazır sorulardaki kısa yorumun en fazla uzunluğu (model parçası; 1-2 cümleye yeter).</summary>
    public const int KisaYorumParcasi = 90;

    /// <summary>Serbest sorulardaki cevabın en fazla uzunluğu (model parçası).</summary>
    public const int SerbestCevapParcasi = 200;

    /// <summary>Yapay zekâ programın hesabında olmayan bir tutar yazarsa cevabın altında gösterilen uyarı.</summary>
    public const string TutarUyariMetni =
        "Dikkat: yapay zekânın yazdığı bazı tutarlar programın hesabında yok. Doğru tutarlar programın " +
        "listesindedir; kesin tutar ödeme talebinde yazar.";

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
    private readonly ISaat _saat;

    public AsistanServisi(IYapayZekaIstemcisi istemci, AracServisi aracServisi, OdemeTalebiServisi odemeTalebiServisi,
        UcretServisi ucretServisi, GemiServisi gemiServisi, TahsilatServisi tahsilatServisi, RaporServisi raporServisi,
        AyarServisi ayarServisi, ISaat? saat = null)
    {
        _saat = saat ?? SistemSaati.Ornek;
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
    /// Isınma: Tüccar veya Müdür girince arka planda çağrılır; yerel model belleğe yüklenir ve orada kalır.
    /// Hiçbir zaman hata fırlatmaz (yapay zekâ yoksa sadece false döner); program bunu beklemez.
    /// </summary>
    public async Task<bool> IsitAsync(Kullanici kullanici, CancellationToken iptal = default)
    {
        if (!YetkiKontrolu.AsistaniKullanabilir(kullanici.Rol))
        {
            return false;
        }
        try
        {
            await _istemci.IsitAsync(iptal);
            return true;
        }
        catch (Exception)
        {
            return false;
        }
    }

    /// <summary>
    /// Sohbetin son mesajı (kullanıcının sorusu) için isteği hazırlar. Veri her soruda yeniden okunur
    /// (bu metodu çağıran iş parçacığında). hazir doluysa soru bir hazır soru düğmesinden gelmiştir.
    /// </summary>
    public AsistanIstegi Hazirla(Kullanici kullanici, IReadOnlyList<SohbetMesaji> gecmis, HazirSoru? hazir = null)
    {
        YetkiKontrolu.Dogrula(YetkiKontrolu.AsistaniKullanabilir(kullanici.Rol));

        if (gecmis.Count == 0 || !gecmis[^1].KullaniciMi || string.IsNullOrWhiteSpace(gecmis[^1].Metin))
        {
            throw new ArgumentException("Soru boş olamaz.");
        }

        if (hazir is HazirSoru h)
        {
            return kullanici.Rol == KullaniciRolu.Tuccar ? TuccarHazirIstegi(kullanici, h) : MudurHazirIstegi(kullanici, h);
        }
        return kullanici.Rol == KullaniciRolu.Tuccar ? TuccarSerbestIstegi(kullanici, gecmis) : MudurSerbestIstegi(kullanici, gecmis);
    }

    /// <summary>Yapay zekânın cevabını akış olarak verir (balonda yazıldıkça gösterilir).</summary>
    public IAsyncEnumerable<string> CevapAkisi(AsistanIstegi istek, CancellationToken iptal = default) =>
        _istemci.AkisAlAsync(istek.Talimat, istek.Mesajlar, istek.EnFazlaParca, iptal);

    /// <summary>Hazırlama ve akışın tamamı tek seferde (yapay zekânın cevap metni). Testler ve basit kullanım için.</summary>
    public async Task<string> SorAsync(Kullanici kullanici, IReadOnlyList<SohbetMesaji> gecmis, HazirSoru? hazir = null,
        CancellationToken iptal = default)
    {
        AsistanIstegi istek = Hazirla(kullanici, gecmis, hazir);
        var cevap = new StringBuilder();
        await foreach (string parca in CevapAkisi(istek, iptal))
        {
            cevap.Append(parca);
        }
        return cevap.ToString().Trim();
    }

    /// <summary>
    /// Yapay zekâ cevabında programın hesabında olmayan bir tutar varsa uyarı metni, yoksa null.
    /// Sadece tutar biçimindeki sayılara bakılır (örn. "145,30", "1.467,70 USD", "250 USD"); gün ve adet sayılmaz.
    /// </summary>
    public static string? TutarUyarisi(AsistanIstegi istek, string cevap)
    {
        return Tutarlar(cevap).Any(t => !istek.BilinenTutarlar.Contains(t)) ? TutarUyariMetni : null;
    }

    /// <summary>Metindeki tutarlar: ondalıklı sayılar veya arkasında USD / $ / dolar yazan sayılar (tarihler hariç).</summary>
    public static HashSet<decimal> Tutarlar(string metin)
    {
        var tutarlar = new HashSet<decimal>();
        foreach (Match m in TutarDeseni().Matches(metin))
        {
            bool ondalikli = m.Groups["ondalik"].Success;
            bool paraBirimi = m.Groups["birim"].Success;
            if (!ondalikli && !paraBirimi)
            {
                continue;
            }

            string tam = m.Groups["tam"].Value.Replace(".", "");
            string sayi = ondalikli ? tam + "." + m.Groups["ondalik"].Value : tam;
            if (decimal.TryParse(sayi, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out decimal tutar))
            {
                tutarlar.Add(tutar);
            }
        }
        return tutarlar;
    }

    // "1.467,70" veya "1467,70" veya "145.30" (ondalık 1-2 hane) ve isteğe bağlı para birimi.
    // Önünde/arkasında rakam ya da noktalı rakam olan parçalar (örn. 29.12.2026 tarihi) alınmaz.
    [GeneratedRegex(@"(?<![\d.,])(?<tam>\d{1,3}(?:\.\d{3})+|\d+)(?:[.,](?<ondalik>\d{1,2}))?(?![\d]|[.,]\d)(?:\s*(?<birim>USD|\$|dolar|TL|lira|₺))?",
        RegexOptions.IgnoreCase)]
    private static partial Regex TutarDeseni();

    // =====================================================================
    // Tüccar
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
        return Senaryolar(aracId, _saat.Simdi);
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

    // Tüccarın sahadaki (çıkmamış, devredilmemiş) bir aracı: liste satırı, detayı ve senaryoları.
    // TalepSuresiDoldu: bekleyen talebi dünden kalmış (Ücretler ekranında "Süresi doldu" görünen talep).
    private sealed record SahadakiArac(AracSatiri Satir, AracDetayi Detay, List<AracSenaryosu> Senaryolar,
        bool TalepSuresiDoldu)
    {
        /// <summary>Bugün geçerli (ödenebilir) bekleyen talebi var mı?</summary>
        public bool GecerliTalebiVar => Detay.BekleyenTalepNo != null && !TalepSuresiDoldu;
    }

    private List<SahadakiArac> SahadakiAraclar(Kullanici tuccar, DateTime simdi)
    {
        // "Süresi doldu" bilgisi Ücretler ekranıyla aynı yerden (TahsilatServisi) gelir
        HashSet<string> suresiDolanTalepler = _tahsilatServisi.TalepleriGetir(tuccar)
            .Where(t => t.SuresiDolduMu)
            .Select(t => t.TalepNo)
            .ToHashSet();

        return _aracServisi.AraclariGetir(tuccar)
            .Where(a => SahadaMi(a.Durum))
            .OrderBy(a => a.SahaGirisZamani)
            .Select(a =>
            {
                AracDetayi detay = _aracServisi.DetayGetir(tuccar, a.Id);
                bool suresiDoldu = detay.BekleyenTalepNo != null && suresiDolanTalepler.Contains(detay.BekleyenTalepNo);
                return new SahadakiArac(a, detay, Senaryolar(a.Id, simdi), suresiDoldu);
            })
            .ToList();
    }

    // Program listesinde ve yapay zekâ verisinde talebin yazılışı
    private static string TalepYazisi(SahadakiArac a) =>
        a.TalepSuresiDoldu
            ? $"süresi dolmuş talep {a.Detay.BekleyenTalepNo}, iptal edilip yenisi çıkarılmalı"
            : $"bekleyen talep {a.Detay.BekleyenTalepNo}";

    private AsistanIstegi TuccarHazirIstegi(Kullanici tuccar, HazirSoru soru)
    {
        DateTime simdi = _saat.Simdi;
        List<SahadakiArac> araclar = SahadakiAraclar(tuccar, simdi);

        string program;
        int uyariGunu = (int)_ayarServisi.Getir(AyarAnahtarlari.AsistanUyariGunu);
        bool ardiyeIsliyor = araclar.Any(a => a.Senaryolar[0].ArdiyeGunu > 0);
        bool bekleyenTalepVar = araclar.Any(a => a.GecerliTalebiVar);
        bool suresiDolanTalepVar = araclar.Any(a => a.TalepSuresiDoldu);
        bool sureyeYakinVar = araclar.Any(a => a.Satir.SuresiDolduMu || (a.Detay.AzamiSureyeKalanGun ?? 0) <= uyariGunu);

        // Yapay zekâya SAYI gitmez (küçük model adetleri tutar sanıyor); durumu program sayısız cümlelerle anlatır
        var ozet = new List<string>();
        if (araclar.Count == 0)
        {
            ozet.Add("Sahada aracınız yok; ödenecek bir şey yok.");
        }

        switch (soru)
        {
            case HazirSoru.Borcum:
                program = SenaryoListesi(araclar, 0);
                if (araclar.Count > 0)
                {
                    ozet.Add(ardiyeIsliyor
                        ? "Ardiyesi işleyen aracınız var; bu araçların ücreti her gün artıyor, erken almak daha ucuz."
                        : "Hiçbir aracınızda ardiye işlemiyor; ücretler şimdilik artmıyor.");
                }
                if (bekleyenTalepVar)
                {
                    ozet.Add("Bugün geçerli bekleyen ödeme talebiniz var; talep sadece çıkarıldığı gün geçerli, ödeme maliyeye yapılır.");
                }
                if (suresiDolanTalepVar)
                {
                    ozet.Add("Ödeme talebinizin süresi doldu (talep sadece çıkarıldığı gün geçerli); " +
                             "talep iptal edilip yenisi çıkarılmalı, bunun için saha sorumlusuna başvurun.");
                }
                if (sureyeYakinVar)
                {
                    ozet.Add("Azami saha süresi dolmak üzere olan aracınız var; süre geçerse araç çıkamaz, limana devredilir.");
                }
                break;

            case HazirSoru.YarinAlirsam:
            case HazirSoru.UcGunSonra:
                int sira = soru == HazirSoru.YarinAlirsam ? 1 : 2;
                program = SenaryoListesi(araclar, sira);
                string sure = sira == 1 ? "Yarına kadar" : "Üç gün";
                bool artacak = araclar.Any(a => a.Senaryolar[sira].KalanUsd > a.Senaryolar[0].KalanUsd);
                if (araclar.Count > 0)
                {
                    ozet.Add(artacak
                        ? $"{sure} beklerseniz ardiyesi işleyen araçların ücreti artar; diğerlerinin ücreti değişmez."
                        : $"{sure} beklemek ücreti değiştirmiyor.");
                }
                if (araclar.Any(a => a.Senaryolar[sira].AzamiSureGecerMi))
                {
                    ozet.Add("Bu sürede azami saha süresini geçecek araç var; o araç çıkamaz, limana devredilir.");
                }
                break;

            case HazirSoru.AzamiSureyeKalan:
                program = AzamiSureListesi(araclar);
                if (araclar.Count > 0)
                {
                    ozet.Add(sureyeYakinVar
                        ? "Azami saha süresi dolmak üzere olan aracınız var; süre geçerse araç çıkamaz, limana devredilir."
                        : "Bütün araçlarınızın azami saha süresine daha çok zaman var.");
                }
                break;

            case HazirSoru.KalemlerNeDemek:
                program = "Ücret kalemleri (kurallar programın ayarlarından):" + Environment.NewLine + UcretKurallariMaddeleri().TrimEnd();
                ozet.Clear();
                ozet.Add("Ücret kalemleri: boşaltma (sadece mekanizmayla inen araçta), garaj (her araçta bir kez), " +
                         "ardiye (uzun kalan araçta her gün), değer tavanı indirimi (ücret araç değerine göre sınırlanır).");
                if (ardiyeIsliyor)
                {
                    ozet.Add("Ardiyesi işleyen aracınız var.");
                }
                break;

            default:
                throw new ArgumentException("Bu hazır soru tüccar için değil.");
        }

        return KisaYorumIstegi(program, ozet, "tüccar");
    }

    // Seçilen senaryodaki (0 = şu an, 1 = yarın, 2 = 3 gün sonra, 3 = 7 gün sonra) ödenecek tutarlar ve toplam
    private static string SenaryoListesi(List<SahadakiArac> araclar, int sira)
    {
        if (araclar.Count == 0)
        {
            return "Sahada aracınız yok; ödenecek tutar yok.";
        }

        string baslik = sira switch
        {
            0 => $"Sahadaki araçlarınız ({araclar.Count}) — şu an ödenecek:",
            1 => $"Sahadaki araçlarınızı ({araclar.Count}) yarın (24 saat sonra) alırsanız ödenecek:",
            2 => $"Sahadaki araçlarınız ({araclar.Count}) 3 gün daha kalırsa ödenecek:",
            _ => $"Sahadaki araçlarınız ({araclar.Count}) 7 gün daha kalırsa ödenecek:"
        };

        var metin = new StringBuilder(baslik).AppendLine();
        foreach (SahadakiArac a in araclar)
        {
            AracSenaryosu s = a.Senaryolar[sira];
            metin.Append($"• {a.Satir.SasiNo}{TurYazisi(a.Satir)}, {s.Gun}. gün: {Para(s.KalanUsd)}");
            if (s.AzamiSureGecerMi)
            {
                metin.Append(" — DİKKAT: azami saha süresi geçer, çıkış yapılamaz");
            }
            else if (sira == 0 && a.Detay.BekleyenTalepNo != null)
            {
                metin.Append($" ({TalepYazisi(a)})");
            }
            else if (sira == 0 && s.KalanUsd == 0 && a.Satir.Durum == AracDurumu.Odendi)
            {
                metin.Append(" (ödendi, çıkış bekliyor)");
            }
            metin.AppendLine();
        }

        decimal toplam = araclar.Sum(a => a.Senaryolar[sira].KalanUsd);
        metin.Append($"Toplam: {Para(toplam)}");
        if (sira > 0)
        {
            decimal bugun = araclar.Sum(a => a.Senaryolar[0].KalanUsd);
            metin.Append($" (bugün {Para(bugun)}, fark +{Para(toplam - bugun)})");
        }
        return metin.ToString();
    }

    private string AzamiSureListesi(List<SahadakiArac> araclar)
    {
        if (araclar.Count == 0)
        {
            return "Sahada aracınız yok.";
        }

        var metin = new StringBuilder($"Azami saha süresi {_ucretServisi.AzamiSahaGunu()} gün. Sahadaki araçlarınız ({araclar.Count}):")
            .AppendLine();
        foreach (SahadakiArac a in araclar.OrderBy(a => a.Detay.AzamiSureyeKalanGun ?? 0))
        {
            metin.AppendLine(a.Satir.SuresiDolduMu
                ? $"• {a.Satir.SasiNo}{TurYazisi(a.Satir)}: {a.Satir.Gun}. gün — SÜRESİ DOLDU, limana devredilecek"
                : $"• {a.Satir.SasiNo}{TurYazisi(a.Satir)}: {a.Satir.Gun}. gün, {a.Detay.AzamiSureyeKalanGun} gün kaldı");
        }
        return metin.ToString().TrimEnd();
    }

    private AsistanIstegi TuccarSerbestIstegi(Kullanici tuccar, IReadOnlyList<SohbetMesaji> gecmis)
    {
        string soru = gecmis[^1].Metin.ToLower(Turkce);
        var ihtiyac = new VeriIhtiyaci(
            CikanlarDahil: IcerirMi(soru, "çık", "geçmiş", "önceki", "ödedi", "ödediğim", "makbuz", "devred", "tüm araç",
                "bütün araç", "hepsi"),
            Senaryolar: IcerirMi(soru, "yarın", "gün sonra", "gün daha", "alırsam", "kalırsa", "hafta", "sonra al"),
            Kurallar: IcerirMi(soru, "kalem", "ne demek", "neden", "niye", "nasıl hesap", "ardiye", "garaj", "boşaltma",
                "tavan", "kural", "muafiyet"));
        bool tutarSorusu = ihtiyac.Senaryolar || IcerirMi(soru, "borç", "borc", "ücret", "öde", "tutar", "ne kadar",
            "kaç para", "para", "usd", "dolar", "fiyat");

        DateTime simdi = _saat.Simdi;
        List<SahadakiArac> sahadakiler = SahadakiAraclar(tuccar, simdi);

        // Tutar sorulduysa programın listesi ve toplamı yapay zekâdan önce gösterilir
        string? program = null;
        if (tutarSorusu)
        {
            int sira = IcerirMi(soru, "yarın") ? 1
                : IcerirMi(soru, "3 gün", "üç gün") ? 2
                : IcerirMi(soru, "7 gün", "yedi gün", "hafta") ? 3
                : 0;
            program = SenaryoListesi(sahadakiler, sira);
        }

        string veri = TuccarVerisi(tuccar, sahadakiler, ihtiyac, simdi);
        return SerbestIstek(TuccarRolKurali, veri, program, gecmis);
    }

    /// <summary>Yapay zekâya hangi verinin gideceği: sorunun gerektirdiği kadar (kısa istem = hızlı cevap).</summary>
    private sealed record VeriIhtiyaci(bool CikanlarDahil, bool Senaryolar, bool Kurallar);

    /// <summary>
    /// Tüccarın bütün verisi (çıkan araçlar, senaryolar ve ücret kuralları dahil). Testler ve kontrol için.
    /// Asistan soruya göre bunun sadece gereken kısmını gönderir.
    /// </summary>
    public string VeriMetni(Kullanici kullanici)
    {
        YetkiKontrolu.Dogrula(YetkiKontrolu.AsistaniKullanabilir(kullanici.Rol));
        if (kullanici.Rol != KullaniciRolu.Tuccar)
        {
            return MudurVerisi(MudurOzetiGetir(kullanici), kurallarDahil: true);
        }
        DateTime simdi = _saat.Simdi;
        return TuccarVerisi(kullanici, SahadakiAraclar(kullanici, simdi), new VeriIhtiyaci(true, true, true), simdi);
    }

    // Her araç tek satır; senaryolar, çıkan araçlar ve kurallar sadece gerekiyorsa
    private string TuccarVerisi(Kullanici tuccar, List<SahadakiArac> sahadakiler, VeriIhtiyaci ihtiyac, DateTime simdi)
    {
        var metin = new StringBuilder();
        metin.AppendLine($"Şu an: {Tarih(simdi)}");
        metin.AppendLine($"Kullanıcı: {tuccar.AdSoyad} (tüccar). Sadece bu tüccarın araçları aşağıdadır.");
        metin.AppendLine($"SAHADAKİ ARAÇLAR ({sahadakiler.Count}):");

        foreach (SahadakiArac a in sahadakiler)
        {
            AracSatiri s = a.Satir;
            metin.Append($"- şasi {s.SasiNo}{TurYazisi(s)}, gemi {s.GemiAdi}, {s.Gun}. gün, ");
            metin.Append(s.SuresiDolduMu
                ? "azami saha süresi GEÇTİ (limana devredilecek)"
                : $"azami süreye kalan gün: {a.Detay.AzamiSureyeKalanGun}");
            metin.Append($", şu an ödenecek {Para(a.Detay.KalanUsd)}");
            if (a.Detay.BekleyenTalepNo != null)
            {
                metin.Append($", {TalepYazisi(a)}");
            }
            if (s.Durum == AracDurumu.Odendi)
            {
                metin.Append(", ödendi (çıkış bekliyor)");
            }
            metin.AppendLine();

            if (ihtiyac.Kurallar && a.Detay.Kalemler.Count > 0)
            {
                metin.AppendLine("  kalemler: " + string.Join("; ", a.Detay.Kalemler.Select(k => $"{k.Aciklama} {Para(k.TutarUsd)}")));
            }
            if (ihtiyac.Senaryolar)
            {
                metin.AppendLine("  senaryolar (o anda alınırsa ödenecek): " + string.Join("; ", a.Senaryolar.Skip(1)
                    .Select(x => $"{x.Baslik}: {x.Gun}. gün, {Para(x.KalanUsd)}" + (x.AzamiSureGecerMi ? " (azami süre geçer, çıkış yapılamaz)" : ""))));
            }
        }
        if (sahadakiler.Count == 0)
        {
            metin.AppendLine("- YOK (sahada aracı yok).");
        }
        metin.AppendLine($"Sahadaki araçların şu an ödenecek toplamı: {Para(sahadakiler.Sum(a => a.Detay.KalanUsd))}");

        if (ihtiyac.CikanlarDahil)
        {
            List<AracSatiri> digerleri = _aracServisi.AraclariGetir(tuccar).Where(a => !SahadaMi(a.Durum)).ToList();
            metin.AppendLine($"SAHADA OLMAYAN (ÇIKAN VEYA DEVREDİLEN) ARAÇLAR ({digerleri.Count}):");
            foreach (AracSatiri s in digerleri)
            {
                metin.AppendLine(s.Durum == AracDurumu.LimanaDevredildi
                    ? $"- şasi {s.SasiNo}: limana devredildi, ücreti istenmez"
                    : $"- şasi {s.SasiNo}: {Gun(s.SahaCikisZamani ?? simdi)} tarihinde çıktı, sahada {s.Gun} gün kaldı, borcu yok");
            }
        }

        if (ihtiyac.Kurallar)
        {
            metin.AppendLine();
            metin.Append(UcretKurallari());
        }
        return metin.ToString().TrimEnd();
    }

    private const string TuccarRolKurali =
        "Kullanıcı bir TÜCCAR. Sadece kendi araçlarını görür; başka tüccarların, gemilerin veya limanın genel " +
        "bilgisi sende yok. \"Yarın / 3 gün sonra alırsam\" sorularında VERİ'deki senaryo tutarlarını kullan; " +
        "veride olmayan bir gün sorulursa tutar tahmin etme. Borç sorulduğunda sadece SAHADAKİ ARAÇLAR'ı say.\n";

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
        DateTime simdi = _saat.Simdi;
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

    private AsistanIstegi MudurHazirIstegi(Kullanici mudur, HazirSoru soru)
    {
        MudurOzeti ozet = MudurOzetiGetir(mudur);
        var program = new StringBuilder();
        var yorumOzeti = new List<string>();    // yapay zekâya sayısız cümleler gider

        switch (soru)
        {
            case HazirSoru.DikkatGerektirenler:
                program.AppendLine($"Azami saha süresine {ozet.UyariGunu} gün veya daha az kalan araçlar ({ozet.Araclar.Count}):");
                foreach (AracDikkatSatiri a in ozet.Araclar)
                {
                    program.AppendLine($"• {a.SasiNo} — {a.TuccarAdi}, {a.Gun}. gün, " +
                                       (a.SuresiDolduMu ? "SÜRESİ DOLDU (limana devredilmeli)" : $"{a.KalanGun} gün kaldı"));
                }
                YokSatiri(program, ozet.Araclar.Count);

                program.AppendLine($"Gecikmedeki gemiler ({ozet.Gemiler.Count}):");
                foreach (GemiGecikmeSatiri g in ozet.Gemiler)
                {
                    program.AppendLine($"• {g.GemiAdi} (rıhtım {g.RihtimNo}, {g.AcenteAdi}) — gecikme {g.GecikmeGunu} gün " +
                                       $"(x{g.Carpan:0.##}), ödenmemiş {Para(g.KalanUsd)}, yarın +{Para(g.GunlukArtisUsd)}");
                }
                YokSatiri(program, ozet.Gemiler.Count);

                program.AppendLine($"Dünden kalan (süresi dolmuş) talepler ({ozet.DundenKalanTalepler.Count}) — iptal edilip yenisi çıkarılmalı:");
                foreach (TalepSatiri t in ozet.DundenKalanTalepler)
                {
                    program.AppendLine($"• {t.TalepNo} — {t.Odeyen}, {t.Konu}, {Para(t.ToplamUsd)}");
                }
                YokSatiri(program, ozet.DundenKalanTalepler.Count);

                if (ozet.Araclar.Any(a => a.SuresiDolduMu))
                {
                    yorumOzeti.Add("Azami saha süresi dolmuş araç var; çıkış yapamaz, limana devredilmeli.");
                }
                yorumOzeti.Add(ozet.Araclar.Any(a => !a.SuresiDolduMu)
                    ? "Azami saha süresi dolmak üzere olan araç var; tüccarına haber verilmeli."
                    : "Azami saha süresi dolmak üzere olan araç yok.");
                yorumOzeti.Add(ozet.Gemiler.Count > 0
                    ? "Gecikmedeki gemi var; rıhtım ücreti her gün artıyor, acenteye haber verilmeli."
                    : "Gecikmedeki gemi yok.");
                yorumOzeti.Add(ozet.DundenKalanTalepler.Count > 0
                    ? "Dünden kalan ödenmemiş talep var; iptal edilip yenisi çıkarılmalı."
                    : "Dünden kalan talep yok.");
                break;

            case HazirSoru.OdenmemisTuccarlar:
                program.AppendLine($"Ödenmemiş (bekleyen) araç talebi olan tüccarlar ({ozet.Tuccarlar.Count}):");
                foreach (TuccarBorcSatiri t in ozet.Tuccarlar)
                {
                    program.AppendLine($"• {t.TuccarAdi} — {t.TalepSayisi} talep, {Para(t.ToplamUsd)}, en eski {Tarih(t.EnEskiTalep)}" +
                                       (t.SuresiDolanTalep > 0 ? $" ({t.SuresiDolanTalep} talebin süresi doldu)" : ""));
                }
                YokSatiri(program, ozet.Tuccarlar.Count);
                if (ozet.Tuccarlar.Count > 0)
                {
                    program.AppendLine($"Toplam: {Para(ozet.Tuccarlar.Sum(t => t.ToplamUsd))}");
                }

                yorumOzeti.Add(ozet.Tuccarlar.Count > 0
                    ? "Ödenmemiş araç talebi olan tüccarlar var; araç ödenmeden sahadan çıkamaz, ödemeyi maliye alır."
                    : "Ödenmemiş araç talebi olan tüccar yok.");
                if (ozet.Tuccarlar.Any(t => t.SuresiDolanTalep > 0))
                {
                    yorumOzeti.Add("Bazı talepler dünden kaldı; bunlar iptal edilip yenisi çıkarılmalı.");
                }
                break;

            default:
                throw new ArgumentException("Bu hazır soru müdür için değil.");
        }

        return KisaYorumIstegi(program.ToString().TrimEnd(), yorumOzeti, "liman müdürü");
    }

    private static void YokSatiri(StringBuilder metin, int sayi)
    {
        if (sayi == 0)
        {
            metin.AppendLine("• Yok");
        }
    }

    private AsistanIstegi MudurSerbestIstegi(Kullanici mudur, IReadOnlyList<SohbetMesaji> gecmis)
    {
        string soru = gecmis[^1].Metin.ToLower(Turkce);
        bool kurallar = IcerirMi(soru, "kalem", "ne demek", "neden", "niye", "nasıl hesap", "ardiye", "garaj", "boşaltma",
            "tavan", "kural", "muafiyet");
        return SerbestIstek(MudurRolKurali, MudurVerisi(MudurOzetiGetir(mudur), kurallar), null, gecmis);
    }

    private const string MudurRolKurali =
        "Kullanıcı liman MÜDÜRÜ. VERİ'deki dört listeyi kullan. Bir listede \"YOK\" yazıyorsa o konu için tek " +
        "cümleyle \"yok\" de; soruyu veya liste başlığını tekrar etme, olmayan kayıt uydurma.\n";

    /// <summary>
    /// Müdürün dört listesi düz metin olarak (ücret kuralları olmadan).
    /// </summary>
    public string MudurListeMetni(Kullanici kullanici) => MudurVerisi(MudurOzetiGetir(kullanici), kurallarDahil: false);

    private string MudurVerisi(MudurOzeti ozet, bool kurallarDahil)
    {
        var metin = new StringBuilder();
        metin.AppendLine($"Şu an: {Tarih(_saat.Simdi)}");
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

    /// <summary>
    /// Seçili aralığın tahsilat raporu yorumu. Hazır sorular gibi çalışır: özeti (toplam, paylar, günlük ortalama,
    /// en yüksek gün, önceki dönemle fark) program hesaplar; yapay zekâya sadece programın SAYISIZ notları gider ve
    /// o 1-2 cümlelik yorum yazar. Yapay zekâ bir tutar veya yüzde yazarsa uyarı döner.
    /// </summary>
    public async Task<RaporYorumu> RaporuYorumlaAsync(Kullanici kullanici, DateTime baslangic, DateTime bitis,
        CancellationToken iptal = default)
    {
        AsistanIstegi istek = RaporYorumIstegi(kullanici, baslangic, bitis);

        var yorum = new StringBuilder();
        await foreach (string parca in CevapAkisi(istek, iptal))
        {
            yorum.Append(parca);
        }
        string metin = yorum.ToString().Trim();
        return new RaporYorumu(istek.ProgramMetni!, metin, TutarUyarisi(istek, metin));
    }

    /// <summary>Rapor yorumu için istek: program özeti (ekranda gösterilir) ve yapay zekâya giden sayısız notlar.</summary>
    public AsistanIstegi RaporYorumIstegi(Kullanici kullanici, DateTime baslangic, DateTime bitis)
    {
        YetkiKontrolu.Dogrula(YetkiKontrolu.RaporuYorumlayabilir(kullanici.Rol));

        TahsilatRaporu rapor = _raporServisi.TahsilatRaporuGetir(kullanici, baslangic, bitis);

        // Aynı uzunlukta önceki dönem (örn. 23-29 Aralık için 16-22 Aralık)
        int gunSayisi = Math.Max(1, rapor.Gunler.Count);
        DateTime oncekiBitis = rapor.Baslangic.AddDays(-1);
        TahsilatRaporu onceki = _raporServisi.TahsilatRaporuGetir(kullanici, oncekiBitis.AddDays(-(gunSayisi - 1)), oncekiBitis);

        return KisaYorumIstegi(RaporOzetMetni(rapor, onceki), RaporNotlari(rapor, onceki), "liman müdürü");
    }

    // Program özeti: bütün sayılar burada, programın hesabı
    private static string RaporOzetMetni(TahsilatRaporu rapor, TahsilatRaporu onceki)
    {
        int gunSayisi = rapor.Gunler.Count;
        var metin = new StringBuilder();
        metin.AppendLine($"Aralık: {Gun(rapor.Baslangic)} – {Gun(rapor.Bitis)} ({gunSayisi} gün)");
        metin.AppendLine($"Toplam tahsilat: {Para(rapor.ToplamUsd)} ({rapor.MakbuzSayisi} makbuz)");
        metin.AppendLine($"Gemi (rıhtım) payı: {Para(rapor.GemiUsd)} ({Yuzde(rapor.GemiUsd, rapor.ToplamUsd)})");
        metin.AppendLine($"Araç payı: {Para(rapor.AracUsd)} ({Yuzde(rapor.AracUsd, rapor.ToplamUsd)})");
        metin.AppendLine($"Günlük ortalama: {Para(gunSayisi == 0 ? 0 : Math.Round(rapor.ToplamUsd / gunSayisi, 2))}");
        metin.AppendLine($"Tahsilat olan gün: {rapor.Gunler.Count(g => g.ToplamUsd > 0)} / {gunSayisi}");

        GunlukTahsilat? enYuksek = rapor.Gunler.Where(g => g.ToplamUsd > 0).MaxBy(g => g.ToplamUsd);
        metin.AppendLine(enYuksek == null
            ? "En yüksek gün: tahsilat yok"
            : $"En yüksek gün: {Gun(enYuksek.Gun)}, {Para(enYuksek.ToplamUsd)} " +
              $"(gemi {Para(enYuksek.GemiUsd)}, araç {Para(enYuksek.AracUsd)})");

        decimal fark = rapor.ToplamUsd - onceki.ToplamUsd;
        metin.Append($"Önceki dönem ({Gun(onceki.Baslangic)} – {Gun(onceki.Bitis)}): {Para(onceki.ToplamUsd)}, " +
                     $"fark {(fark > 0 ? "+" : "")}{Para(fark)}");
        if (onceki.ToplamUsd > 0)
        {
            decimal degisim = Math.Round(fark / onceki.ToplamUsd * 100, 1);
            metin.Append($" ({(degisim > 0 ? "+" : "")}%{degisim.ToString("0.0", Turkce)})");
        }
        return metin.ToString();
    }

    // Yapay zekâya giden notlar: hiç sayı yok, sadece programın vardığı sonuçlar
    private static List<string> RaporNotlari(TahsilatRaporu rapor, TahsilatRaporu onceki)
    {
        var notlar = new List<string>();
        if (rapor.ToplamUsd == 0)
        {
            notlar.Add("Bu aralıkta hiç tahsilat yapılmamış.");
            notlar.Add(onceki.ToplamUsd > 0
                ? "Önceki dönemde tahsilat vardı."
                : "Önceki dönemde de tahsilat yoktu.");
            return notlar;
        }

        notlar.Add(rapor.GemiUsd == 0 ? "Bu aralıkta sadece araç ücreti tahsil edilmiş."
            : rapor.AracUsd == 0 ? "Bu aralıkta sadece gemilerin rıhtım ücreti tahsil edilmiş."
            : rapor.GemiUsd > rapor.AracUsd ? "Tahsilatın çoğu gemilerin rıhtım ücretinden gelmiş."
            : rapor.AracUsd > rapor.GemiUsd ? "Tahsilatın çoğu araç ücretlerinden gelmiş."
            : "Gemi ve araç tahsilatı eşit.");

        int gunSayisi = rapor.Gunler.Count;
        int tahsilatGunu = rapor.Gunler.Count(g => g.ToplamUsd > 0);
        if (gunSayisi > 1)
        {
            notlar.Add(tahsilatGunu == gunSayisi ? "Aralığın her gününde tahsilat yapılmış."
                : tahsilatGunu * 2 <= gunSayisi ? "Tahsilat birkaç güne toplanmış; günlerin çoğunda tahsilat yok."
                : "Günlerin çoğunda tahsilat yapılmış.");

            decimal enYuksek = rapor.Gunler.Max(g => g.ToplamUsd);
            if (tahsilatGunu > 1 && enYuksek * 2 > rapor.ToplamUsd)
            {
                notlar.Add("Tahsilatın yarıdan fazlası tek bir günde yapılmış.");
            }
        }

        // Önceki döneme göre: %10'dan küçük değişim "aynı" sayılır
        if (onceki.ToplamUsd == 0)
        {
            notlar.Add("Önceki dönemde tahsilat yoktu.");
        }
        else
        {
            decimal oran = (rapor.ToplamUsd - onceki.ToplamUsd) / onceki.ToplamUsd;
            notlar.Add(oran >= 1m ? "Tahsilat önceki döneme göre çok arttı (iki katından fazla)."
                : oran > 0.1m ? "Tahsilat önceki döneme göre arttı."
                : oran < -0.5m ? "Tahsilat önceki döneme göre çok azaldı (yarısından az)."
                : oran < -0.1m ? "Tahsilat önceki döneme göre azaldı."
                : "Tahsilat önceki dönemle hemen hemen aynı.");
        }
        return notlar;
    }

    // =====================================================================
    // Talimatlar
    // =====================================================================

    // Hazır soru: program cevabı (liste, tutarlar, toplam) zaten gösterdi; yapay zekâ soruyu CEVAPLAMAZ,
    // sadece programın yazdığı notları 1-2 cümleyle yorumlar. Bu notlarda hiç sayı yoktur
    // (küçük model adetleri tutar sanabiliyor); bu yüzden yapay zekânın yazdığı her tutar uyarı alır.
    // İstem kısa tutulur, cevap da kısa sınırlanır: ikisi de hızı artırır.
    // Soru yapay zekâya gönderilmez: küçük model soruyu görünce kendisi cevaplamaya çalışıp "tutar belirtilmemiş"
    // gibi cümleler kuruyor. Görev sadece programın notlarını kısa ve nazik bir öneriye çevirmektir.
    private static AsistanIstegi KisaYorumIstegi(string programMetni, List<string> notlar, string kullaniciTuru)
    {
        string talimat =
            $"Sen Marsa liman asistanısın. GÖREVİN: aşağıdaki NOTLAR'ı bir {kullaniciTuru} için (\"siz\" diye hitap ederek) " +
            "Türkçe, en fazla 2 kısa ve nazik cümleyle yeniden yaz.\n" +
            "Sadece notlardaki bilgiyi kullan. Hiçbir sayı, tutar, para birimi, tarih veya şasi numarası yazma. " +
            "Özür dileme; \"belirtilmemiş\", \"bilgi yok\" deme. Madde işareti ve başlık kullanma.\n\n" +
            "NOTLAR:\n" + string.Join("\n", notlar.Select(n => "- " + n));

        // Bilinen tutar yok: hazır soruda yapay zekâ hiç tutar yazmamalı, yazarsa uyarı çıkar
        return new AsistanIstegi(programMetni, talimat, [new SohbetMesaji(true, "Notları 1-2 cümleyle yaz.")],
            KisaYorumParcasi, new HashSet<decimal>());
    }

    // Serbest soru: sabit talimatlar önce (yerel model istemin başını önbellekte tutar), veri en sonda
    private static AsistanIstegi SerbestIstek(string rolKurali, string veri, string? programMetni,
        IReadOnlyList<SohbetMesaji> gecmis)
    {
        string programNotu = programMetni == null
            ? ""
            : "Program bu sorunun listesini ve toplamını kullanıcıya ZATEN gösterdi; listeyi, şasi numaralarını ve " +
              "toplamı tekrar yazma, sadece kısaca açıkla.\n";

        string talimat = TemelKurallar() + rolKurali + programNotu + "\nVERİ:\n" + veri;

        List<SohbetMesaji> gonderilecek = gecmis.Skip(Math.Max(0, gecmis.Count - EnFazlaMesaj)).ToList();
        // Yapay zekâ sohbete her zaman kullanıcının mesajıyla başlamalı (Gemini kuralı)
        while (gonderilecek.Count > 0 && !gonderilecek[0].KullaniciMi)
        {
            gonderilecek.RemoveAt(0);
        }

        return new AsistanIstegi(programMetni, talimat, gonderilecek, SerbestCevapParcasi,
            Tutarlar(veri + "\n" + programMetni));
    }

    private static string TemelKurallar() =>
        "Sen Marsa liman araç ücret takip sisteminin asistanısın.\n" +
        "KURALLAR:\n" +
        "1. Sadece Türkçe, kısa cevap ver (en fazla 3 kısa cümle).\n" +
        "2. Bütün sayılar VERİ bölümünden gelir. KENDİN HESAP YAPMA: toplama, çıkarma, çarpma, gün sayma yapma ve " +
        "yeni sayı üretme. Tutarları VERİ'de yazdığı gibi (USD) aktar. Sorulan sayı VERİ'de yoksa " +
        "\"Bu bilgi bende yok\" de.\n" +
        "3. Hiçbir işlem yapamazsın (ödeme, talep, iptal, çıkış, kayıt değiştirme); işlemi ilgili personel yapar.\n" +
        "4. VERİ'de olmayan araç, tüccar veya gemi uydurma.\n";

    // Ücret kalemlerinin anlamı; sayılar Ayar tablosundan gelir (kodda sabit değil)
    private string UcretKurallari() =>
        "ÜCRET KALEMLERİNİN ANLAMI (kalem sorulursa bunlarla açıkla):\n" + UcretKurallariMaddeleri();

    private string UcretKurallariMaddeleri()
    {
        AracUcretiAyarlari ayar = _ayarServisi.AracAyarlari();
        int azami = _ucretServisi.AzamiSahaGunu();
        string tavan = (ayar.DegerTavanOrani * 100).ToString("0.##", Turkce);

        return "- Gün sayımı: gün parçası tam gün sayılır.\n" +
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

    private static bool IcerirMi(string metin, params string[] kelimeler) =>
        kelimeler.Any(k => metin.Contains(k, StringComparison.Ordinal));

    // " (SUV)" gibi kısa tür bilgisi (yoksa boş)
    private static string TurYazisi(AracSatiri satir) =>
        string.IsNullOrWhiteSpace(satir.Tur) ? "" : $" ({satir.Tur})";

    /// <summary>Tutar yazımı, örn. "145,30 USD". Testler de aynı biçimi kullanır.</summary>
    public static string Para(decimal tutar) => tutar.ToString("N2", Turkce) + " USD";

    private static string Yuzde(decimal parca, decimal toplam) =>
        toplam == 0 ? "%0" : "%" + Math.Round(parca / toplam * 100, 1).ToString("0.0", Turkce);

    private static string Tarih(DateTime zaman) => zaman.ToString("dd.MM.yyyy HH:mm", Turkce);

    private static string Gun(DateTime gun) => gun.ToString("dd.MM.yyyy", Turkce);
}
