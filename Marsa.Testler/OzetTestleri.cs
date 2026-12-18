using Marsa.IsMantigi.Servisler;
using Marsa.VeriErisim.Enumlar;
using Marsa.VeriErisim.Varliklar;

namespace Marsa.Testler;

/// <summary>
/// Ana sayfa kartlarının sayılarını ve rollere göre gizliliğini test eder.
/// </summary>
public class OzetTestleri
{
    private readonly SahteRepository<Gemi> _gemiler = new();
    private readonly SahteRepository<Arac> _araclar = new();
    private readonly SahteRepository<OdemeTalebi> _talepler = new();
    private readonly SahteRepository<Makbuz> _makbuzlar = new();
    private readonly SahteRepository<Rihtim> _rihtimlar = new();
    private readonly OzetServisi _servis;

    public OzetTestleri()
    {
        _servis = new OzetServisi(_gemiler, _araclar, _talepler, _makbuzlar, _rihtimlar);
    }

    private decimal Deger(OzetTuru tur, KullaniciRolu rol = KullaniciRolu.Mudur, int? tuccarId = null)
    {
        var kullanici = new Kullanici { Rol = rol, TuccarId = tuccarId };
        return _servis.OzetGetir(kullanici).Single(o => o.Tur == tur).Deger;
    }

    [Fact]
    public void AyrilanGemi_RihtimdaSayilmaz()
    {
        _gemiler.Ekle(new Gemi());
        _gemiler.Ekle(new Gemi { AyrilisZamani = DateTime.Now });

        Assert.Equal(1, Deger(OzetTuru.RihtimdakiGemiler));
    }

    [Fact]
    public void CikanVeDevredilenArac_SahadaSayilmaz()
    {
        foreach (AracDurumu durum in Enum.GetValues<AracDurumu>())
        {
            _araclar.Ekle(new Arac { Durum = durum });
        }

        // Sahada + OdemeTalebiCikarildi + Odendi
        Assert.Equal(3, Deger(OzetTuru.SahadakiAraclar));
    }

    [Fact]
    public void SadeceBekleyenTalepler_Sayilir()
    {
        foreach (OdemeTalebiDurumu durum in Enum.GetValues<OdemeTalebiDurumu>())
        {
            _talepler.Ekle(new OdemeTalebi { Durum = durum });
        }

        Assert.Equal(1, Deger(OzetTuru.BekleyenTalepler));
    }

    [Fact]
    public void Tahsilat_SadeceBugunkuMakbuzlariToplar()
    {
        _makbuzlar.Ekle(new Makbuz { OdemeTarihi = DateTime.Today, TutarUsd = 100.50m });
        _makbuzlar.Ekle(new Makbuz { OdemeTarihi = DateTime.Today.AddHours(12), TutarUsd = 45.30m });
        _makbuzlar.Ekle(new Makbuz { OdemeTarihi = DateTime.Today.AddSeconds(-1), TutarUsd = 999m });

        Assert.Equal(145.80m, Deger(OzetTuru.BugunkuTahsilat));
    }

    [Fact]
    public void Tuccar_SadeceKendiKayitlariniSayar()
    {
        _araclar.Ekle(new Arac { TuccarId = 1 });
        _araclar.Ekle(new Arac { TuccarId = 2 });
        _araclar.Ekle(new Arac { TuccarId = 2 });
        _talepler.Ekle(new OdemeTalebi { TuccarId = 1 });
        _talepler.Ekle(new OdemeTalebi { TuccarId = 2 });
        _talepler.Ekle(new OdemeTalebi { AcenteId = 1 });

        Assert.Equal(1, Deger(OzetTuru.SahadakiAraclar, KullaniciRolu.Tuccar, 1));
        Assert.Equal(1, Deger(OzetTuru.BekleyenTalepler, KullaniciRolu.Tuccar, 1));
    }

    [Fact]
    public void TuccaraBagliOlmayanTuccarKullanicisi_HataVerir()
    {
        var kullanici = new Kullanici { Rol = KullaniciRolu.Tuccar };

        Assert.Throws<InvalidOperationException>(() => _servis.OzetGetir(kullanici));
    }

    [Fact]
    public void LimanOzeti_SadeceAyrilmamisGemisiOlanRihtimDoludur()
    {
        _rihtimlar.Ekle(new Rihtim { Id = 2, Numara = 14 });
        _rihtimlar.Ekle(new Rihtim { Id = 1, Numara = 9 });
        _gemiler.Ekle(new Gemi { RihtimId = 1 });
        _gemiler.Ekle(new Gemi { RihtimId = 2, AyrilisZamani = DateTime.Now });

        LimanOzeti ozet = _servis.LimanOzetiGetir(new Kullanici { Rol = KullaniciRolu.Mudur })!;

        Assert.Equal(2, ozet.ToplamRihtim);
        Assert.Equal(1, ozet.DoluRihtim);
        Assert.Equal([new RihtimBilgisi(9, true), new RihtimBilgisi(14, false)], ozet.Rihtimlar);
    }

    [Fact]
    public void LimanOzeti_SadeceBuAyGelenleriSayar()
    {
        var ayBasi = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
        DateTime[] zamanlar = [ayBasi, ayBasi.AddSeconds(-1), ayBasi.AddYears(-1)];
        foreach (DateTime zaman in zamanlar)
        {
            _gemiler.Ekle(new Gemi { YanasmaZamani = zaman });
            _araclar.Ekle(new Arac { SahaGirisZamani = zaman });
        }

        LimanOzeti ozet = _servis.LimanOzetiGetir(new Kullanici { Rol = KullaniciRolu.Mudur })!;

        Assert.Equal(1, ozet.BuAyGelenGemi);
        Assert.Equal(1, ozet.BuAyGelenArac);
    }

    [Theory]
    [InlineData(KullaniciRolu.RihtimGozetmeni, true)]
    [InlineData(KullaniciRolu.SahaGozetmeni, true)]
    [InlineData(KullaniciRolu.SahaSorumlusu, true)]
    [InlineData(KullaniciRolu.Maliye, true)]
    [InlineData(KullaniciRolu.Mudur, true)]
    [InlineData(KullaniciRolu.Tuccar, false)]
    public void LimanOzeti_TuccaraVerilmez(KullaniciRolu rol, bool gorurMu)
    {
        LimanOzeti? ozet = _servis.LimanOzetiGetir(new Kullanici { Rol = rol, TuccarId = 1 });

        Assert.Equal(gorurMu, ozet != null);
    }

    [Theory]
    [InlineData(KullaniciRolu.RihtimGozetmeni, new[] { OzetTuru.RihtimdakiGemiler, OzetTuru.SahadakiAraclar })]
    [InlineData(KullaniciRolu.SahaGozetmeni, new[] { OzetTuru.RihtimdakiGemiler, OzetTuru.SahadakiAraclar })]
    [InlineData(KullaniciRolu.SahaSorumlusu, new[] { OzetTuru.RihtimdakiGemiler, OzetTuru.SahadakiAraclar, OzetTuru.BekleyenTalepler })]
    [InlineData(KullaniciRolu.Maliye, new[] { OzetTuru.BekleyenTalepler, OzetTuru.BugunkuTahsilat })]
    [InlineData(KullaniciRolu.Mudur, new[] { OzetTuru.RihtimdakiGemiler, OzetTuru.SahadakiAraclar, OzetTuru.BekleyenTalepler, OzetTuru.BugunkuTahsilat })]
    [InlineData(KullaniciRolu.Tuccar, new[] { OzetTuru.SahadakiAraclar, OzetTuru.BekleyenTalepler })]
    public void HerRol_SadeceIzinliKartlariGorur(KullaniciRolu rol, OzetTuru[] beklenen)
    {
        var kullanici = new Kullanici { Rol = rol, TuccarId = 1 };

        Assert.Equal(beklenen, _servis.OzetGetir(kullanici).Select(o => o.Tur));
    }
}
