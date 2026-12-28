using Marsa.IsMantigi.Hesaplama;
using Marsa.VeriErisim.Depolar;
using Marsa.VeriErisim.Sabitler;
using Marsa.VeriErisim.Varliklar;

namespace Marsa.IsMantigi.Servisler;

/// <summary>
/// Veritabanından bilgileri alıp ücret hesaplayıcılarını çalıştırır.
/// </summary>
public class UcretServisi
{
    private readonly IAracRepository _araclar;
    private readonly IRepository<Gemi> _gemiler;
    private readonly IRepository<Tarife> _tarifeler;
    private readonly AyarServisi _ayarServisi;
    private readonly ISaat _saat;

    public UcretServisi(IAracRepository araclar, IRepository<Gemi> gemiler, IRepository<Tarife> tarifeler, AyarServisi ayarServisi,
        ISaat? saat = null)
    {
        _araclar = araclar;
        _gemiler = gemiler;
        _tarifeler = tarifeler;
        _ayarServisi = ayarServisi;
        _saat = saat ?? SistemSaati.Ornek;
    }

    public AracUcretiSonucu AracUcretiHesapla(string sasiNo, DateTime? cikisZamani = null)
    {
        Arac? arac = _araclar.SasiNoIleBul(sasiNo);

        if (arac == null)
        {
            throw new InvalidOperationException($"'{sasiNo}' şasi numaralı araç bulunamadı.");
        }

        DateTime cikis = cikisZamani ?? arac.SahaCikisZamani ?? _saat.Simdi;

        var gecerliTarifeler = _tarifeler.TumunuGetir()
            .Where(t => t.GecerlilikBaslangici <= cikis)
            .OrderByDescending(t => t.GecerlilikBaslangici);

        var hesaplayici = new AracUcretiHesaplayici(_ayarServisi.AracAyarlari(), gecerliTarifeler);

        return hesaplayici.Hesapla(arac.AgirlikTon, arac.BosaltmaYontemi, arac.DegerUsd, arac.SahaGirisZamani, cikis);
    }

    /// <summary>
    /// Araç verilen anda azami saha gününü (180) geçtiyse true. Geçen araç için talep, ödeme ve çıkış yapılmaz; sadece limana devredilir.
    /// </summary>
    public bool AzamiSureGectiMi(Arac arac, DateTime zaman)
    {
        return GunHesabi.TamGunSayisi(arac.SahaGirisZamani, zaman) > AzamiSahaGunu();
    }

    /// <summary>Aracın sahada kalabileceği en fazla gün (ayarlardan, örn. 180).</summary>
    public int AzamiSahaGunu() => (int)_ayarServisi.Getir(AyarAnahtarlari.AzamiSahaGunu);

    public RihtimUcretiSonucu RihtimUcretiHesapla(int gemiId, DateTime? ayrilisZamani = null)
    {
        Gemi? gemi = _gemiler.IdIleGetir(gemiId);

        if (gemi == null)
        {
            throw new InvalidOperationException("Gemi bulunamadı.");
        }
        if (gemi.BosaltmaBitisZamani == null)
        {
            throw new InvalidOperationException("Geminin boşaltması henüz bitmedi.");
        }

        DateTime ayrilis = ayrilisZamani ?? gemi.AyrilisZamani ?? _saat.Simdi;

        var hesaplayici = new RihtimUcretiHesaplayici(_ayarServisi.RihtimAyarlari());

        return hesaplayici.Hesapla(gemi.BosAgirlikTon, gemi.YanasmaZamani, gemi.BosaltmaBitisZamani.Value, ayrilis);
    }
}