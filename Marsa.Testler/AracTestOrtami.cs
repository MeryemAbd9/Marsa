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
    public readonly SahteRepository<Acente> Acenteler = new();
    public readonly SahteRepository<Kullanici> Kullanicilar = new();
    public readonly SahteRepository<Rihtim> Rihtimlar = new();

    public readonly SahteRepository<Ayar> Ayarlar = new();

    public readonly AyarServisi AyarServisi;
    public readonly UcretServisi UcretServisi;
    public readonly OdemeTalebiServisi TalepServisi;
    public readonly MakbuzServisi MakbuzServisi;
    public readonly AracServisi Servis;
    public readonly TahsilatServisi TahsilatServisi;
    public readonly GemiServisi GemiServisi;

    public readonly Kullanici Mudur = new() { Id = 1, AdSoyad = "Örnek Müdür", Rol = KullaniciRolu.Mudur };
    public readonly Kullanici SahaGozetmeni = new() { Id = 2, AdSoyad = "Örnek Saha Gözetmeni", Rol = KullaniciRolu.SahaGozetmeni };
    public readonly Kullanici SahaSorumlusu = new() { Id = 3, AdSoyad = "Örnek Saha Sorumlusu", Rol = KullaniciRolu.SahaSorumlusu };
    public readonly Kullanici Maliye = new() { Id = 4, AdSoyad = "Örnek Maliye", Rol = KullaniciRolu.Maliye };
    public readonly Kullanici RihtimGozetmeni = new() { Id = 5, AdSoyad = "Örnek Rıhtım Gözetmeni", Rol = KullaniciRolu.RihtimGozetmeni };
    public readonly Kullanici TuccarA = new() { Id = 6, AdSoyad = "Örnek Tüccar A", Rol = KullaniciRolu.Tuccar, TuccarId = 1 };
    public readonly Kullanici TuccarB = new() { Id = 7, AdSoyad = "Örnek Tüccar B", Rol = KullaniciRolu.Tuccar, TuccarId = 2 };

    /// <summary>Limanda duran gemi (400 gün önce yanaştı, böylece 180 günü geçen araçlar da kaydedilebilir).</summary>
    public const int DuranGemiId = 1;

    /// <summary>Limandan ayrılmış gemi.</summary>
    public const int AyrilanGemiId = 2;

    public AracTestOrtami()
    {
        DateTime simdi = DateTime.Now;
        Rihtimlar.Ekle(new Rihtim { Id = 1, Numara = 9 });
        Rihtimlar.Ekle(new Rihtim { Id = 2, Numara = 14 });
        Acenteler.Ekle(new Acente { Id = 1, Ad = "Örnek Acente", Telefon = "000 000 00 00" });

        Gemiler.Ekle(new Gemi
        {
            Id = DuranGemiId, Ad = "ÖRNEK-1", SeferNo = "S-1", RihtimId = 1, AcenteId = 1,
            YanasmaZamani = simdi.AddDays(-400)
        });
        Gemiler.Ekle(new Gemi
        {
            Id = AyrilanGemiId, Ad = "ÖRNEK-2", SeferNo = "S-2", RihtimId = 2, AcenteId = 1,
            YanasmaZamani = simdi.AddDays(-30), BosaltmaBitisZamani = simdi.AddDays(-25), AyrilisZamani = simdi.AddDays(-20)
        });
        Tuccarlar.Ekle(new Tuccar { Id = 1, AdSoyad = "Örnek Tüccar A" });
        Tuccarlar.Ekle(new Tuccar { Id = 2, AdSoyad = "Örnek Tüccar B" });

        foreach (Kullanici kullanici in new[] { Mudur, SahaGozetmeni, SahaSorumlusu, Maliye, RihtimGozetmeni, TuccarA, TuccarB })
        {
            Kullanicilar.Ekle(kullanici);
        }

        Ayarlar.Ekle(new Ayar { Anahtar = AyarAnahtarlari.MuafiyetGunu, Deger = 10 });
        Ayarlar.Ekle(new Ayar { Anahtar = AyarAnahtarlari.CezaliMuafiyetGunu, Deger = 5 });
        Ayarlar.Ekle(new Ayar { Anahtar = AyarAnahtarlari.DegerTavanOrani, Deger = 0.5m });
        Ayarlar.Ekle(new Ayar { Anahtar = AyarAnahtarlari.AzamiSahaGunu, Deger = 180 });
        // Rıhtım ücreti ve asistan uyarı eşiği (gemi gecikmesi ve asistan testleri için)
        Ayarlar.Ekle(new Ayar { Anahtar = AyarAnahtarlari.RihtimTonBasinaUcret, Deger = 0.06m });
        Ayarlar.Ekle(new Ayar { Anahtar = AyarAnahtarlari.BosaltmaSonrasiMuhletSaat, Deger = 3 });
        Ayarlar.Ekle(new Ayar { Anahtar = AyarAnahtarlari.MuzaafCarpani, Deger = 2 });
        Ayarlar.Ekle(new Ayar { Anahtar = AyarAnahtarlari.TripleCarpani, Deger = 3 });
        Ayarlar.Ekle(new Ayar { Anahtar = AyarAnahtarlari.TripleGunEsigi, Deger = 5 });
        Ayarlar.Ekle(new Ayar { Anahtar = AyarAnahtarlari.AsistanUyariGunu, Deger = 15 });

        var tarifeler = new SahteRepository<Tarife>();
        foreach (Tarife tarife in AracUcretiTestleri.OrnekTarifeler())
        {
            tarifeler.Ekle(tarife);
        }

        AyarServisi = new AyarServisi(Ayarlar);
        UcretServisi = new UcretServisi(Araclar, Gemiler, tarifeler, AyarServisi);
        TalepServisi = new OdemeTalebiServisi(Talepler, Araclar, Gemiler, UcretServisi);
        MakbuzServisi = new MakbuzServisi(Makbuzlar, Talepler, Araclar, UcretServisi);
        Servis = new AracServisi(Araclar, Gemiler, Tuccarlar, UcretServisi, TalepServisi);
        TahsilatServisi = new TahsilatServisi(Talepler, Makbuzlar, Araclar, Gemiler, Tuccarlar, Acenteler,
            Kullanicilar, Rihtimlar, MakbuzServisi);
        GemiServisi = new GemiServisi(Gemiler, Rihtimlar, Acenteler, TalepServisi);
    }

    /// <summary>
    /// Ayrılmış gemi için rıhtım ücreti talebi ekler (rıhtım ayarları gerekmesin diye doğrudan depoya).
    /// 4 gün x 60 + 3 gün x 120 = 600 USD.
    /// </summary>
    public OdemeTalebi GemiTalebiEkle()
    {
        var talep = new OdemeTalebi
        {
            TalepNo = $"OT-{DateTime.Now.Year}-09000",
            DuzenlemeTarihi = DateTime.Now.AddDays(-3),
            GemiId = AyrilanGemiId,
            AcenteId = 1,
            DuzenleyenKullaniciId = SahaSorumlusu.Id,
            ToplamUsd = 600
        };
        talep.Kalemler.Add(new OdemeTalebiKalemi
        {
            UcretTuru = UcretTuru.Rihtim, Aciklama = "ÖRNEK-2 - Rıhtım, boşaltma (4 gün)", Miktar = 4, BirimFiyatUsd = 60, TutarUsd = 240
        });
        talep.Kalemler.Add(new OdemeTalebiKalemi
        {
            UcretTuru = UcretTuru.Rihtim, Aciklama = "ÖRNEK-2 - Rıhtım, gecikme (3 gün x2)", Miktar = 3, BirimFiyatUsd = 120, TutarUsd = 360
        });
        Talepler.Ekle(talep);
        return talep;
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
