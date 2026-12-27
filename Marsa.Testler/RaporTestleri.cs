using Marsa.IsMantigi.Guvenlik;
using Marsa.IsMantigi.Servisler;
using Marsa.VeriErisim.Enumlar;
using Marsa.VeriErisim.Varliklar;

namespace Marsa.Testler;

/// <summary>
/// Raporlar ekranının tahsilat raporunu test eder: tarih aralıkları, toplamlar, günlük dağılım ve yetki.
/// </summary>
public class RaporTestleri
{
    private readonly AracTestOrtami _ortam = new();
    private readonly RaporServisi _servis;

    // Test günleri: 21.12.2026 pazartesi
    private static readonly DateTime Gun1 = new(2026, 12, 21);
    private static readonly DateTime Gun3 = new(2026, 12, 23);

    public RaporTestleri()
    {
        _servis = new RaporServisi(_ortam.TahsilatServisi);
    }

    // Gemi makbuzu (600 USD) ve Tüccar A makbuzu (145,3 USD) 1. gün, Tüccar B makbuzu 3. gün.
    // Ödeme bugün yapılır; makbuz tarihleri sonradan test günlerine alınır.
    private (Makbuz Gemi, Makbuz AracA, Makbuz AracB) UcMakbuzHazirla()
    {
        Makbuz gemi = _ortam.Ode(_ortam.GemiTalebiEkle());
        Makbuz a = _ortam.Ode(_ortam.TalepCikar(_ortam.GunlukArac(15, "ORNEK00000A00001")));

        AracSatiri b = _ortam.Servis.Kaydet(_ortam.Mudur,
            AracTestOrtami.Bilgi("ORNEK00000B00001", tuccarId: 2, giris: DateTime.Now.AddDays(-2.5)));
        Makbuz mB = _ortam.Ode(_ortam.TalepServisi.AracIcinOlustur(_ortam.SahaSorumlusu, b.SasiNo));

        gemi.OdemeTarihi = Gun1.AddHours(9);
        a.OdemeTarihi = Gun1.AddHours(15);
        mB.OdemeTarihi = Gun3.AddHours(23).AddMinutes(59);
        return (gemi, a, mB);
    }

    // ---------- Tarih aralıkları ----------

    [Fact]
    public void Aralik_BugunSadeceBugunuVerir()
    {
        var (bas, bit) = RaporServisi.AralikHesapla(RaporAraligi.Bugun, new DateTime(2026, 12, 23, 14, 30, 0));

        Assert.Equal(new DateTime(2026, 12, 23), bas);
        Assert.Equal(new DateTime(2026, 12, 23), bit);
    }

    [Theory]
    [InlineData(21)] // pazartesi
    [InlineData(23)] // çarşamba
    [InlineData(27)] // pazar
    public void Aralik_BuHaftaPazartesidenBugune(int gun)
    {
        var (bas, bit) = RaporServisi.AralikHesapla(RaporAraligi.BuHafta, new DateTime(2026, 12, gun, 10, 0, 0));

        Assert.Equal(new DateTime(2026, 12, 21), bas);
        Assert.Equal(new DateTime(2026, 12, gun), bit);
    }

    [Fact]
    public void Aralik_BuAyAyinBirindenBugune()
    {
        var (bas, bit) = RaporServisi.AralikHesapla(RaporAraligi.BuAy, new DateTime(2026, 12, 23, 10, 0, 0));

        Assert.Equal(new DateTime(2026, 12, 1), bas);
        Assert.Equal(new DateTime(2026, 12, 23), bit);
    }

    [Fact]
    public void Aralik_OzelVerilenGunleriSaatsizVerirEksikseHataVerir()
    {
        var (bas, bit) = RaporServisi.AralikHesapla(RaporAraligi.Ozel, DateTime.Now,
            new DateTime(2026, 11, 5, 8, 0, 0), new DateTime(2026, 11, 9, 17, 0, 0));

        Assert.Equal(new DateTime(2026, 11, 5), bas);
        Assert.Equal(new DateTime(2026, 11, 9), bit);
        Assert.Throws<ArgumentException>(() => RaporServisi.AralikHesapla(RaporAraligi.Ozel, DateTime.Now, null, bit));
        Assert.Throws<ArgumentException>(() => RaporServisi.AralikHesapla(RaporAraligi.Ozel, DateTime.Now, bas, null));
    }

    // ---------- Rapor ----------

    [Fact]
    public void Rapor_ToplamlarGemiVeAracAyriHesaplanir()
    {
        var (gemi, a, b) = UcMakbuzHazirla();

        TahsilatRaporu rapor = _servis.TahsilatRaporuGetir(_ortam.Maliye, Gun1, Gun3);

        Assert.Equal(600m, rapor.GemiUsd);
        Assert.Equal(145.3m + b.TutarUsd, rapor.AracUsd);
        Assert.Equal(600m + 145.3m + b.TutarUsd, rapor.ToplamUsd);
        Assert.Equal(3, rapor.MakbuzSayisi);
        // En yenisi önce
        Assert.Equal([b.Id, a.Id, gemi.Id], rapor.Makbuzlar.Select(m => m.Id));
    }

    [Fact]
    public void Rapor_HerGunIcinSatirVarTahsilatsizGunSifir()
    {
        var (_, _, b) = UcMakbuzHazirla();

        TahsilatRaporu rapor = _servis.TahsilatRaporuGetir(_ortam.Mudur, Gun1, Gun3);

        Assert.Equal([Gun1, Gun1.AddDays(1), Gun3], rapor.Gunler.Select(g => g.Gun));
        Assert.Equal((600m, 145.3m), (rapor.Gunler[0].GemiUsd, rapor.Gunler[0].AracUsd));
        Assert.Equal(0m, rapor.Gunler[1].ToplamUsd);
        Assert.Equal((0m, b.TutarUsd), (rapor.Gunler[2].GemiUsd, rapor.Gunler[2].AracUsd));
        Assert.Equal(rapor.ToplamUsd, rapor.Gunler.Sum(g => g.ToplamUsd));
    }

    [Fact]
    public void Rapor_AralikDisindakiMakbuzAlinmazSinirGunleriDahil()
    {
        var (gemi, a, b) = UcMakbuzHazirla();

        // Sadece 3. gün: 23:59'da kesilen makbuz dahil, 1. günün makbuzları değil
        TahsilatRaporu sonGun = _servis.TahsilatRaporuGetir(_ortam.Maliye, Gun3, Gun3);
        Assert.Equal([b.Id], sonGun.Makbuzlar.Select(m => m.Id));
        Assert.Single(sonGun.Gunler);

        // Sadece 1. gün: saat 09:00 ve 15:00 makbuzları dahil
        TahsilatRaporu ilkGun = _servis.TahsilatRaporuGetir(_ortam.Maliye, Gun1, Gun1);
        Assert.Equal([a.Id, gemi.Id], ilkGun.Makbuzlar.Select(m => m.Id));
    }

    [Fact]
    public void Rapor_SaatliTarihVerilseBileGunOlarakSayilir()
    {
        UcMakbuzHazirla();

        TahsilatRaporu rapor = _servis.TahsilatRaporuGetir(_ortam.Maliye, Gun1.AddHours(16), Gun1.AddHours(1));

        Assert.Equal(Gun1, rapor.Baslangic);
        Assert.Equal(Gun1, rapor.Bitis);
        Assert.Equal(2, rapor.MakbuzSayisi);
    }

    [Fact]
    public void Rapor_TahsilatYoksaSifirlarGelir()
    {
        UcMakbuzHazirla();

        TahsilatRaporu rapor = _servis.TahsilatRaporuGetir(_ortam.Maliye, new DateTime(2026, 1, 1), new DateTime(2026, 1, 7));

        Assert.Equal(0m, rapor.ToplamUsd);
        Assert.Equal(0, rapor.MakbuzSayisi);
        Assert.Empty(rapor.Makbuzlar);
        Assert.Equal(7, rapor.Gunler.Count);
        Assert.All(rapor.Gunler, g => Assert.Equal(0m, g.ToplamUsd));
    }

    [Fact]
    public void Rapor_TersVeyaCokUzunAralikHataVerir()
    {
        Assert.Throws<ArgumentException>(() => _servis.TahsilatRaporuGetir(_ortam.Maliye, Gun3, Gun1));
        Assert.Throws<ArgumentException>(() =>
            _servis.TahsilatRaporuGetir(_ortam.Maliye, Gun1, Gun1.AddDays(RaporServisi.EnFazlaGun)));

        // Tam 366 gün olur
        TahsilatRaporu rapor = _servis.TahsilatRaporuGetir(_ortam.Maliye, Gun1, Gun1.AddDays(RaporServisi.EnFazlaGun - 1));
        Assert.Equal(RaporServisi.EnFazlaGun, rapor.Gunler.Count);
    }

    // ---------- Yetki ----------

    [Theory]
    [InlineData(KullaniciRolu.SahaSorumlusu)]
    [InlineData(KullaniciRolu.SahaGozetmeni)]
    [InlineData(KullaniciRolu.RihtimGozetmeni)]
    [InlineData(KullaniciRolu.Tuccar)]
    public void Yetki_MaliyeVeMudurDisindakiRollerGoremez(KullaniciRolu rol)
    {
        var kullanici = new Kullanici { Id = 30, Rol = rol, TuccarId = 1 };

        Assert.Throws<UnauthorizedAccessException>(() => _servis.TahsilatRaporuGetir(kullanici, Gun1, Gun3));
    }

    [Theory]
    [InlineData(KullaniciRolu.RihtimGozetmeni)]
    [InlineData(KullaniciRolu.SahaGozetmeni)]
    [InlineData(KullaniciRolu.SahaSorumlusu)]
    [InlineData(KullaniciRolu.Maliye)]
    [InlineData(KullaniciRolu.Mudur)]
    [InlineData(KullaniciRolu.Tuccar)]
    public void Yetki_MenudekiRaporlarSayfasiYetkiyleAyni(KullaniciRolu rol)
    {
        bool menudeVar = MenuYetkileri.SayfalariGetir(rol).Contains(MenuSayfasi.Raporlar);

        Assert.Equal(YetkiKontrolu.RaporlariGorebilir(rol), menudeVar);
    }
}
