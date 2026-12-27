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
    private readonly SahteRepository<OdemeTalebiKalemi> _kalemler = new();
    private readonly OzetServisi _servis;

    public OzetTestleri()
    {
        _servis = new OzetServisi(_gemiler, _araclar, _talepler, _makbuzlar, _rihtimlar, _kalemler);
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

    // 1 numaralı tüccarın ödenmiş, 2 numaralı tüccarın bekleyen araç talebi ve ödenmiş bir gemi talebi
    private void SonIslemVerisiHazirla()
    {
        var gun = new DateTime(2026, 1, 10);

        _gemiler.Ekle(new Gemi { Id = 5, Ad = "ÖRNEK-1" });
        _araclar.Ekle(new Arac { Id = 7, SasiNo = "ORNEK00001907", TuccarId = 1 });
        _araclar.Ekle(new Arac { Id = 8, SasiNo = "ORNEK00004821", TuccarId = 2 });

        _talepler.Ekle(new OdemeTalebi { Id = 1, TalepNo = "OT-1", TuccarId = 1, DuzenlemeTarihi = gun, Durum = OdemeTalebiDurumu.Odendi, ToplamUsd = 145.3m });
        _talepler.Ekle(new OdemeTalebi { Id = 2, TalepNo = "OT-2", TuccarId = 2, DuzenlemeTarihi = gun.AddHours(2), ToplamUsd = 117.7m });
        _talepler.Ekle(new OdemeTalebi { Id = 3, TalepNo = "OT-3", AcenteId = 1, GemiId = 5, DuzenlemeTarihi = gun.AddHours(3), Durum = OdemeTalebiDurumu.Odendi, ToplamUsd = 8400m });
        _kalemler.Ekle(new OdemeTalebiKalemi { OdemeTalebiId = 1, AracId = 7 });
        _kalemler.Ekle(new OdemeTalebiKalemi { OdemeTalebiId = 2, AracId = 8 });

        _makbuzlar.Ekle(new Makbuz { MakbuzNo = "MK-1", OdemeTalebiId = 1, OdemeTarihi = gun.AddHours(1), TutarUsd = 145.3m });
        _makbuzlar.Ekle(new Makbuz { MakbuzNo = "MK-2", OdemeTalebiId = 3, OdemeTarihi = gun.AddHours(4), TutarUsd = 8400m });
    }

    [Theory]
    [InlineData(KullaniciRolu.RihtimGozetmeni, new[] { "OT-3" })]
    [InlineData(KullaniciRolu.SahaGozetmeni, new[] { "OT-2", "OT-1" })]
    [InlineData(KullaniciRolu.SahaSorumlusu, new[] { "OT-3", "OT-2", "OT-1" })]
    [InlineData(KullaniciRolu.Maliye, new[] { "MK-2", "OT-3", "OT-2", "MK-1", "OT-1" })]
    [InlineData(KullaniciRolu.Mudur, new[] { "MK-2", "OT-3", "OT-2", "MK-1", "OT-1" })]
    [InlineData(KullaniciRolu.Tuccar, new[] { "MK-1", "OT-1" })]
    public void SonIslemler_HerRolSadeceKendiKayitlariniYenidenEskiyeGorur(KullaniciRolu rol, string[] beklenen)
    {
        SonIslemVerisiHazirla();

        List<SonIslem> islemler = _servis.SonIslemleriGetir(new Kullanici { Rol = rol, TuccarId = 1 });

        Assert.Equal(beklenen, islemler.Select(i => i.IslemNo));
    }

    [Fact]
    public void SonIslemler_SatirBilgileriDogrudur()
    {
        SonIslemVerisiHazirla();

        List<SonIslem> islemler = _servis.SonIslemleriGetir(new Kullanici { Rol = KullaniciRolu.Mudur });

        var gun = new DateTime(2026, 1, 10);
        Assert.Equal(new SonIslem("MK-2", "Makbuz (tahsilat)", "Gemi: ÖRNEK-1", gun.AddHours(4), OdemeTalebiDurumu.Odendi, 8400m, true), islemler[0]);
        Assert.Equal(new SonIslem("OT-3", "Rıhtım ücreti", "Gemi: ÖRNEK-1", gun.AddHours(3), OdemeTalebiDurumu.Odendi, 8400m, false), islemler[1]);
        Assert.Equal(new SonIslem("OT-2", "Araç ödeme talebi", "Şasi ...4821", gun.AddHours(2), OdemeTalebiDurumu.Bekliyor, 117.7m, false), islemler[2]);
        Assert.Equal(new SonIslem("MK-1", "Makbuz (tahsilat)", "Şasi ...1907", gun.AddHours(1), OdemeTalebiDurumu.Odendi, 145.3m, true), islemler[3]);
    }

    [Fact]
    public void SonIslemler_IptalEdilenTalepKendiDurumuylaGorunur()
    {
        _talepler.Ekle(new OdemeTalebi { Id = 1, TalepNo = "OT-1", TuccarId = 1, DuzenlemeTarihi = new DateTime(2026, 1, 10),
            Durum = OdemeTalebiDurumu.IptalEdildi, ToplamUsd = 50m });

        SonIslem islem = Assert.Single(_servis.SonIslemleriGetir(new Kullanici { Rol = KullaniciRolu.Mudur }));

        Assert.Equal(OdemeTalebiDurumu.IptalEdildi, islem.Durum);
        Assert.False(islem.MakbuzMu);
        Assert.Equal(50m, islem.TutarUsd);
    }

    [Fact]
    public void SonIslemler_EnYeniBesKayitlaSinirlidir()
    {
        for (int i = 1; i <= 7; i++)
        {
            _talepler.Ekle(new OdemeTalebi { Id = i, TalepNo = $"OT-{i}", TuccarId = 1, DuzenlemeTarihi = new DateTime(2026, 1, i) });
        }

        List<SonIslem> islemler = _servis.SonIslemleriGetir(new Kullanici { Rol = KullaniciRolu.Mudur });

        Assert.Equal(["OT-7", "OT-6", "OT-5", "OT-4", "OT-3"], islemler.Select(i => i.IslemNo));
    }

    [Fact]
    public void SonIslemler_KayitYoksaBosListeDoner()
    {
        Assert.Empty(_servis.SonIslemleriGetir(new Kullanici { Rol = KullaniciRolu.Mudur }));
    }

    [Fact]
    public void SonIslemler_TuccaraBagliOlmayanVeyaRolsuzKullaniciHataVerir()
    {
        Assert.Throws<InvalidOperationException>(() => _servis.SonIslemleriGetir(new Kullanici { Rol = KullaniciRolu.Tuccar }));
        Assert.Throws<ArgumentException>(() => _servis.SonIslemleriGetir(new Kullanici()));
    }
}
