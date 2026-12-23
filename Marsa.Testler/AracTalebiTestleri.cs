using Marsa.IsMantigi.Servisler;
using Marsa.VeriErisim.Enumlar;
using Marsa.VeriErisim.Varliklar;

namespace Marsa.Testler;

/// <summary>
/// Araç ödeme talebi, çıkış, ödemeden sonraki fark ve 180 gün dolunca limana devir kurallarını test eder.
/// </summary>
public class AracTalebiTestleri
{
    private readonly AracTestOrtami _ortam = new();

    // ---------- Talep ----------

    [Fact]
    public void Talep_KalemleriVeToplamiDogru_OrnekTutar145Virgul3()
    {
        // 1,5 ton, mekanizmayla, 15 gün = 75 + 42,7 + 10 x 2,76
        Arac arac = _ortam.GunlukArac(15);

        OdemeTalebi talep = _ortam.TalepCikar(arac);

        Assert.Equal(145.3m, talep.ToplamUsd);
        Assert.Equal([75m, 42.7m, 27.6m], talep.Kalemler.Select(k => k.TutarUsd));
        Assert.Equal(1, talep.TuccarId);
        Assert.Equal(_ortam.SahaSorumlusu.Id, talep.DuzenleyenKullaniciId);
        Assert.Equal(AracDurumu.OdemeTalebiCikarildi, arac.Durum);
    }

    [Fact]
    public void Talep_TavanAsilirsaIndirimKalemiEklenir()
    {
        // Değer 200 USD: tavan 100
        Arac arac = _ortam.GunlukArac(15, deger: 200);

        OdemeTalebi talep = _ortam.TalepCikar(arac);

        Assert.Equal(100m, talep.ToplamUsd);
        Assert.Equal(-45.3m, talep.Kalemler.Single(k => k.UcretTuru == UcretTuru.TavanIndirimi).TutarUsd);
        Assert.Equal(talep.ToplamUsd, talep.Kalemler.Sum(k => k.TutarUsd));
    }

    [Fact]
    public void Talep_BekleyenVarkenIkincisiCikmaz_IptaldenSonraAracSahadayaDoner()
    {
        Arac arac = _ortam.GunlukArac(3);
        OdemeTalebi talep = _ortam.TalepCikar(arac);

        Assert.Throws<InvalidOperationException>(() => _ortam.TalepCikar(arac));

        _ortam.TalepServisi.IptalEt(_ortam.SahaSorumlusu, talep.Id);
        Assert.Equal(AracDurumu.Sahada, arac.Durum);
        Assert.Equal(OdemeTalebiDurumu.IptalEdildi, talep.Durum);

        _ortam.TalepCikar(arac);
    }

    [Theory]
    [InlineData(KullaniciRolu.SahaGozetmeni)]
    [InlineData(KullaniciRolu.Maliye)]
    [InlineData(KullaniciRolu.RihtimGozetmeni)]
    [InlineData(KullaniciRolu.Tuccar)]
    public void Talep_YetkisizRolCikaramaz(KullaniciRolu rol)
    {
        Arac arac = _ortam.GunlukArac(3);
        var kullanici = new Kullanici { Id = 9, Rol = rol, TuccarId = 1 };

        Assert.Throws<UnauthorizedAccessException>(() => _ortam.TalepServisi.AracIcinOlustur(kullanici, arac.SasiNo));
        Assert.Equal(AracDurumu.Sahada, arac.Durum);
    }

    [Fact]
    public void Talep_OdenmisAracaFarkYoksaCikmaz()
    {
        Arac arac = _ortam.GunlukArac(3);
        _ortam.Ode(_ortam.TalepCikar(arac));

        Assert.Throws<InvalidOperationException>(() => _ortam.TalepCikar(arac));
    }

    // ---------- Çıkış ----------

    [Fact]
    public void Cikis_OdenmedenYapilamaz()
    {
        Arac arac = _ortam.GunlukArac(3);
        Assert.Throws<InvalidOperationException>(() => _ortam.CikisYap(arac));

        _ortam.TalepCikar(arac);
        Assert.Throws<InvalidOperationException>(() => _ortam.CikisYap(arac));
        Assert.Null(arac.SahaCikisZamani);
    }

    [Fact]
    public void Cikis_OdenenAracCikarVeIkinciKezCikamaz()
    {
        Arac arac = _ortam.GunlukArac(15);
        _ortam.Ode(_ortam.TalepCikar(arac));

        _ortam.CikisYap(arac);

        Assert.Equal(AracDurumu.Cikti, arac.Durum);
        Assert.NotNull(arac.SahaCikisZamani);
        Assert.Throws<InvalidOperationException>(() => _ortam.CikisYap(arac));
    }

    [Fact]
    public void Cikis_GelecekVeOdemeOncesiZamanReddedilir()
    {
        Arac arac = _ortam.GunlukArac(3);
        _ortam.Ode(_ortam.TalepCikar(arac));

        Assert.Throws<ArgumentException>(() =>
            _ortam.Servis.CikisYap(_ortam.SahaGozetmeni, arac.SasiNo, DateTime.Now.AddHours(1)));
        Assert.Throws<ArgumentException>(() =>
            _ortam.Servis.CikisYap(_ortam.SahaGozetmeni, arac.SasiNo, DateTime.Now.AddHours(-1)));
        Assert.Equal(AracDurumu.Odendi, arac.Durum);
    }

    [Fact]
    public void Cikis_OdemeGunundenSonraArdiyeArttiysaFarkOdenmedenCikamaz()
    {
        Arac arac = _ortam.GunlukArac(15);
        _ortam.Ode(_ortam.TalepCikar(arac));

        // Ödemeden sonra 2 gün geçti: 2 x 2,76 = 5,52 USD fark
        AracTestOrtami.GunGecir(arac, 2);
        InvalidOperationException hata = Assert.Throws<InvalidOperationException>(() => _ortam.CikisYap(arac));
        Assert.Contains("5.52", hata.Message.Replace(',', '.'));

        OdemeTalebi fark = _ortam.TalepCikar(arac);
        Assert.Equal(5.52m, fark.ToplamUsd);
        Assert.Equal(UcretTuru.Ardiye, Assert.Single(fark.Kalemler).UcretTuru);
        Assert.Throws<InvalidOperationException>(() => _ortam.CikisYap(arac));

        _ortam.Ode(fark);
        _ortam.CikisYap(arac);
        Assert.Equal(AracDurumu.Cikti, arac.Durum);
    }

    [Fact]
    public void Cikis_FarkTalebiIptalEdilirseAracOdendiDurumunaDoner()
    {
        Arac arac = _ortam.GunlukArac(15);
        _ortam.Ode(_ortam.TalepCikar(arac));
        AracTestOrtami.GunGecir(arac, 2);

        OdemeTalebi fark = _ortam.TalepCikar(arac);
        _ortam.TalepServisi.IptalEt(_ortam.SahaSorumlusu, fark.Id);

        Assert.Equal(AracDurumu.Odendi, arac.Durum);
    }

    [Fact]
    public void Cikis_TavanaUlasanAracaEkArdiyeCikmaz()
    {
        // Tavan zaten uygulandığı için geçen günler toplamı değiştirmez
        Arac arac = _ortam.GunlukArac(15, deger: 200);
        _ortam.Ode(_ortam.TalepCikar(arac));
        AracTestOrtami.GunGecir(arac, 5);

        _ortam.CikisYap(arac);
        Assert.Equal(AracDurumu.Cikti, arac.Durum);
    }

    [Fact]
    public void Cikis_YetkisizRolYapamaz()
    {
        Arac arac = _ortam.GunlukArac(3);
        _ortam.Ode(_ortam.TalepCikar(arac));

        Assert.Throws<UnauthorizedAccessException>(() =>
            _ortam.Servis.CikisYap(_ortam.SahaSorumlusu, arac.SasiNo, DateTime.Now));
    }

    // ---------- 180 gün ve limana devir ----------

    [Fact]
    public void Devir_180GundeReddedilir181GundeYapilir()
    {
        Arac arac180 = _ortam.GunlukArac(180, "ORNEK00000A00180");
        Arac arac181 = _ortam.GunlukArac(181, "ORNEK00000A00181");

        Assert.Throws<InvalidOperationException>(() => _ortam.Servis.LimanaDevret(_ortam.Mudur, arac180.SasiNo));

        _ortam.Servis.LimanaDevret(_ortam.Mudur, arac181.SasiNo);
        Assert.Equal(AracDurumu.LimanaDevredildi, arac181.Durum);
        Assert.Throws<InvalidOperationException>(() => _ortam.Servis.LimanaDevret(_ortam.Mudur, arac181.SasiNo));
    }

    [Fact]
    public void SureGecince_TalepOdemeVeCikisYasak()
    {
        Arac arac = _ortam.GunlukArac(180);
        OdemeTalebi talep = _ortam.TalepCikar(arac);

        // Talep çıktıktan sonra (aynı gün) araç 181. güne geçti
        AracTestOrtami.GunGecir(arac, 1);
        Assert.Throws<InvalidOperationException>(() => _ortam.Ode(talep));
        Assert.Equal(OdemeTalebiDurumu.Bekliyor, talep.Durum);

        _ortam.TalepServisi.IptalEt(_ortam.SahaSorumlusu, talep.Id);
        Assert.Throws<InvalidOperationException>(() => _ortam.TalepCikar(arac));
    }

    [Fact]
    public void SureGecince_OdenmisAracDaCikamazDevredilir()
    {
        Arac arac = _ortam.GunlukArac(179);
        _ortam.Ode(_ortam.TalepCikar(arac));
        AracTestOrtami.GunGecir(arac, 2);

        Assert.Throws<InvalidOperationException>(() => _ortam.CikisYap(arac));

        _ortam.Servis.LimanaDevret(_ortam.Mudur, arac.SasiNo);
        Assert.Equal(AracDurumu.LimanaDevredildi, arac.Durum);
    }

    [Fact]
    public void Devir_BekleyenTalepVarsaReddedilirIptaldenSonraYapilir()
    {
        Arac arac = _ortam.GunlukArac(180);
        OdemeTalebi talep = _ortam.TalepCikar(arac);
        AracTestOrtami.GunGecir(arac, 1);

        Assert.Throws<InvalidOperationException>(() => _ortam.Servis.LimanaDevret(_ortam.Mudur, arac.SasiNo));

        _ortam.TalepServisi.IptalEt(_ortam.SahaSorumlusu, talep.Id);
        _ortam.Servis.LimanaDevret(_ortam.Mudur, arac.SasiNo);
        Assert.Equal(AracDurumu.LimanaDevredildi, arac.Durum);
    }

    [Fact]
    public void Devir_CikmisAracDevredilemez()
    {
        Arac arac = _ortam.GunlukArac(15);
        _ortam.Ode(_ortam.TalepCikar(arac));
        _ortam.CikisYap(arac);

        // Eski kayıt: giriş tarihi 180 günden eski görünse bile
        AracTestOrtami.GunGecir(arac, 200);

        Assert.Throws<InvalidOperationException>(() => _ortam.Servis.LimanaDevret(_ortam.Mudur, arac.SasiNo));
        Assert.Equal(AracDurumu.Cikti, arac.Durum);
    }

    [Fact]
    public void DevredilenArac_EskiTalepleGeriDonmez()
    {
        // Eski veride talebi bekleyen ama devredilmiş bir araç
        Arac arac = _ortam.GunlukArac(3);
        OdemeTalebi talep = _ortam.TalepCikar(arac);
        arac.Durum = AracDurumu.LimanaDevredildi;

        Assert.Throws<InvalidOperationException>(() => _ortam.Ode(talep));
        Assert.Equal(AracDurumu.LimanaDevredildi, arac.Durum);

        _ortam.TalepServisi.IptalEt(_ortam.SahaSorumlusu, talep.Id);
        Assert.Equal(AracDurumu.LimanaDevredildi, arac.Durum);
    }

    [Fact]
    public void SuresiDolanlar_CikmamisVeDevredilmemisAraclariEnEskiOnceVerir()
    {
        _ortam.GunlukArac(100, "ORNEK00000A00100");
        _ortam.GunlukArac(181, "ORNEK00000A00181");
        Arac talepli = _ortam.GunlukArac(180, "ORNEK00000A00190");
        _ortam.TalepCikar(talepli);
        AracTestOrtami.GunGecir(talepli, 10);
        Arac devredilen = _ortam.GunlukArac(200, "ORNEK00000A00200");
        _ortam.Servis.LimanaDevret(_ortam.Mudur, devredilen.SasiNo);

        List<AracSatiri> liste = _ortam.Servis.SuresiDolanlariGetir(_ortam.Mudur);

        Assert.Equal(["ORNEK00000A00190", "ORNEK00000A00181"], liste.Select(a => a.SasiNo));
    }

    [Theory]
    [InlineData(KullaniciRolu.SahaGozetmeni)]
    [InlineData(KullaniciRolu.SahaSorumlusu)]
    [InlineData(KullaniciRolu.Maliye)]
    public void Devir_SadeceMudurYapar(KullaniciRolu rol)
    {
        Arac arac = _ortam.GunlukArac(181);
        var kullanici = new Kullanici { Id = 9, Rol = rol };

        Assert.Throws<UnauthorizedAccessException>(() => _ortam.Servis.LimanaDevret(kullanici, arac.SasiNo));
        Assert.Throws<UnauthorizedAccessException>(() => _ortam.Servis.SuresiDolanlariGetir(kullanici));
        Assert.Equal(AracDurumu.Sahada, arac.Durum);
    }
}
