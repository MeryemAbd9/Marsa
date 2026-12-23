using Marsa.IsMantigi.Hesaplama;
using Marsa.VeriErisim.Enumlar;
using Marsa.VeriErisim.Varliklar;

namespace Marsa.Testler;

/// <summary>
/// Araç ücreti testleri. Fiyatlar örnektir.
/// </summary>
public class AracUcretiTestleri
{
    private readonly AracUcretiHesaplayici _hesaplayici = new AracUcretiHesaplayici(
        new AracUcretiAyarlari
        {
            MuafiyetGunu = 10,
            CezaliMuafiyetGunu = 5,
            DegerTavanOrani = 0.5m
        },
        OrnekTarifeler());

    private static readonly DateTime Giris = new DateTime(2026, 1, 1, 8, 0, 0);

    [Theory]
    [InlineData(8, 117.7)]
    [InlineData(10, 117.7)]
    [InlineData(11, 134.26)]
    [InlineData(15, 145.3)]
    [InlineData(35, 204.2)]
    public void Arac1Bucuk_Mekanizmayla_GuneGoreToplamDogru(int gun, double beklenenToplam)
    {
        var cikis = Giris.AddDays(gun);

        var sonuc = _hesaplayici.Hesapla(1.5m, BosaltmaYontemi.Mekanizmayla, 10000m, Giris, cikis);

        Assert.Equal((decimal)beklenenToplam, sonuc.Toplam);
    }

    [Fact]
    public void KendiMotoruyla_BosaltmaUcretiAlinmaz()
    {
        var sonuc = _hesaplayici.Hesapla(1.5m, BosaltmaYontemi.KendiMotoruyla, 10000m, Giris, Giris.AddDays(15));

        Assert.Equal(0m, sonuc.BosaltmaUcreti);
        Assert.Equal(70.3m, sonuc.Toplam);
    }

    [Fact]
    public void Toplam_DegerinYarisiniGecemez()
    {
        var sonuc = _hesaplayici.Hesapla(1.5m, BosaltmaYontemi.Mekanizmayla, 200m, Giris, Giris.AddDays(15));

        Assert.True(sonuc.TavanUygulandiMi);
        Assert.Equal(100m, sonuc.Toplam);
    }

    [Fact]
    public void Tam2Ton_IlkSinifaGirer()
    {
        var sonuc = _hesaplayici.Hesapla(2m, BosaltmaYontemi.KendiMotoruyla, 10000m, Giris, Giris.AddDays(5));

        Assert.Equal(42.7m, sonuc.GarajUcreti);
    }

    /// <summary>Örnek (gerçek olmayan) tarifeler. Araç servis testleri de kullanır.</summary>
    public static List<Tarife> OrnekTarifeler()
    {
        return new List<Tarife>
        {
            new Tarife { UcretTuru = UcretTuru.Bosaltma, MinAgirlikTon = 0m, MaxAgirlikTon = 2m, BirimFiyatUsd = 75m },
            new Tarife { UcretTuru = UcretTuru.Bosaltma, MinAgirlikTon = 2m, MaxAgirlikTon = 10m, BirimFiyatUsd = 125m },
            new Tarife { UcretTuru = UcretTuru.Bosaltma, MinAgirlikTon = 10m, MaxAgirlikTon = null, BirimFiyatUsd = 187.5m },

            new Tarife { UcretTuru = UcretTuru.Garaj, MinAgirlikTon = 0m, MaxAgirlikTon = 2m, BirimFiyatUsd = 42.7m },
            new Tarife { UcretTuru = UcretTuru.Garaj, MinAgirlikTon = 2m, MaxAgirlikTon = 10m, BirimFiyatUsd = 112.5m },
            new Tarife { UcretTuru = UcretTuru.Garaj, MinAgirlikTon = 10m, MaxAgirlikTon = null, BirimFiyatUsd = 237.5m },

            new Tarife { UcretTuru = UcretTuru.Ardiye, BaslangicGunu = 1, BitisGunu = 30, BirimFiyatUsd = 2.76m },
            new Tarife { UcretTuru = UcretTuru.Ardiye, BaslangicGunu = 31, BitisGunu = null, BirimFiyatUsd = 3.5m }
        };
    }
}