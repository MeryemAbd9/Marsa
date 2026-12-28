using System.Globalization;
using Marsa.IsMantigi.Guvenlik;
using Marsa.IsMantigi.Hesaplama;
using Marsa.VeriErisim.Depolar;
using Marsa.VeriErisim.Enumlar;
using Marsa.VeriErisim.Varliklar;

namespace Marsa.IsMantigi.Servisler;

/// <summary>
/// Araç kaydı, liste, arama, detay, çıkış ve 180 gün dolunca limana devir.
/// </summary>
public class AracServisi
{
    /// <summary>Aramada şasi numarasının son kaç hanesiyle aranabileceği.</summary>
    public const int SonHaneSayisi = 6;

    private static readonly CultureInfo Turkce = CultureInfo.GetCultureInfo("tr-TR");

    private readonly IAracRepository _araclar;
    private readonly IRepository<Gemi> _gemiler;
    private readonly IRepository<Tuccar> _tuccarlar;
    private readonly UcretServisi _ucretServisi;
    private readonly OdemeTalebiServisi _odemeTalebiServisi;
    private readonly ISaat _saat;

    public AracServisi(IAracRepository araclar, IRepository<Gemi> gemiler, IRepository<Tuccar> tuccarlar,
        UcretServisi ucretServisi, OdemeTalebiServisi odemeTalebiServisi, ISaat? saat = null)
    {
        _araclar = araclar;
        _gemiler = gemiler;
        _tuccarlar = tuccarlar;
        _ucretServisi = ucretServisi;
        _odemeTalebiServisi = odemeTalebiServisi;
        _saat = saat ?? SistemSaati.Ornek;
    }

    /// <summary>Gemiden inen aracı sahaya kaydeder.</summary>
    public AracSatiri Kaydet(Kullanici yapan, AracBilgisi bilgi)
    {
        YetkiKontrolu.Dogrula(YetkiKontrolu.AracKaydiYapabilir(yapan.Rol));
        BilgileriKontrolEt(bilgi, null);

        var arac = new Arac { Durum = AracDurumu.Sahada };
        BilgileriYaz(arac, bilgi);
        _araclar.Ekle(arac);

        return SatirYap(arac, _saat.Simdi);
    }

    /// <summary>Yanlış girilen bilgileri düzeltir. Ödeme talebi çıktıktan sonra düzeltilemez.</summary>
    public void Duzelt(Kullanici yapan, int aracId, AracBilgisi bilgi)
    {
        YetkiKontrolu.Dogrula(YetkiKontrolu.AracKaydiYapabilir(yapan.Rol));

        Arac arac = _araclar.IdIleGetir(aracId)
            ?? throw new InvalidOperationException("Araç bulunamadı.");

        string? engel = DuzeltmeEngeli(arac);
        if (engel != null)
        {
            throw new InvalidOperationException(engel);
        }
        BilgileriKontrolEt(bilgi, arac);

        BilgileriYaz(arac, bilgi);
        _araclar.Guncelle(arac);
    }

    /// <summary>
    /// Bütün araçlar (en son sahaya gireni önce). Tüccar sadece kendi araçlarını alır.
    /// Ücret burada hesaplanmaz (liste hızlı olsun); ücret DetayGetir'dedir.
    /// </summary>
    public List<AracSatiri> AraclariGetir(Kullanici yapan)
    {
        YetkiKontrolu.Dogrula(YetkiKontrolu.AraclariGorebilir(yapan.Rol));
        int? tuccarId = TuccarFiltresi(yapan);
        DateTime simdi = _saat.Simdi;

        // Gemi ve tüccar adları her araç için ayrı ayrı sorulmasın diye bir kere okunur
        Dictionary<int, string> gemiAdlari = _gemiler.TumunuGetir().ToDictionary(g => g.Id, g => g.Ad);
        Dictionary<int, string> tuccarAdlari = _tuccarlar.TumunuGetir().ToDictionary(t => t.Id, t => t.AdSoyad);

        return _araclar.TumunuGetir()
            .Where(a => tuccarId == null || a.TuccarId == tuccarId)
            .OrderByDescending(a => a.SahaGirisZamani)
            .ThenByDescending(a => a.Id)
            .Select(a => SatirYap(a, simdi, gemiAdlari.GetValueOrDefault(a.GemiId), tuccarAdlari.GetValueOrDefault(a.TuccarId)))
            .ToList();
    }

    /// <summary>
    /// Tam şasi numarasıyla veya son 6 hanesiyle arar (büyük/küçük harf fark etmez). Tüccar sadece kendi araçlarını görür.
    /// </summary>
    public List<AracSatiri> SasiNoIleAra(Kullanici yapan, string aranan)
    {
        YetkiKontrolu.Dogrula(YetkiKontrolu.AraclariGorebilir(yapan.Rol));
        int? tuccarId = TuccarFiltresi(yapan);

        string metin = (aranan ?? string.Empty).Trim().ToUpperInvariant();
        if (metin.Length == 0)
        {
            throw new ArgumentException($"Şasi numarası veya son {SonHaneSayisi} hanesi girilmelidir.");
        }

        var bulunanlar = new List<Arac>();

        Arac? tamEslesen = _araclar.SasiNoIleBul(metin);
        if (tamEslesen != null)
        {
            bulunanlar.Add(tamEslesen);
        }
        if (metin.Length == SonHaneSayisi)
        {
            bulunanlar.AddRange(_araclar.SasiNoSonuIleBul(metin));
        }

        DateTime simdi = _saat.Simdi;
        return bulunanlar
            .DistinctBy(a => a.Id)
            .Where(a => tuccarId == null || a.TuccarId == tuccarId)
            .OrderBy(a => a.SasiNo)
            .Select(a => SatirYap(a, simdi))
            .ToList();
    }

    /// <summary>
    /// Seçilen aracın bilgileri, bugünkü (çıktıysa çıkıştaki) ücreti ve kullanıcının rolüne göre yapılabilecek işlemler.
    /// Tüccar sadece kendi aracını açabilir.
    /// </summary>
    public AracDetayi DetayGetir(Kullanici yapan, int aracId)
    {
        YetkiKontrolu.Dogrula(YetkiKontrolu.AraclariGorebilir(yapan.Rol));
        int? tuccarId = TuccarFiltresi(yapan);

        Arac arac = _araclar.IdIleGetir(aracId)
            ?? throw new InvalidOperationException("Araç bulunamadı.");
        if (tuccarId != null && arac.TuccarId != tuccarId)
        {
            throw new UnauthorizedAccessException("Bu aracı görme yetkiniz yok.");
        }

        DateTime simdi = _saat.Simdi;
        AracSatiri satir = SatirYap(arac, simdi);
        Gemi? gemi = _gemiler.IdIleGetir(arac.GemiId);
        bool sahada = SahadaMi(arac);

        // Devredilen aracın ücreti artık istenmez; çıkan aracın ücreti çıkış anına göre
        AracBorcu? borc = arac.Durum == AracDurumu.LimanaDevredildi
            ? null
            : _odemeTalebiServisi.AracBorcuHesapla(arac.Id, arac.SahaCikisZamani ?? simdi);

        KullaniciRolu rol = yapan.Rol;
        string? duzeltmeEngeli = YetkiKontrolu.AracKaydiYapabilir(rol) ? DuzeltmeEngeli(arac) : null;
        string? talepEngeli = YetkiKontrolu.TalepCikarabilir(rol) ? _odemeTalebiServisi.AracTalepEngeli(arac, simdi) : null;
        string? cikisEngeli = YetkiKontrolu.AracKaydiYapabilir(rol) ? CikisEngeli(arac, simdi) : null;
        string? devirEngeli = YetkiKontrolu.LimanaDevredebilir(rol) ? DevirEngeli(arac, simdi) : null;

        return new AracDetayi(
            satir,
            new AracBilgisi(arac.SasiNo, arac.Tur, arac.Renk, arac.AgirlikTon, arac.DegerUsd, arac.BosaltmaYontemi,
                arac.GemiId, arac.TuccarId, arac.SahaGirisZamani),
            gemi?.SeferNo ?? string.Empty,
            sahada ? Math.Max(0, _ucretServisi.AzamiSahaGunu() - satir.Gun) : null,
            borc == null ? [] : UcretKalemleri(borc.Ucret),
            borc?.Ucret.Toplam,
            borc?.Odenen ?? 0,
            borc?.Kalan ?? 0,
            borc?.BekleyenTalep?.TalepNo,
            Uyari(arac, satir, borc, simdi),
            YetkiKontrolu.AracKaydiYapabilir(rol) && duzeltmeEngeli == null, duzeltmeEngeli,
            YetkiKontrolu.TalepCikarabilir(rol) && talepEngeli == null, talepEngeli,
            YetkiKontrolu.AracKaydiYapabilir(rol) && cikisEngeli == null, cikisEngeli,
            YetkiKontrolu.LimanaDevredebilir(rol) && devirEngeli == null, devirEngeli);
    }

    /// <summary>
    /// Yeni araç / düzeltme formunun açılır listeleri: limandan ayrılmamış gemiler ve tüccarlar.
    /// Düzeltmede aracın kendi gemisi ayrılmış olsa bile listede kalır (gemi değişmezse sorun yok).
    /// </summary>
    public AracFormSecenekleri FormSecenekleri(Kullanici yapan, int? duzeltilenAracId = null)
    {
        YetkiKontrolu.Dogrula(YetkiKontrolu.AracKaydiYapabilir(yapan.Rol));

        int? mevcutGemiId = duzeltilenAracId == null ? null : _araclar.IdIleGetir(duzeltilenAracId.Value)?.GemiId;

        List<SecimSatiri> gemiler = _gemiler.TumunuGetir()
            .Where(g => g.AyrilisZamani == null || g.Id == mevcutGemiId)
            .OrderByDescending(g => g.YanasmaZamani)
            .Select(g => new SecimSatiri(g.Id, $"{g.Ad} (sefer {g.SeferNo})"))
            .ToList();

        List<SecimSatiri> tuccarlar = _tuccarlar.TumunuGetir()
            .OrderBy(t => t.AdSoyad, StringComparer.Create(Turkce, true))
            .Select(t => new SecimSatiri(t.Id, t.AdSoyad))
            .ToList();

        return new AracFormSecenekleri(gemiler, tuccarlar);
    }

    /// <summary>
    /// Aracın sahadan çıkışı. Tam ödeme yoksa veya ödemeden sonra ardiye arttıysa (fark ödenmediyse) çıkamaz.
    /// </summary>
    public void CikisYap(Kullanici yapan, string sasiNo, DateTime zaman)
    {
        YetkiKontrolu.Dogrula(YetkiKontrolu.AracKaydiYapabilir(yapan.Rol));
        Arac arac = Bul(sasiNo);

        string? durumEngeli = CikisDurumEngeli(arac);
        if (durumEngeli != null)
        {
            throw new InvalidOperationException(durumEngeli);
        }

        if (zaman > _saat.Simdi)
        {
            throw new ArgumentException("Gelecek bir tarih girilemez.");
        }
        if (zaman < arac.SahaGirisZamani)
        {
            throw new ArgumentException("Çıkış, saha girişinden önce olamaz.");
        }
        if (zaman < _odemeTalebiServisi.AracinSonOdenenTalepZamani(arac.Id))
        {
            throw new ArgumentException("Çıkış, ödenen talebin düzenlendiği zamandan önce olamaz.");
        }

        string? engel = CikisEngeli(arac, zaman);
        if (engel != null)
        {
            throw new InvalidOperationException(engel);
        }

        arac.SahaCikisZamani = zaman;
        arac.Durum = AracDurumu.Cikti;
        _araclar.Guncelle(arac);
    }

    /// <summary>Azami saha süresini geçmiş, henüz çıkmamış ve devredilmemiş araçlar (en eskisi önce).</summary>
    public List<AracSatiri> SuresiDolanlariGetir(Kullanici yapan)
    {
        YetkiKontrolu.Dogrula(YetkiKontrolu.LimanaDevredebilir(yapan.Rol));
        DateTime simdi = _saat.Simdi;

        return _araclar.SahadakiAraclar()
            .Where(a => SahadaMi(a) && _ucretServisi.AzamiSureGectiMi(a, simdi))
            .OrderBy(a => a.SahaGirisZamani)
            .Select(a => SatirYap(a, simdi))
            .ToList();
    }

    /// <summary>Azami saha süresini geçen aracı limana devreder. Bekleyen talep varsa önce iptal edilmelidir.</summary>
    public void LimanaDevret(Kullanici yapan, string sasiNo)
    {
        YetkiKontrolu.Dogrula(YetkiKontrolu.LimanaDevredebilir(yapan.Rol));
        Arac arac = Bul(sasiNo);

        string? engel = DevirEngeli(arac, _saat.Simdi);
        if (engel != null)
        {
            throw new InvalidOperationException(engel);
        }

        arac.Durum = AracDurumu.LimanaDevredildi;
        _araclar.Guncelle(arac);
    }

    // ---------- İşlem engelleri: null = yapılabilir, değilse nedeni ----------

    private string? DuzeltmeEngeli(Arac arac)
    {
        if (arac.Durum != AracDurumu.Sahada || _odemeTalebiServisi.AracinGecerliTalebiVarMi(arac.Id))
        {
            return "Ödeme talebi çıkan, çıkış yapan veya devredilen aracın bilgileri değiştirilemez.";
        }
        return null;
    }

    // Çıkışta önce aracın durumuna bakılır (zaman bilgisi gerekmez)
    private static string? CikisDurumEngeli(Arac arac) => arac.Durum switch
    {
        AracDurumu.Cikti => "Araç zaten çıkış yaptı.",
        AracDurumu.LimanaDevredildi => "Limana devredilmiş araç çıkış yapamaz.",
        AracDurumu.Sahada or AracDurumu.OdemeTalebiCikarildi => "Ödeme yapılmadan araç çıkış yapamaz.",
        _ => null
    };

    private string? CikisEngeli(Arac arac, DateTime zaman)
    {
        string? durumEngeli = CikisDurumEngeli(arac);
        if (durumEngeli != null)
        {
            return durumEngeli;
        }

        if (_ucretServisi.AzamiSureGectiMi(arac, zaman))
        {
            return "Araç azami saha süresini geçti. Çıkış yapılamaz; araç limana devredilmelidir.";
        }

        AracBorcu borc = _odemeTalebiServisi.AracBorcuHesapla(arac.Id, zaman);
        if (borc.Kalan > 0)
        {
            return $"Ödemeden sonra ardiye arttı ({borc.Kalan:0.##} USD). Fark için talep çıkarılıp ödenmeden araç çıkamaz.";
        }
        return null;
    }

    private string? DevirEngeli(Arac arac, DateTime zaman)
    {
        switch (arac.Durum)
        {
            case AracDurumu.Cikti:
                return "Çıkış yapmış araç limana devredilemez.";
            case AracDurumu.LimanaDevredildi:
                return "Araç zaten limana devredildi.";
            case AracDurumu.OdemeTalebiCikarildi:
                return "Aracın bekleyen ödeme talebi var. Önce talebi iptal edin.";
        }

        if (!_ucretServisi.AzamiSureGectiMi(arac, zaman))
        {
            return "Araç henüz azami saha süresini doldurmadı.";
        }
        return null;
    }

    // Detayın üstünde turuncu gösterilecek en önemli durum (yoksa null)
    private static string? Uyari(Arac arac, AracSatiri satir, AracBorcu? borc, DateTime simdi)
    {
        if (satir.SuresiDolduMu)
        {
            return "Araç azami saha süresini geçti. Talep, ödeme ve çıkış yapılamaz; sadece müdür limana devredebilir.";
        }

        OdemeTalebi? bekleyen = borc?.BekleyenTalep;
        if (bekleyen != null && bekleyen.DuzenlemeTarihi.Date != simdi.Date)
        {
            return $"{bekleyen.TalepNo} numaralı talebin süresi doldu (araç talebi sadece çıkarıldığı gün geçerlidir). " +
                   "Ücretler ekranından iptal edip yeni talep çıkarın.";
        }

        if (arac.Durum == AracDurumu.Odendi && borc?.Kalan > 0)
        {
            return "Ödemeden sonra ardiye arttı. Çıkış için fark talebi çıkarılıp ödenmelidir.";
        }
        return null;
    }

    // Bugünkü ücretin kalemleri (talep kalemleriyle aynı sıra)
    private static List<KalemSatiri> UcretKalemleri(AracUcretiSonucu ucret)
    {
        var kalemler = new List<KalemSatiri>();
        if (ucret.BosaltmaUcreti > 0)
        {
            kalemler.Add(new KalemSatiri("Mekanizmayla boşaltma", UcretTuru.Bosaltma, 1, ucret.BosaltmaUcreti, ucret.BosaltmaUcreti));
        }

        kalemler.Add(new KalemSatiri("Garaj ücreti", UcretTuru.Garaj, 1, ucret.GarajUcreti, ucret.GarajUcreti));

        if (ucret.ArdiyeGunu > 0)
        {
            kalemler.Add(new KalemSatiri($"Ardiye ({ucret.ArdiyeGunu} gün)", UcretTuru.Ardiye, ucret.ArdiyeGunu,
                ucret.ArdiyeUcreti / ucret.ArdiyeGunu, ucret.ArdiyeUcreti));
        }

        if (ucret.TavanUygulandiMi)
        {
            decimal indirim = ucret.Toplam - ucret.HesaplananToplam;
            kalemler.Add(new KalemSatiri("Değer tavanı indirimi", UcretTuru.TavanIndirimi, 1, indirim, indirim));
        }
        return kalemler;
    }

    // ---------- Yardımcılar ----------

    private void BilgileriKontrolEt(AracBilgisi bilgi, Arac? duzeltilen)
    {
        string sasiNo = (bilgi.SasiNo ?? string.Empty).Trim().ToUpperInvariant();

        if (sasiNo.Length == 0)
        {
            throw new ArgumentException("Şasi numarası boş olamaz.");
        }
        if (bilgi.AgirlikTon <= 0)
        {
            throw new ArgumentException("Ağırlık sıfırdan büyük olmalıdır.");
        }
        if (bilgi.DegerUsd <= 0)
        {
            throw new ArgumentException("Araç değeri sıfırdan büyük olmalıdır.");
        }
        if (!Enum.IsDefined(bilgi.BosaltmaYontemi))
        {
            throw new ArgumentException("Boşaltma yöntemi seçilmelidir.");
        }
        if (bilgi.GemiId == 0 || bilgi.TuccarId == 0)
        {
            throw new ArgumentException("Gemi ve tüccar seçilmelidir.");
        }

        Gemi gemi = _gemiler.IdIleGetir(bilgi.GemiId)
            ?? throw new InvalidOperationException("Seçilen gemi bulunamadı.");
        if (_tuccarlar.IdIleGetir(bilgi.TuccarId) == null)
        {
            throw new InvalidOperationException("Seçilen tüccar bulunamadı.");
        }

        // Ayrılmış gemiye yeni araç eklenmez; düzeltmede gemi değişmediyse sorun yok
        bool gemiDegisti = duzeltilen == null || duzeltilen.GemiId != bilgi.GemiId;
        if (gemiDegisti && gemi.AyrilisZamani != null)
        {
            throw new InvalidOperationException("Limandan ayrılmış gemiye araç kaydedilemez.");
        }

        if (bilgi.SahaGirisZamani == default)
        {
            throw new ArgumentException("Saha giriş zamanı girilmelidir.");
        }
        if (bilgi.SahaGirisZamani > _saat.Simdi)
        {
            throw new ArgumentException("Gelecek bir tarih girilemez.");
        }
        if (bilgi.SahaGirisZamani < gemi.YanasmaZamani)
        {
            throw new ArgumentException("Saha girişi, geminin yanaşmasından önce olamaz.");
        }
        if (bilgi.SahaGirisZamani > gemi.AyrilisZamani)
        {
            throw new ArgumentException("Saha girişi, geminin ayrılışından sonra olamaz.");
        }

        Arac? ayniSasi = _araclar.SasiNoIleBul(sasiNo);
        if (ayniSasi != null && ayniSasi.Id != duzeltilen?.Id)
        {
            throw new InvalidOperationException("Bu şasi numarasıyla kayıtlı bir araç zaten var.");
        }
    }

    private static void BilgileriYaz(Arac arac, AracBilgisi bilgi)
    {
        arac.SasiNo = bilgi.SasiNo;
        arac.Tur = BosIseNull(bilgi.Tur);
        arac.Renk = BosIseNull(bilgi.Renk);
        arac.AgirlikTon = bilgi.AgirlikTon;
        arac.DegerUsd = bilgi.DegerUsd;
        arac.BosaltmaYontemi = bilgi.BosaltmaYontemi;
        arac.GemiId = bilgi.GemiId;
        arac.TuccarId = bilgi.TuccarId;
        arac.SahaGirisZamani = bilgi.SahaGirisZamani;
    }

    // Tüccar sadece kendi araçlarını görür: onun tüccar numarası, diğer roller için null
    private static int? TuccarFiltresi(Kullanici yapan)
    {
        if (yapan.Rol != KullaniciRolu.Tuccar)
        {
            return null;
        }
        return yapan.TuccarId
            ?? throw new UnauthorizedAccessException("Hesabınız bir tüccara bağlı değil.");
    }

    // Henüz çıkmamış ve devredilmemiş
    private static bool SahadaMi(Arac arac) =>
        arac.Durum is AracDurumu.Sahada or AracDurumu.OdemeTalebiCikarildi or AracDurumu.Odendi;

    private AracSatiri SatirYap(Arac arac, DateTime simdi, string? gemiAdi = null, string? tuccarAdi = null)
    {
        int gun = GunHesabi.TamGunSayisi(arac.SahaGirisZamani, arac.SahaCikisZamani ?? simdi);
        bool suresiDoldu = SahadaMi(arac) && _ucretServisi.AzamiSureGectiMi(arac, simdi);

        return new AracSatiri(arac.Id, arac.SasiNo, arac.Tur, arac.Renk, arac.AgirlikTon, arac.DegerUsd, arac.BosaltmaYontemi,
            gemiAdi ?? _gemiler.IdIleGetir(arac.GemiId)?.Ad ?? string.Empty,
            tuccarAdi ?? _tuccarlar.IdIleGetir(arac.TuccarId)?.AdSoyad ?? string.Empty,
            arac.SahaGirisZamani, arac.SahaCikisZamani, arac.Durum, gun, suresiDoldu);
    }

    private static string? BosIseNull(string? metin) =>
        string.IsNullOrWhiteSpace(metin) ? null : metin.Trim();

    private Arac Bul(string sasiNo)
    {
        return _araclar.SasiNoIleBul(sasiNo ?? string.Empty)
            ?? throw new InvalidOperationException($"'{sasiNo}' şasi numaralı araç bulunamadı.");
    }
}
