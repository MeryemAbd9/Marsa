using Marsa.VeriErisim.Depolar;
using Marsa.VeriErisim.Enumlar;
using Marsa.VeriErisim.Varliklar;

namespace Marsa.IsMantigi.Servisler;

/// <summary>
/// Ana sayfadaki istatistik kartlarının türü.
/// </summary>
public enum OzetTuru
{
    RihtimdakiGemiler = 1,
    SahadakiAraclar = 2,
    BekleyenTalepler = 3,
    BugunkuTahsilat = 4
}

/// <summary>
/// Tek bir istatistik kartının verisi. Tahsilatta değer USD, diğerlerinde adettir.
/// </summary>
public record OzetBilgisi(OzetTuru Tur, string Baslik, decimal Deger);

/// <summary>
/// Ana sayfa kartlarının sayılarını hesaplar. Her rol sadece izinli olduğu kartları alır.
/// </summary>
public class OzetServisi
{
    private readonly IRepository<Gemi> _gemiler;
    private readonly IRepository<Arac> _araclar;
    private readonly IRepository<OdemeTalebi> _talepler;
    private readonly IRepository<Makbuz> _makbuzlar;

    public OzetServisi(IRepository<Gemi> gemiler, IRepository<Arac> araclar, IRepository<OdemeTalebi> talepler, IRepository<Makbuz> makbuzlar)
    {
        _gemiler = gemiler;
        _araclar = araclar;
        _talepler = talepler;
        _makbuzlar = makbuzlar;
    }

    /// <summary>Kullanıcının görebileceği kartları sırasıyla verir.</summary>
    public List<OzetBilgisi> OzetGetir(Kullanici kullanici)
    {
        if (kullanici.Rol == KullaniciRolu.Tuccar)
        {
            return TuccarOzeti(kullanici);
        }

        return IzinliKartlar(kullanici.Rol).Select(OzetHesapla).ToList();
    }

    private static OzetTuru[] IzinliKartlar(KullaniciRolu rol)
    {
        return rol switch
        {
            KullaniciRolu.RihtimGozetmeni or KullaniciRolu.SahaGozetmeni =>
                [OzetTuru.RihtimdakiGemiler, OzetTuru.SahadakiAraclar],

            KullaniciRolu.SahaSorumlusu =>
                [OzetTuru.RihtimdakiGemiler, OzetTuru.SahadakiAraclar, OzetTuru.BekleyenTalepler],

            KullaniciRolu.Maliye =>
                [OzetTuru.BekleyenTalepler, OzetTuru.BugunkuTahsilat],

            // Müdür bütün kartları görür
            KullaniciRolu.Mudur => Enum.GetValues<OzetTuru>(),

            _ => throw new ArgumentException("Kullanıcının rolü tanımlı değil.")
        };
    }

    private OzetBilgisi OzetHesapla(OzetTuru tur)
    {
        return tur switch
        {
            OzetTuru.RihtimdakiGemiler => new OzetBilgisi(tur, "Rıhtımdaki gemiler",
                _gemiler.TumunuGetir().Count(g => g.AyrilisZamani == null)),

            OzetTuru.SahadakiAraclar => new OzetBilgisi(tur, "Sahadaki araçlar",
                _araclar.TumunuGetir().Count(SahadaMi)),

            OzetTuru.BekleyenTalepler => new OzetBilgisi(tur, "Bekleyen ödeme talepleri",
                _talepler.TumunuGetir().Count(BekliyorMu)),

            OzetTuru.BugunkuTahsilat => new OzetBilgisi(tur, "Bugünkü tahsilat",
                _makbuzlar.TumunuGetir().Where(m => m.OdemeTarihi.Date == DateTime.Today).Sum(m => m.TutarUsd)),

            _ => throw new ArgumentException("Özet türü tanımlı değil.")
        };
    }

    // Tüccar sadece kendi araçlarını ve taleplerini sayabilir
    private List<OzetBilgisi> TuccarOzeti(Kullanici kullanici)
    {
        int tuccarId = kullanici.TuccarId
            ?? throw new InvalidOperationException("Bu kullanıcı bir tüccara bağlı değil.");

        int aracSayisi = _araclar.TumunuGetir().Count(a => a.TuccarId == tuccarId && SahadaMi(a));
        int talepSayisi = _talepler.TumunuGetir().Count(t => t.TuccarId == tuccarId && BekliyorMu(t));

        return
        [
            new OzetBilgisi(OzetTuru.SahadakiAraclar, "Sahadaki araçlarım", aracSayisi),
            new OzetBilgisi(OzetTuru.BekleyenTalepler, "Bekleyen taleplerim", talepSayisi)
        ];
    }

    // Çıkan ve limana devredilen araçlar sahada sayılmaz
    private static bool SahadaMi(Arac arac) =>
        arac.Durum is AracDurumu.Sahada or AracDurumu.OdemeTalebiCikarildi or AracDurumu.Odendi;

    private static bool BekliyorMu(OdemeTalebi talep) =>
        talep.Durum == OdemeTalebiDurumu.Bekliyor;
}
