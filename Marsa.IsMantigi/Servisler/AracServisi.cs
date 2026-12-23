using Marsa.IsMantigi.Guvenlik;
using Marsa.VeriErisim.Depolar;
using Marsa.VeriErisim.Enumlar;
using Marsa.VeriErisim.Varliklar;

namespace Marsa.IsMantigi.Servisler;

/// <summary>
/// Araç kaydı, arama, çıkış ve 180 gün dolunca limana devir.
/// </summary>
public class AracServisi
{
    /// <summary>Aramada şasi numarasının son kaç hanesiyle aranabileceği.</summary>
    public const int SonHaneSayisi = 6;

    private readonly IAracRepository _araclar;
    private readonly IRepository<Gemi> _gemiler;
    private readonly IRepository<Tuccar> _tuccarlar;
    private readonly UcretServisi _ucretServisi;
    private readonly OdemeTalebiServisi _odemeTalebiServisi;

    public AracServisi(IAracRepository araclar, IRepository<Gemi> gemiler, IRepository<Tuccar> tuccarlar,
        UcretServisi ucretServisi, OdemeTalebiServisi odemeTalebiServisi)
    {
        _araclar = araclar;
        _gemiler = gemiler;
        _tuccarlar = tuccarlar;
        _ucretServisi = ucretServisi;
        _odemeTalebiServisi = odemeTalebiServisi;
    }

    /// <summary>Gemiden inen aracı sahaya kaydeder.</summary>
    public AracSatiri Kaydet(Kullanici yapan, AracBilgisi bilgi)
    {
        YetkiKontrolu.Dogrula(YetkiKontrolu.AracKaydiYapabilir(yapan.Rol));
        BilgileriKontrolEt(bilgi, null);

        var arac = new Arac { Durum = AracDurumu.Sahada };
        BilgileriYaz(arac, bilgi);
        _araclar.Ekle(arac);

        return SatirYap(arac);
    }

    /// <summary>Yanlış girilen bilgileri düzeltir. Ödeme talebi çıktıktan sonra düzeltilemez.</summary>
    public void Duzelt(Kullanici yapan, int aracId, AracBilgisi bilgi)
    {
        YetkiKontrolu.Dogrula(YetkiKontrolu.AracKaydiYapabilir(yapan.Rol));

        Arac arac = _araclar.IdIleGetir(aracId)
            ?? throw new InvalidOperationException("Araç bulunamadı.");

        if (arac.Durum != AracDurumu.Sahada || _odemeTalebiServisi.AracinGecerliTalebiVarMi(arac.Id))
        {
            throw new InvalidOperationException("Ödeme talebi çıkan, çıkış yapan veya devredilen aracın bilgileri değiştirilemez.");
        }
        BilgileriKontrolEt(bilgi, arac);

        BilgileriYaz(arac, bilgi);
        _araclar.Guncelle(arac);
    }

    /// <summary>
    /// Tam şasi numarasıyla veya son 6 hanesiyle arar (büyük/küçük harf fark etmez). Tüccar sadece kendi araçlarını görür.
    /// </summary>
    public List<AracSatiri> SasiNoIleAra(Kullanici yapan, string aranan)
    {
        YetkiKontrolu.Dogrula(YetkiKontrolu.AraclariGorebilir(yapan.Rol));

        int? tuccarId = null;
        if (yapan.Rol == KullaniciRolu.Tuccar)
        {
            tuccarId = yapan.TuccarId
                ?? throw new UnauthorizedAccessException("Hesabınız bir tüccara bağlı değil.");
        }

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

        return bulunanlar
            .DistinctBy(a => a.Id)
            .Where(a => tuccarId == null || a.TuccarId == tuccarId)
            .OrderBy(a => a.SasiNo)
            .Select(SatirYap)
            .ToList();
    }

    /// <summary>
    /// Aracın sahadan çıkışı. Tam ödeme yoksa veya ödemeden sonra ardiye arttıysa (fark ödenmediyse) çıkamaz.
    /// </summary>
    public void CikisYap(Kullanici yapan, string sasiNo, DateTime zaman)
    {
        YetkiKontrolu.Dogrula(YetkiKontrolu.AracKaydiYapabilir(yapan.Rol));
        Arac arac = Bul(sasiNo);

        switch (arac.Durum)
        {
            case AracDurumu.Cikti:
                throw new InvalidOperationException("Araç zaten çıkış yaptı.");
            case AracDurumu.LimanaDevredildi:
                throw new InvalidOperationException("Limana devredilmiş araç çıkış yapamaz.");
            case AracDurumu.Sahada:
            case AracDurumu.OdemeTalebiCikarildi:
                throw new InvalidOperationException("Ödeme yapılmadan araç çıkış yapamaz.");
        }

        if (zaman > DateTime.Now)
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
        if (_ucretServisi.AzamiSureGectiMi(arac, zaman))
        {
            throw new InvalidOperationException("Araç azami saha süresini geçti. Çıkış yapılamaz; araç limana devredilmelidir.");
        }

        AracBorcu borc = _odemeTalebiServisi.AracBorcuHesapla(arac.Id, zaman);
        if (borc.Kalan > 0)
        {
            throw new InvalidOperationException(
                $"Ödemeden sonra ardiye arttı ({borc.Kalan:0.##} USD). Fark için talep çıkarılıp ödenmeden araç çıkamaz.");
        }

        arac.SahaCikisZamani = zaman;
        arac.Durum = AracDurumu.Cikti;
        _araclar.Guncelle(arac);
    }

    /// <summary>Azami saha süresini geçmiş, henüz çıkmamış ve devredilmemiş araçlar (en eskisi önce).</summary>
    public List<AracSatiri> SuresiDolanlariGetir(Kullanici yapan)
    {
        YetkiKontrolu.Dogrula(YetkiKontrolu.LimanaDevredebilir(yapan.Rol));
        DateTime simdi = DateTime.Now;

        return _araclar.SahadakiAraclar()
            .Where(a => (a.Durum is AracDurumu.Sahada or AracDurumu.OdemeTalebiCikarildi or AracDurumu.Odendi)
                     && _ucretServisi.AzamiSureGectiMi(a, simdi))
            .OrderBy(a => a.SahaGirisZamani)
            .Select(SatirYap)
            .ToList();
    }

    /// <summary>Azami saha süresini geçen aracı limana devreder. Bekleyen talep varsa önce iptal edilmelidir.</summary>
    public void LimanaDevret(Kullanici yapan, string sasiNo)
    {
        YetkiKontrolu.Dogrula(YetkiKontrolu.LimanaDevredebilir(yapan.Rol));
        Arac arac = Bul(sasiNo);

        switch (arac.Durum)
        {
            case AracDurumu.Cikti:
                throw new InvalidOperationException("Çıkış yapmış araç limana devredilemez.");
            case AracDurumu.LimanaDevredildi:
                throw new InvalidOperationException("Araç zaten limana devredildi.");
            case AracDurumu.OdemeTalebiCikarildi:
                throw new InvalidOperationException("Aracın bekleyen ödeme talebi var. Önce talebi iptal edin.");
        }

        if (!_ucretServisi.AzamiSureGectiMi(arac, DateTime.Now))
        {
            throw new InvalidOperationException("Araç henüz azami saha süresini doldurmadı.");
        }

        arac.Durum = AracDurumu.LimanaDevredildi;
        _araclar.Guncelle(arac);
    }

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
        if (bilgi.SahaGirisZamani > DateTime.Now)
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

    private AracSatiri SatirYap(Arac arac) =>
        new(arac.Id, arac.SasiNo, arac.Tur, arac.Renk, arac.AgirlikTon, arac.DegerUsd, arac.BosaltmaYontemi,
            _gemiler.IdIleGetir(arac.GemiId)?.Ad ?? string.Empty,
            _tuccarlar.IdIleGetir(arac.TuccarId)?.AdSoyad ?? string.Empty,
            arac.SahaGirisZamani, arac.SahaCikisZamani, arac.Durum);

    private static string? BosIseNull(string? metin) =>
        string.IsNullOrWhiteSpace(metin) ? null : metin.Trim();

    private Arac Bul(string sasiNo)
    {
        return _araclar.SasiNoIleBul(sasiNo ?? string.Empty)
            ?? throw new InvalidOperationException($"'{sasiNo}' şasi numaralı araç bulunamadı.");
    }
}
