using Marsa.IsMantigi.Guvenlik;
using Marsa.IsMantigi.Servisler;
using Marsa.VeriErisim.Enumlar;
using Marsa.VeriErisim.Varliklar;
using static Marsa.Testler.GemiTestOrtami;

namespace Marsa.Testler;

/// <summary>
/// Gemi kaydı, düzeltme, boşaltma bitişi ve rol kurallarını test eder.
/// </summary>
public class GemiTestleri
{
    private readonly GemiTestOrtami _ortam = new();

    private GemiServisi Servis => _ortam.Servis;
    private Kullanici Mudur => _ortam.Mudur;

    [Fact]
    public void Kaydet_BilgileriTemizleyipEkler()
    {
        Gemi gemi = Servis.Kaydet(Mudur, Bilgi(ad: " ÖRNEK-1 "));

        Assert.Equal("ÖRNEK-1", Assert.Single(_ortam.Gemiler.TumunuGetir()).Ad);
        Assert.Equal(GemiAsamasi.BosaltmaSuruyor, _ortam.Asama(gemi));
    }

    public static TheoryData<GemiBilgisi> HataliBilgiler() =>
    [
        Bilgi(ad: " "),
        Bilgi(seferNo: ""),
        Bilgi(agirlik: 0),
        Bilgi(rihtimId: 0),
        Bilgi(acenteId: 0),
        Bilgi() with { YanasmaZamani = default },
        Bilgi(yanasma: DateTime.Now.AddHours(1))
    ];

    [Theory]
    [MemberData(nameof(HataliBilgiler), DisableDiscoveryEnumeration = true)]
    public void Kaydet_HataliBilgiyiReddeder(GemiBilgisi bilgi)
    {
        Assert.Throws<ArgumentException>(() => Servis.Kaydet(Mudur, bilgi));
        Assert.Empty(_ortam.Gemiler.TumunuGetir());
    }

    [Fact]
    public void Kaydet_DoluRihtimiReddederDigerRihtimiKabulEder()
    {
        Servis.Kaydet(Mudur, Bilgi());

        Assert.Throws<InvalidOperationException>(() => Servis.Kaydet(Mudur, Bilgi(seferNo: "S-2")));
        Servis.Kaydet(Mudur, Bilgi(seferNo: "S-2", rihtimId: 2));
    }

    [Fact]
    public void Kaydet_GecmisteRihtimdaBaskaGemiVarsaReddeder()
    {
        DateTime ayrilis = DateTime.Now.AddDays(-5);
        _ortam.Gemiler.Ekle(new Gemi { Ad = "ÖRNEK-0", SeferNo = "S-0", RihtimId = 1, AcenteId = 1, AyrilisZamani = ayrilis });

        Assert.Throws<InvalidOperationException>(() => Servis.Kaydet(Mudur, Bilgi(yanasma: ayrilis.AddHours(-1))));
        Servis.Kaydet(Mudur, Bilgi(yanasma: ayrilis));
    }

    [Fact]
    public void Kaydet_AyniAdVeSeferNoyuReddeder()
    {
        Servis.Kaydet(Mudur, Bilgi(ad: "Deneme", seferNo: "s-1"));

        Assert.Throws<InvalidOperationException>(() => Servis.Kaydet(Mudur, Bilgi(ad: "DENEME ", seferNo: "S-1", rihtimId: 2)));
    }

    [Fact]
    public void BosaltmaBitti_SadeceBirKezGirilir()
    {
        Gemi gemi = Servis.Kaydet(Mudur, Bilgi());
        DateTime bitis = DateTime.Now.AddDays(-2);
        Servis.BosaltmaBitti(Mudur, gemi.Id, bitis);

        Assert.Throws<InvalidOperationException>(() => Servis.BosaltmaBitti(Mudur, gemi.Id, DateTime.Now));
        Assert.Equal(bitis, gemi.BosaltmaBitisZamani);
    }

    [Fact]
    public void BosaltmaBitti_GelecegiVeYanasmaOncesiniReddeder()
    {
        Gemi gemi = Servis.Kaydet(Mudur, Bilgi());

        Assert.Throws<ArgumentException>(() => Servis.BosaltmaBitti(Mudur, gemi.Id, DateTime.Now.AddHours(1)));
        Assert.Throws<ArgumentException>(() => Servis.BosaltmaBitti(Mudur, gemi.Id, gemi.YanasmaZamani.AddMinutes(-1)));
        Assert.Null(gemi.BosaltmaBitisZamani);
    }

    [Fact]
    public void Duzelt_TalepYokkenBilgileriDegistirir()
    {
        Gemi gemi = Servis.Kaydet(Mudur, Bilgi());

        Servis.Duzelt(Mudur, gemi.Id, Bilgi(ad: "ÖRNEK-2", agirlik: 2000, rihtimId: 2));

        Assert.Equal(("ÖRNEK-2", 2000m, 2), (gemi.Ad, gemi.BosAgirlikTon, gemi.RihtimId));
    }

    [Fact]
    public void Duzelt_YanasmayiBosaltmaBitisindenSonrayaAlamaz()
    {
        Gemi gemi = _ortam.BosaltmasiBitenGemi(TimeSpan.FromDays(1));

        Assert.Throws<ArgumentException>(() => Servis.Duzelt(Mudur, gemi.Id, Bilgi(yanasma: DateTime.Now.AddHours(-1))));
    }

    [Fact]
    public void Duzelt_TalepCikincaKilitlenirIptalEdilinceAcilir()
    {
        Gemi gemi = _ortam.BosaltmasiBitenGemi(TimeSpan.FromHours(1));
        GemiBilgisi yeni = Bilgi(agirlik: 2000, yanasma: gemi.YanasmaZamani);
        OdemeTalebi talep = _ortam.TalepServisi.GemiIcinOlustur(Mudur, gemi.Id);

        Assert.False(Servis.DetayGetir(Mudur, gemi.Id).DuzeltilebilirMi);
        Assert.Throws<InvalidOperationException>(() => Servis.Duzelt(Mudur, gemi.Id, yeni));

        _ortam.TalepServisi.IptalEt(Mudur, talep.Id);
        Servis.Duzelt(Mudur, gemi.Id, yeni);
        Assert.Equal(2000, gemi.BosAgirlikTon);
    }

    [Fact]
    public void RihtimlariGetir_DuranGemininAdiniVerir()
    {
        Servis.Kaydet(Mudur, Bilgi(rihtimId: 2));

        Assert.Equal([new RihtimDurumu(1, 9, null), new RihtimDurumu(2, 14, "ÖRNEK-1")], Servis.RihtimlariGetir(Mudur));
    }

    [Theory]
    [InlineData(KullaniciRolu.RihtimGozetmeni, true, true, false)]
    [InlineData(KullaniciRolu.SahaGozetmeni, false, false, false)]
    [InlineData(KullaniciRolu.SahaSorumlusu, true, false, true)]
    [InlineData(KullaniciRolu.Maliye, false, false, false)]
    [InlineData(KullaniciRolu.Mudur, true, true, true)]
    [InlineData(KullaniciRolu.Tuccar, false, false, false)]
    public void HerRol_SadeceIzinliIslemleriYapar(KullaniciRolu rol, bool gorur, bool kaydeder, bool talepCikarir)
    {
        Gemi gemi = _ortam.BosaltmasiBitenGemi(TimeSpan.FromHours(1));
        OdemeTalebi talep = _ortam.TalepServisi.GemiIcinOlustur(Mudur, gemi.Id);
        var kullanici = new Kullanici { Rol = rol };
        var tanimlar = new TanimServisi(new SahteRepository<Tuccar>(), _ortam.Acenteler, _ortam.Gemiler,
            new SahteRepository<Arac>(), new SahteRepository<Kullanici>(), _ortam.Talepler);

        Izin(gorur, () => Servis.GemileriGetir(kullanici));
        Izin(gorur, () => Servis.DetayGetir(kullanici, gemi.Id));
        Izin(gorur, () => Servis.RihtimlariGetir(kullanici));
        Izin(kaydeder, () => Servis.Kaydet(kullanici, Bilgi(seferNo: "S-2", rihtimId: 2)));
        Izin(kaydeder, () => Servis.Duzelt(kullanici, gemi.Id, Bilgi()));
        Izin(kaydeder, () => Servis.BosaltmaBitti(kullanici, gemi.Id, DateTime.Now));
        Izin(kaydeder, () => Servis.Ayrildi(kullanici, gemi.Id, DateTime.Now));
        Izin(kaydeder, () => tanimlar.AcenteEkle(kullanici, "Deneme Acente", null));
        Izin(talepCikarir, () => _ortam.TalepServisi.GemiIcinOlustur(kullanici, gemi.Id));
        Izin(talepCikarir, () => _ortam.TalepServisi.IptalEt(kullanici, talep.Id));

        Assert.Equal(gorur, MenuYetkileri.SayfalariGetir(rol).Contains(MenuSayfasi.Gemiler));
    }

    // İzinli rol iş kuralına takılabilir, ama yetki hatası almaz
    private static void Izin(bool izinli, Action islem)
    {
        Exception? hata = Record.Exception(islem);
        Assert.Equal(izinli, hata is not UnauthorizedAccessException);
    }
}
