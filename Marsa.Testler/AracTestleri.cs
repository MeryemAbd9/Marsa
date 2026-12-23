using Marsa.IsMantigi.Servisler;
using Marsa.VeriErisim.Enumlar;
using Marsa.VeriErisim.Varliklar;

namespace Marsa.Testler;

/// <summary>
/// Araç kaydı, düzeltme ve şasi numarasıyla arama kurallarını test eder.
/// </summary>
public class AracTestleri
{
    private readonly AracTestOrtami _ortam = new();

    private AracSatiri Kaydet(AracBilgisi bilgi) => _ortam.Servis.Kaydet(_ortam.SahaGozetmeni, bilgi);

    // ---------- Kayıt ----------

    [Fact]
    public void Kayit_SahadaBaslarVeSasiNoBuyukHarfeCevrilir()
    {
        AracSatiri satir = Kaydet(AracTestOrtami.Bilgi(sasiNo: "  ornek00000a00001 "));

        Assert.Equal("ORNEK00000A00001", satir.SasiNo);
        Assert.Equal(AracDurumu.Sahada, satir.Durum);
        Assert.Equal("ÖRNEK-1", satir.GemiAdi);
        Assert.Equal("Örnek Tüccar A", satir.TuccarAdi);
    }

    [Fact]
    public void Kayit_AyniSasiNoKucukHarfVeBoslukluOlsaBileReddedilir()
    {
        Kaydet(AracTestOrtami.Bilgi());

        Assert.Throws<InvalidOperationException>(() => Kaydet(AracTestOrtami.Bilgi(sasiNo: " ornek00000a00001")));
    }

    [Fact]
    public void Kayit_EksikVeyaHataliBilgilerReddedilir()
    {
        Assert.Throws<ArgumentException>(() => Kaydet(AracTestOrtami.Bilgi(sasiNo: "  ")));
        Assert.Throws<ArgumentException>(() => Kaydet(AracTestOrtami.Bilgi(agirlik: 0)));
        Assert.Throws<ArgumentException>(() => Kaydet(AracTestOrtami.Bilgi(deger: 0)));
        Assert.Throws<ArgumentException>(() => Kaydet(AracTestOrtami.Bilgi(yontem: 0)));
        Assert.Throws<ArgumentException>(() => Kaydet(AracTestOrtami.Bilgi(yontem: (BosaltmaYontemi)99)));
        Assert.Throws<ArgumentException>(() => Kaydet(AracTestOrtami.Bilgi(gemiId: 0)));
        Assert.Throws<InvalidOperationException>(() => Kaydet(AracTestOrtami.Bilgi(gemiId: 99)));
        Assert.Throws<InvalidOperationException>(() => Kaydet(AracTestOrtami.Bilgi(tuccarId: 99)));

        Assert.Empty(_ortam.Araclar.TumunuGetir());
    }

    [Fact]
    public void Kayit_AyrilmisGemiyeYapilamaz()
    {
        Assert.Throws<InvalidOperationException>(() =>
            Kaydet(AracTestOrtami.Bilgi(gemiId: AracTestOrtami.AyrilanGemiId, giris: DateTime.Now.AddDays(-22))));
    }

    [Fact]
    public void Kayit_GelecekVeYanasmaOncesiTarihReddedilir()
    {
        Assert.Throws<ArgumentException>(() => Kaydet(AracTestOrtami.Bilgi(giris: DateTime.Now.AddHours(1))));
        Assert.Throws<ArgumentException>(() => Kaydet(AracTestOrtami.Bilgi(giris: DateTime.Now.AddDays(-401))));
        Assert.Throws<ArgumentException>(() => Kaydet(AracTestOrtami.Bilgi(giris: default(DateTime))));
    }

    [Theory]
    [InlineData(KullaniciRolu.RihtimGozetmeni)]
    [InlineData(KullaniciRolu.SahaSorumlusu)]
    [InlineData(KullaniciRolu.Maliye)]
    [InlineData(KullaniciRolu.Tuccar)]
    public void Kayit_YetkisizRolYapamaz(KullaniciRolu rol)
    {
        var kullanici = new Kullanici { Id = 9, Rol = rol, TuccarId = 1 };

        Assert.Throws<UnauthorizedAccessException>(() => _ortam.Servis.Kaydet(kullanici, AracTestOrtami.Bilgi()));
    }

    // ---------- Düzeltme ----------

    [Fact]
    public void Duzeltme_TalepCikanaKadarYapilirIptaldenSonraYenidenAcilir()
    {
        AracSatiri satir = Kaydet(AracTestOrtami.Bilgi());
        Arac arac = _ortam.Araclar.IdIleGetir(satir.Id)!;

        _ortam.Servis.Duzelt(_ortam.SahaGozetmeni, arac.Id, AracTestOrtami.Bilgi(agirlik: 2.5m));
        Assert.Equal(2.5m, arac.AgirlikTon);

        OdemeTalebi talep = _ortam.TalepCikar(arac);
        Assert.Throws<InvalidOperationException>(() =>
            _ortam.Servis.Duzelt(_ortam.Mudur, arac.Id, AracTestOrtami.Bilgi(agirlik: 3m)));

        _ortam.TalepServisi.IptalEt(_ortam.SahaSorumlusu, talep.Id);
        _ortam.Servis.Duzelt(_ortam.Mudur, arac.Id, AracTestOrtami.Bilgi(agirlik: 3m));
        Assert.Equal(3m, arac.AgirlikTon);
    }

    [Fact]
    public void Duzeltme_BaskaAracinSasiNosunuAlamazKendisininkiniKoruyabilir()
    {
        Kaydet(AracTestOrtami.Bilgi(sasiNo: "ORNEK00000A00001"));
        AracSatiri ikinci = Kaydet(AracTestOrtami.Bilgi(sasiNo: "ORNEK00000A00002"));

        Assert.Throws<InvalidOperationException>(() =>
            _ortam.Servis.Duzelt(_ortam.SahaGozetmeni, ikinci.Id, AracTestOrtami.Bilgi(sasiNo: "ornek00000a00001")));

        _ortam.Servis.Duzelt(_ortam.SahaGozetmeni, ikinci.Id, AracTestOrtami.Bilgi(sasiNo: "ORNEK00000A00002", deger: 5000));
    }

    [Fact]
    public void Duzeltme_YetkisizRolYapamaz()
    {
        AracSatiri satir = Kaydet(AracTestOrtami.Bilgi());

        Assert.Throws<UnauthorizedAccessException>(() =>
            _ortam.Servis.Duzelt(_ortam.SahaSorumlusu, satir.Id, AracTestOrtami.Bilgi(agirlik: 3m)));
    }

    // ---------- Arama ----------

    private void AramaAraclariniKaydet()
    {
        Kaydet(AracTestOrtami.Bilgi(sasiNo: "ORNEK00000A12345"));
        Kaydet(AracTestOrtami.Bilgi(sasiNo: "ORNEK11111A12345"));
        Kaydet(AracTestOrtami.Bilgi(sasiNo: "ORNEK22222B99999", tuccarId: 2));
    }

    [Fact]
    public void Arama_TamSasiNoBuyukKucukHarfFarkEtmez()
    {
        AramaAraclariniKaydet();

        AracSatiri bulunan = Assert.Single(_ortam.Servis.SasiNoIleAra(_ortam.SahaGozetmeni, " ornek11111a12345 "));
        Assert.Equal("ORNEK11111A12345", bulunan.SasiNo);
    }

    [Fact]
    public void Arama_Son6HaneBirdenFazlaSonucuListeOlarakVerir()
    {
        AramaAraclariniKaydet();

        List<AracSatiri> bulunanlar = _ortam.Servis.SasiNoIleAra(_ortam.Maliye, "a12345");

        Assert.Equal(["ORNEK00000A12345", "ORNEK11111A12345"], bulunanlar.Select(a => a.SasiNo));
    }

    [Fact]
    public void Arama_AltiHaneDegilseVeTamEslesmeYoksaSonucYok()
    {
        AramaAraclariniKaydet();

        Assert.Empty(_ortam.Servis.SasiNoIleAra(_ortam.Mudur, "12345"));
        Assert.Empty(_ortam.Servis.SasiNoIleAra(_ortam.Mudur, "ORNEK99999X00000"));
        Assert.Throws<ArgumentException>(() => _ortam.Servis.SasiNoIleAra(_ortam.Mudur, "  "));
    }

    [Fact]
    public void Arama_TuccarSadeceKendiAraclariniGorur()
    {
        AramaAraclariniKaydet();

        Assert.Equal(2, _ortam.Servis.SasiNoIleAra(_ortam.TuccarA, "A12345").Count);
        Assert.Empty(_ortam.Servis.SasiNoIleAra(_ortam.TuccarA, "B99999"));
        Assert.Empty(_ortam.Servis.SasiNoIleAra(_ortam.TuccarA, "ORNEK22222B99999"));
    }

    [Fact]
    public void Arama_TuccaraBagliOlmayanHesapVeRihtimGozetmeniAramaz()
    {
        var bagsizTuccar = new Kullanici { Id = 10, Rol = KullaniciRolu.Tuccar, TuccarId = null };

        Assert.Throws<UnauthorizedAccessException>(() => _ortam.Servis.SasiNoIleAra(bagsizTuccar, "A12345"));
        Assert.Throws<UnauthorizedAccessException>(() => _ortam.Servis.SasiNoIleAra(_ortam.RihtimGozetmeni, "A12345"));
    }
}
