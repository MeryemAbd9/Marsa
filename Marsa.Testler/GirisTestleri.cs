using Marsa.IsMantigi.Guvenlik;
using Marsa.IsMantigi.Servisler;
using Marsa.VeriErisim.Enumlar;
using Marsa.VeriErisim.Varliklar;

namespace Marsa.Testler;

/// <summary>
/// Şifre ve giriş testleri.
/// </summary>
public class GirisTestleri
{
    [Fact]
    public void DogruSifre_Kabul()
    {
        string hash = SifreHasher.Hashle("Deneme123!");

        Assert.True(SifreHasher.Dogrula("Deneme123!", hash));
    }

    [Fact]
    public void YanlisSifre_Red()
    {
        string hash = SifreHasher.Hashle("Deneme123!");

        Assert.False(SifreHasher.Dogrula("deneme123!", hash));
    }

    [Fact]
    public void AyniSifre_FarkliHashUretir()
    {
        Assert.NotEqual(SifreHasher.Hashle("Deneme123!"), SifreHasher.Hashle("Deneme123!"));
    }

    [Fact]
    public void IlkMudur_OlusturulurVeGirisYapar()
    {
        var servis = new GirisServisi(new SahteRepository<Kullanici>());
        servis.IlkMuduruOlustur("Deneme123!");

        Kullanici kullanici = servis.GirisYap("  MUDUR ", "Deneme123!");

        Assert.Equal("mudur", kullanici.KullaniciAdi);
    }

    [Fact]
    public void YanlisSifreyle_GirisYapilamaz()
    {
        var servis = new GirisServisi(new SahteRepository<Kullanici>());
        servis.IlkMuduruOlustur("Deneme123!");

        Assert.Throws<UnauthorizedAccessException>(() => servis.GirisYap("mudur", "yanlis"));
    }

    [Fact]
    public void PasifKullanici_GirisYapamaz()
    {
        var depo = new SahteRepository<Kullanici>();
        var servis = new GirisServisi(depo);
        servis.IlkMuduruOlustur("Deneme123!");
        depo.TumunuGetir()[0].Durum = HesapDurumu.Pasif;

        Assert.Throws<UnauthorizedAccessException>(() => servis.GirisYap("mudur", "Deneme123!"));
    }
}