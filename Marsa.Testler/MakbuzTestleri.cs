using Marsa.VeriErisim.Enumlar;
using Marsa.VeriErisim.Varliklar;

namespace Marsa.Testler;

/// <summary>
/// Ödeme alma ve makbuz kurallarını test eder: numara, yetki, talebin durumu ve süresi.
/// </summary>
public class MakbuzTestleri
{
    private readonly AracTestOrtami _ortam = new();

    [Fact]
    public void Odeme_MakbuzTutariTalebeEsitVeTalepIleAracOdendiOlur()
    {
        Arac arac = _ortam.GunlukArac(15);
        OdemeTalebi talep = _ortam.TalepCikar(arac);

        Makbuz makbuz = _ortam.Ode(talep);

        Assert.Equal(145.3m, makbuz.TutarUsd);
        Assert.Equal(talep.Id, makbuz.OdemeTalebiId);
        Assert.Equal(_ortam.Maliye.Id, makbuz.TahsilEdenKullaniciId);
        Assert.Equal(OdemeTalebiDurumu.Odendi, talep.Durum);
        Assert.Equal(AracDurumu.Odendi, arac.Durum);
    }

    [Fact]
    public void MakbuzNo_YilIcindeSiraylaArtar()
    {
        int yil = DateTime.Now.Year;
        Makbuz birinci = _ortam.Ode(_ortam.TalepCikar(_ortam.GunlukArac(3, "ORNEK00000A00001")));
        Makbuz ikinci = _ortam.Ode(_ortam.TalepCikar(_ortam.GunlukArac(3, "ORNEK00000A00002")));

        Assert.Equal($"MK-{yil}-00001", birinci.MakbuzNo);
        Assert.Equal($"MK-{yil}-00002", ikinci.MakbuzNo);
    }

    [Fact]
    public void MakbuzNo_GecenYilinMakbuzlariSayilmaz()
    {
        int yil = DateTime.Now.Year;
        _ortam.Makbuzlar.Ekle(new Makbuz { MakbuzNo = $"MK-{yil - 1}-00001", OdemeTarihi = new DateTime(yil - 1, 6, 1) });
        _ortam.Makbuzlar.Ekle(new Makbuz { MakbuzNo = $"MK-{yil - 1}-00002", OdemeTarihi = new DateTime(yil - 1, 6, 2) });

        Makbuz makbuz = _ortam.Ode(_ortam.TalepCikar(_ortam.GunlukArac(3)));

        Assert.Equal($"MK-{yil}-00001", makbuz.MakbuzNo);
    }

    [Fact]
    public void Odeme_IptalEdilmisTalepOdenemez()
    {
        OdemeTalebi talep = _ortam.TalepCikar(_ortam.GunlukArac(3));
        _ortam.TalepServisi.IptalEt(_ortam.SahaSorumlusu, talep.Id);

        Assert.Throws<InvalidOperationException>(() => _ortam.Ode(talep));
        Assert.Empty(_ortam.Makbuzlar.TumunuGetir());
    }

    [Fact]
    public void Odeme_AyniTalepIkinciKezOdenemez()
    {
        OdemeTalebi talep = _ortam.TalepCikar(_ortam.GunlukArac(3));
        _ortam.Ode(talep);

        Assert.Throws<InvalidOperationException>(() => _ortam.Ode(talep));
        Assert.Single(_ortam.Makbuzlar.TumunuGetir());
    }

    [Fact]
    public void Odeme_DunkuAracTalebiOdenemezIptalEdilipYenisiCikarilir()
    {
        Arac arac = _ortam.GunlukArac(3);
        OdemeTalebi talep = _ortam.TalepCikar(arac);
        talep.DuzenlemeTarihi = talep.DuzenlemeTarihi.AddDays(-1);

        Assert.Throws<InvalidOperationException>(() => _ortam.Ode(talep));
        Assert.Equal(OdemeTalebiDurumu.Bekliyor, talep.Durum);
        Assert.Equal(AracDurumu.OdemeTalebiCikarildi, arac.Durum);

        _ortam.TalepServisi.IptalEt(_ortam.SahaSorumlusu, talep.Id);
        _ortam.Ode(_ortam.TalepCikar(arac));
        Assert.Equal(AracDurumu.Odendi, arac.Durum);
    }

    [Fact]
    public void Odeme_OlmayanTalepIcinHataVerir()
    {
        Assert.Throws<InvalidOperationException>(() => _ortam.MakbuzServisi.OdemeAl(_ortam.Maliye, 999));
    }

    [Theory]
    [InlineData(KullaniciRolu.SahaSorumlusu)]
    [InlineData(KullaniciRolu.SahaGozetmeni)]
    [InlineData(KullaniciRolu.RihtimGozetmeni)]
    [InlineData(KullaniciRolu.Tuccar)]
    public void Odeme_YetkisizRolAlamaz(KullaniciRolu rol)
    {
        OdemeTalebi talep = _ortam.TalepCikar(_ortam.GunlukArac(3));
        var kullanici = new Kullanici { Id = 9, Rol = rol, TuccarId = 1 };

        Assert.Throws<UnauthorizedAccessException>(() => _ortam.MakbuzServisi.OdemeAl(kullanici, talep.Id));
        Assert.Equal(OdemeTalebiDurumu.Bekliyor, talep.Durum);
    }

    [Fact]
    public void Odeme_MudurDeAlabilir()
    {
        OdemeTalebi talep = _ortam.TalepCikar(_ortam.GunlukArac(3));

        _ortam.MakbuzServisi.OdemeAl(_ortam.Mudur, talep.Id);

        Assert.Equal(OdemeTalebiDurumu.Odendi, talep.Durum);
    }
}
