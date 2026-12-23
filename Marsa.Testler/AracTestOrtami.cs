using Marsa.IsMantigi.Servisler;
using Marsa.VeriErisim.Enumlar;
using Marsa.VeriErisim.Sabitler;
using Marsa.VeriErisim.Varliklar;

namespace Marsa.Testler;

/// <summary>
/// Araç ve makbuz testlerinin ortak hazırlığı: sahte depolar, örnek ayarlar, tarifeler, kullanıcılar ve servisler.
/// </summary>
public class AracTestOrtami
{
    public readonly SahteAracRepository Araclar = new();
    public readonly SahteRepository<Gemi> Gemiler = new();
    public readonly SahteRepository<Tuccar> Tuccarlar = new();
    public readonly SahteOdemeTalebiRepository Talepler = new();
    public readonly SahteRepository<Makbuz> Makbuzlar = new();

    public readonly OdemeTalebiServisi TalepServisi;
    public readonly MakbuzServisi MakbuzServisi;
    public readonly AracServisi Servis;

    public readonly Kullanici Mudur = new() { Id = 1, Rol = KullaniciRolu.Mudur };
    public readonly Kullanici SahaGozetmeni = new() { Id = 2, Rol = KullaniciRolu.SahaGozetmeni };
    public readonly Kullanici SahaSorumlusu = new() { Id = 3, Rol = KullaniciRolu.SahaSorumlusu };
    public readonly Kullanici Maliye = new() { Id = 4, Rol = KullaniciRolu.Maliye };
    public readonly Kullanici RihtimGozetmeni = new() { Id = 5, Rol = KullaniciRolu.RihtimGozetmeni };
    public readonly Kullanici TuccarA = new() { Id = 6, Rol = KullaniciRolu.Tuccar, TuccarId = 1 };

    /// <summary>Limanda duran gemi (400 gün önce yanaştı, böylece 180 günü geçen araçlar da kaydedilebilir).</summary>
    public const int DuranGemiId = 1;

    /// <summary>Limandan ayrılmış gemi.</summary>
    public const int AyrilanGemiId = 2;

    public AracTestOrtami()
    {
        DateTime simdi = DateTime.Now;
        Gemiler.Ekle(new Gemi { Id = DuranGemiId, Ad = "ÖRNEK-1", SeferNo = "S-1", YanasmaZamani = simdi.AddDays(-400) });
        Gemiler.Ekle(new Gemi
        {
            Id = AyrilanGemiId, Ad = "ÖRNEK-2", SeferNo = "S-2",
            YanasmaZamani = simdi.AddDays(-30), BosaltmaBitisZamani = simdi.AddDays(-25), AyrilisZamani = simdi.AddDays(-20)
        });
        Tuccarlar.Ekle(new Tuccar { Id = 1, AdSoyad = "Örnek Tüccar A" });
        Tuccarlar.Ekle(new Tuccar { Id = 2, AdSoyad = "Örnek Tüccar B" });

        var ayarlar = new SahteRepository<Ayar>();
        ayarlar.Ekle(new Ayar { Anahtar = AyarAnahtarlari.MuafiyetGunu, Deger = 10 });
        ayarlar.Ekle(new Ayar { Anahtar = AyarAnahtarlari.CezaliMuafiyetGunu, Deger = 5 });
        ayarlar.Ekle(new Ayar { Anahtar = AyarAnahtarlari.DegerTavanOrani, Deger = 0.5m });
        ayarlar.Ekle(new Ayar { Anahtar = AyarAnahtarlari.AzamiSahaGunu, Deger = 180 });

        var tarifeler = new SahteRepository<Tarife>();
        foreach (Tarife tarife in AracUcretiTestleri.OrnekTarifeler())
        {
            tarifeler.Ekle(tarife);
        }

        var ucretServisi = new UcretServisi(Araclar, Gemiler, tarifeler, new AyarServisi(ayarlar));
        TalepServisi = new OdemeTalebiServisi(Talepler, Araclar, Gemiler, ucretServisi);
        MakbuzServisi = new MakbuzServisi(Makbuzlar, Talepler, Araclar, ucretServisi);
        Servis = new AracServisi(Araclar, Gemiler, Tuccarlar, ucretServisi, TalepServisi);
    }

    /// <summary>
    /// Örnek araç bilgisi: 1,5 ton, mekanizmayla, 10.000 USD. Giriş verilmezse 1 saat önce.
    /// </summary>
    public static AracBilgisi Bilgi(string sasiNo = "ORNEK00000A00001", decimal agirlik = 1.5m, decimal deger = 10000,
        BosaltmaYontemi yontem = BosaltmaYontemi.Mekanizmayla, int gemiId = DuranGemiId, int tuccarId = 1,
        DateTime? giris = null) =>
        new(sasiNo, "Otomobil", "Beyaz", agirlik, deger, yontem, gemiId, tuccarId, giris ?? DateTime.Now.AddHours(-1));

    /// <summary>
    /// Verilen gün kadar önce sahaya girmiş araç kaydeder. Yarım gün eklenir ki test sırasında geçen
    /// milisaniyeler gün sayısını değiştirmesin (14,5 gün önce giren araç = 15 gün).
    /// </summary>
    public Arac GunlukArac(int gun, string sasiNo = "ORNEK00000A00001", decimal deger = 10000)
    {
        AracSatiri satir = Servis.Kaydet(Mudur, Bilgi(sasiNo, deger: deger, giris: DateTime.Now.AddDays(-(gun - 0.5))));
        return Araclar.IdIleGetir(satir.Id)!;
    }

    public OdemeTalebi TalepCikar(Arac arac) => TalepServisi.AracIcinOlustur(SahaSorumlusu, arac.SasiNo);

    public Makbuz Ode(OdemeTalebi talep) => MakbuzServisi.OdemeAl(Maliye, talep.Id);

    public void CikisYap(Arac arac) => Servis.CikisYap(SahaGozetmeni, arac.SasiNo, DateTime.Now);

    /// <summary>Zamanın geçmesi yerine aracın giriş zamanını geriye alır.</summary>
    public static void GunGecir(Arac arac, int gun) => arac.SahaGirisZamani = arac.SahaGirisZamani.AddDays(-gun);
}
