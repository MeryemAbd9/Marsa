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
/// Bir rıhtımın numarası ve şu an dolu olup olmadığı.
/// </summary>
public record RihtimBilgisi(int Numara, bool DoluMu);

/// <summary>
/// Limanın genel durumu: rıhtımlar ve bu ay gelen gemi/araç sayısı.
/// </summary>
public record LimanOzeti(List<RihtimBilgisi> Rihtimlar, int BuAyGelenGemi, int BuAyGelenArac)
{
    public int ToplamRihtim => Rihtimlar.Count;
    public int DoluRihtim => Rihtimlar.Count(r => r.DoluMu);
}

/// <summary>
/// "Son işlemler" tablosunun bir satırı: ödeme talebi veya makbuz.
/// Talep satırında Durum talebin kendi durumudur; makbuz satırında MakbuzMu true olur ve ekranda "Tahsil edildi" yazılır.
/// Tutar, talepte talebin toplamı, makbuzda tahsil edilen tutardır (USD).
/// </summary>
public record SonIslem(string IslemNo, string IslemTuru, string AracVeyaGemi, DateTime Tarih, OdemeTalebiDurumu Durum,
    decimal TutarUsd, bool MakbuzMu);

/// <summary>
/// Ana sayfa kartlarının sayılarını hesaplar. Her rol sadece izinli olduğu kartları alır.
/// </summary>
public class OzetServisi
{
    private const int SonIslemSayisi = 5;

    private readonly IRepository<Gemi> _gemiler;
    private readonly IRepository<Arac> _araclar;
    private readonly IRepository<OdemeTalebi> _talepler;
    private readonly IRepository<Makbuz> _makbuzlar;
    private readonly IRepository<Rihtim> _rihtimlar;
    private readonly IRepository<OdemeTalebiKalemi> _kalemler;

    public OzetServisi(IRepository<Gemi> gemiler, IRepository<Arac> araclar, IRepository<OdemeTalebi> talepler,
        IRepository<Makbuz> makbuzlar, IRepository<Rihtim> rihtimlar, IRepository<OdemeTalebiKalemi> kalemler)
    {
        _kalemler = kalemler;
        _rihtimlar = rihtimlar;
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

    /// <summary>
    /// Limanın genel durumunu verir. Tüccar sadece kendi kayıtlarını görebildiği için ona null döner.
    /// </summary>
    public LimanOzeti? LimanOzetiGetir(Kullanici kullanici)
    {
        if (!Enum.IsDefined(kullanici.Rol))
        {
            throw new ArgumentException("Kullanıcının rolü tanımlı değil.");
        }

        if (kullanici.Rol == KullaniciRolu.Tuccar)
        {
            return null;
        }

        List<Gemi> gemiler = _gemiler.TumunuGetir();

        List<RihtimBilgisi> rihtimlar = _rihtimlar.TumunuGetir()
            .OrderBy(r => r.Numara)
            .Select(r => new RihtimBilgisi(r.Numara, gemiler.Any(g => g.RihtimId == r.Id && g.AyrilisZamani == null)))
            .ToList();

        return new LimanOzeti(
            rihtimlar,
            gemiler.Count(g => BuAyMi(g.YanasmaZamani)),
            _araclar.TumunuGetir().Count(a => BuAyMi(a.SahaGirisZamani)));
    }

    /// <summary>
    /// En yeni ödeme talepleri ve makbuzları verir. Her rol sadece kendi işine ait kayıtları alır.
    /// </summary>
    public List<SonIslem> SonIslemleriGetir(Kullanici kullanici)
    {
        List<OdemeTalebi> talepler = GorebilecegiTalepler(kullanici);

        // Talep ve makbuz aynı listede dursun diye ikisi de (talep, makbuz) çifti yapılır
        var islemler = talepler
            .Select(t => (Talep: t, Makbuz: (Makbuz?)null, Tarih: t.DuzenlemeTarihi))
            .ToList();

        if (MakbuzGorebilirMi(kullanici.Rol))
        {
            islemler.AddRange(_makbuzlar.TumunuGetir().Join(talepler,
                m => m.OdemeTalebiId,
                t => t.Id,
                (m, t) => (Talep: t, Makbuz: (Makbuz?)m, Tarih: m.OdemeTarihi)));
        }

        return islemler
            .OrderByDescending(i => i.Tarih)
            .Take(SonIslemSayisi)
            .Select(i => i.Makbuz == null ? TalepSatiri(i.Talep) : MakbuzSatiri(i.Makbuz, i.Talep))
            .ToList();
    }

    private List<OdemeTalebi> GorebilecegiTalepler(Kullanici kullanici)
    {
        List<OdemeTalebi> talepler = _talepler.TumunuGetir();

        return kullanici.Rol switch
        {
            KullaniciRolu.RihtimGozetmeni => talepler.Where(GemiTalebiMi).ToList(),
            KullaniciRolu.SahaGozetmeni => talepler.Where(t => !GemiTalebiMi(t)).ToList(),
            KullaniciRolu.SahaSorumlusu or KullaniciRolu.Maliye or KullaniciRolu.Mudur => talepler,
            KullaniciRolu.Tuccar => TuccarinTalepleri(talepler, TuccarIdBul(kullanici)),
            _ => throw new ArgumentException("Kullanıcının rolü tanımlı değil.")
        };
    }

    private static List<OdemeTalebi> TuccarinTalepleri(List<OdemeTalebi> talepler, int tuccarId) =>
        talepler.Where(t => t.TuccarId == tuccarId).ToList();

    // Tüccar da makbuz görür, ama sadece kendi taleplerinin makbuzlarını
    private static bool MakbuzGorebilirMi(KullaniciRolu rol) =>
        rol is KullaniciRolu.Maliye or KullaniciRolu.Mudur or KullaniciRolu.Tuccar;

    // Rıhtım ücreti talebi gemiye, araç talebi tüccara bağlıdır
    private static bool GemiTalebiMi(OdemeTalebi talep) => talep.GemiId != null;

    private SonIslem TalepSatiri(OdemeTalebi talep) => new(
        talep.TalepNo,
        GemiTalebiMi(talep) ? "Rıhtım ücreti" : "Araç ödeme talebi",
        AracVeyaGemiAdi(talep),
        talep.DuzenlemeTarihi,
        talep.Durum,
        talep.ToplamUsd,
        MakbuzMu: false);

    private SonIslem MakbuzSatiri(Makbuz makbuz, OdemeTalebi talep) => new(
        makbuz.MakbuzNo,
        "Makbuz (tahsilat)",
        AracVeyaGemiAdi(talep),
        makbuz.OdemeTarihi,
        talep.Durum,
        makbuz.TutarUsd,
        MakbuzMu: true);

    // Şasi numarası uzun olduğu için sadece son 4 karakteri gösterilir
    private string AracVeyaGemiAdi(OdemeTalebi talep)
    {
        if (GemiTalebiMi(talep))
        {
            Gemi? gemi = _gemiler.TumunuGetir().FirstOrDefault(g => g.Id == talep.GemiId);
            return gemi == null ? "-" : $"Gemi: {gemi.Ad}";
        }

        int? aracId = _kalemler.TumunuGetir()
            .FirstOrDefault(k => k.OdemeTalebiId == talep.Id && k.AracId != null)?.AracId;
        Arac? arac = _araclar.TumunuGetir().FirstOrDefault(a => a.Id == aracId);
        if (arac == null)
        {
            return "-";
        }

        return arac.SasiNo.Length <= 4 ? $"Şasi {arac.SasiNo}" : $"Şasi ...{arac.SasiNo[^4..]}";
    }

    private static int TuccarIdBul(Kullanici kullanici) =>
        kullanici.TuccarId ?? throw new InvalidOperationException("Bu kullanıcı bir tüccara bağlı değil.");

    private static bool BuAyMi(DateTime zaman) =>
        zaman.Year == DateTime.Today.Year && zaman.Month == DateTime.Today.Month;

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
        int tuccarId = TuccarIdBul(kullanici);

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
