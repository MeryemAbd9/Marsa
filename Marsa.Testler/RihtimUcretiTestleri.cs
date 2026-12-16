using Marsa.IsMantigi.Hesaplama;

namespace Marsa.Testler;

/// <summary>
/// Rıhtım ücreti testleri. Örnekler limandan alınmıştır.
/// </summary>
public class RihtimUcretiTestleri
{
    private readonly RihtimUcretiHesaplayici _hesaplayici = new RihtimUcretiHesaplayici(
        new RihtimUcretiAyarlari
        {
            TonBasinaGunlukUcret = 0.06m,
            MuhletSaat = 3,
            MuzaafCarpani = 2,
            TripleCarpani = 3,
            TripleGunEsigi = 5
        });

    [Theory]
    [InlineData(0, 6900)]
    [InlineData(2, 8100)]
    [InlineData(5, 9900)]
    [InlineData(6, 12300)]
    [InlineData(7, 13200)]
    public void Gemi5000Ton_23GunBosaltma_GecikmeyeGoreToplamDogru(int gecikmeGunu, int beklenenToplam)
    {
        // Hazırlık
        var yanasma = new DateTime(2026, 1, 1, 8, 0, 0);
        var bosaltmaBitis = yanasma.AddDays(23);
        var ayrilis = gecikmeGunu == 0
            ? bosaltmaBitis.AddHours(2)
            : bosaltmaBitis.AddDays(gecikmeGunu);

        // Çalıştırma
        var sonuc = _hesaplayici.Hesapla(5000m, yanasma, bosaltmaBitis, ayrilis);

        // Kontrol
        Assert.Equal((decimal)beklenenToplam, sonuc.Toplam);
    }

    [Fact]
    public void MuhletGecilirse_BirGunMuzaafAlinir()
    {
        var yanasma = new DateTime(2026, 1, 1, 8, 0, 0);
        var bosaltmaBitis = yanasma.AddDays(23);
        var ayrilis = bosaltmaBitis.AddHours(4);

        var sonuc = _hesaplayici.Hesapla(5000m, yanasma, bosaltmaBitis, ayrilis);

        Assert.Equal(1, sonuc.GecikmeGunu);
        Assert.Equal(7500m, sonuc.Toplam);
    }

    [Fact]
    public void AgirlikSifirsa_HataVerir()
    {
        var tarih = new DateTime(2026, 1, 1);

        Assert.Throws<ArgumentException>(() =>
            _hesaplayici.Hesapla(0m, tarih, tarih, tarih));
    }
}