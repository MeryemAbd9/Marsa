using Marsa.IsMantigi;
using Marsa.IsMantigi.Servisler;
using Marsa.VeriErisim.Enumlar;
using Marsa.VeriErisim.Sabitler;
using Marsa.VeriErisim.Varliklar;

namespace Marsa.Testler;

/// <summary>Testlerde "şu an"ı elle belirleyen sahte saat.</summary>
public class SabitSaat : ISaat
{
    public DateTime Simdi { get; set; }

    public SabitSaat(DateTime simdi) => Simdi = simdi;
}

/// <summary>
/// Servislerin hepsi verilen saatle kurulan, boş (sadece rıhtım, ayar, tarife ve müdür olan) test ortamı.
/// Saat ve örnek veri testleri kullanır.
/// </summary>
public class SaatliOrtam
{
    public readonly SahteAracRepository Araclar = new();
    public readonly SahteRepository<Gemi> Gemiler = new();
    public readonly SahteRepository<Tuccar> Tuccarlar = new();
    public readonly SahteOdemeTalebiRepository Talepler = new();
    public readonly SahteRepository<Makbuz> Makbuzlar = new();
    public readonly SahteRepository<Acente> Acenteler = new();
    public readonly SahteRepository<Kullanici> Kullanicilar = new();
    public readonly SahteRepository<Rihtim> Rihtimlar = new();

    public readonly AyarServisi AyarServisi;
    public readonly UcretServisi UcretServisi;
    public readonly OdemeTalebiServisi TalepServisi;
    public readonly MakbuzServisi MakbuzServisi;
    public readonly AracServisi AracServisi;
    public readonly GemiServisi GemiServisi;
    public readonly TanimServisi TanimServisi;
    public readonly KullaniciServisi KullaniciServisi;
    public readonly KayitServisi KayitServisi;
    public readonly TahsilatServisi TahsilatServisi;

    public readonly Kullanici Mudur = new() { Id = 1, AdSoyad = "Örnek Müdür", KullaniciAdi = "mudur", Rol = KullaniciRolu.Mudur };

    public SaatliOrtam(ISaat saat, bool rihtim14Var = true)
    {
        Rihtimlar.Ekle(new Rihtim { Id = 1, Numara = 9 });
        if (rihtim14Var)
        {
            Rihtimlar.Ekle(new Rihtim { Id = 2, Numara = 14 });
        }
        Kullanicilar.Ekle(Mudur);

        var ayarlar = new SahteRepository<Ayar>();
        ayarlar.Ekle(new Ayar { Anahtar = AyarAnahtarlari.MuafiyetGunu, Deger = 10 });
        ayarlar.Ekle(new Ayar { Anahtar = AyarAnahtarlari.CezaliMuafiyetGunu, Deger = 5 });
        ayarlar.Ekle(new Ayar { Anahtar = AyarAnahtarlari.DegerTavanOrani, Deger = 0.5m });
        ayarlar.Ekle(new Ayar { Anahtar = AyarAnahtarlari.AzamiSahaGunu, Deger = 180 });
        ayarlar.Ekle(new Ayar { Anahtar = AyarAnahtarlari.RihtimTonBasinaUcret, Deger = 0.06m });
        ayarlar.Ekle(new Ayar { Anahtar = AyarAnahtarlari.BosaltmaSonrasiMuhletSaat, Deger = 3 });
        ayarlar.Ekle(new Ayar { Anahtar = AyarAnahtarlari.MuzaafCarpani, Deger = 2 });
        ayarlar.Ekle(new Ayar { Anahtar = AyarAnahtarlari.TripleCarpani, Deger = 3 });
        ayarlar.Ekle(new Ayar { Anahtar = AyarAnahtarlari.TripleGunEsigi, Deger = 5 });
        ayarlar.Ekle(new Ayar { Anahtar = AyarAnahtarlari.AsistanUyariGunu, Deger = 15 });

        var tarifeler = new SahteRepository<Tarife>();
        foreach (Tarife tarife in AracUcretiTestleri.OrnekTarifeler())
        {
            tarifeler.Ekle(tarife);
        }

        AyarServisi = new AyarServisi(ayarlar);
        UcretServisi = new UcretServisi(Araclar, Gemiler, tarifeler, AyarServisi, saat);
        TalepServisi = new OdemeTalebiServisi(Talepler, Araclar, Gemiler, UcretServisi, saat);
        MakbuzServisi = new MakbuzServisi(Makbuzlar, Talepler, Araclar, UcretServisi, saat);
        AracServisi = new AracServisi(Araclar, Gemiler, Tuccarlar, UcretServisi, TalepServisi, saat);
        GemiServisi = new GemiServisi(Gemiler, Rihtimlar, Acenteler, TalepServisi, saat);
        TanimServisi = new TanimServisi(Tuccarlar, Acenteler, Gemiler, Araclar, Kullanicilar, Talepler);
        KullaniciServisi = new KullaniciServisi(Kullanicilar, Tuccarlar);
        KayitServisi = new KayitServisi(Kullanicilar, Tuccarlar);
        TahsilatServisi = new TahsilatServisi(Talepler, Makbuzlar, Araclar, Gemiler, Tuccarlar, Acenteler,
            Kullanicilar, Rihtimlar, MakbuzServisi, saat);
    }
}

/// <summary>Servislerin "şu an"ı verilen saatten aldığını ve programın saatinin gerçek saat olduğunu doğrular.</summary>
public class SaatTestleri
{
    [Fact]
    public void SistemSaati_GercekSaatiVerir()
    {
        DateTime once = DateTime.Now;
        DateTime saat = SistemSaati.Ornek.Simdi;

        Assert.InRange(saat, once, DateTime.Now);
    }

    [Fact]
    public void ProgramSaati_AyarlanmadikcaGercekSaatiVerir()
    {
        var saat = new ProgramSaati();
        DateTime once = DateTime.Now;

        Assert.InRange(saat.Simdi, once, DateTime.Now);
#if DEBUG
        Assert.False(saat.AyarliMi);
#endif
    }

    [Fact]
    public void TalepVeMakbuz_VerilenSaatinTarihiniAlir()
    {
        var saat = new SabitSaat(DateTime.Today.AddDays(-10).AddHours(12));
        var ortam = new SaatliOrtam(saat);
        Arac arac = GemiVeAracEkle(ortam, saat.Simdi.AddDays(-2));

        OdemeTalebi talep = ortam.TalepServisi.AracIcinOlustur(ortam.Mudur, arac.SasiNo);
        Makbuz makbuz = ortam.MakbuzServisi.OdemeAl(ortam.Mudur, talep.Id);

        Assert.Equal(saat.Simdi, talep.DuzenlemeTarihi);
        Assert.Equal(saat.Simdi, makbuz.OdemeTarihi);
    }

    [Fact]
    public void AracKaydi_SaatinGelecegindekiGirisiReddeder()
    {
        // Saat 10 gün önceyi gösterirken 5 gün önceki giriş "gelecek" sayılır
        var saat = new SabitSaat(DateTime.Now.AddDays(-10));
        var ortam = new SaatliOrtam(saat);
        Gemi gemi = GemiEkle(ortam, saat.Simdi.AddDays(-3));
        Tuccar tuccar = ortam.TanimServisi.TuccarEkle(ortam.Mudur, "Örnek Tüccar", null);

        var hata = Assert.Throws<ArgumentException>(() => ortam.AracServisi.Kaydet(ortam.Mudur,
            AracBilgisi(gemi.Id, DateTime.Now.AddDays(-5), tuccar.Id)));
        Assert.Contains("Gelecek", hata.Message);
    }

    [Fact]
    public void AracTalebi_SaatErtesiGuneGecinceOdenemez()
    {
        var saat = new SabitSaat(DateTime.Today.AddDays(-10).AddHours(12));
        var ortam = new SaatliOrtam(saat);
        Arac arac = GemiVeAracEkle(ortam, saat.Simdi.AddDays(-2));
        OdemeTalebi talep = ortam.TalepServisi.AracIcinOlustur(ortam.Mudur, arac.SasiNo);

        saat.Simdi = saat.Simdi.AddDays(1);

        var hata = Assert.Throws<InvalidOperationException>(() => ortam.MakbuzServisi.OdemeAl(ortam.Mudur, talep.Id));
        Assert.Contains("süresi doldu", hata.Message);
    }

    private static Gemi GemiEkle(SaatliOrtam ortam, DateTime yanasma)
    {
        Acente acente = ortam.TanimServisi.AcenteEkle(ortam.Mudur, "Örnek Acente", null);
        return ortam.GemiServisi.Kaydet(ortam.Mudur, new GemiBilgisi("ÖRNEK", "S-1", 1000m, 1, acente.Id, yanasma));
    }

    private static Arac GemiVeAracEkle(SaatliOrtam ortam, DateTime giris)
    {
        Gemi gemi = GemiEkle(ortam, giris.AddHours(-1));
        AracSatiri satir = ortam.AracServisi.Kaydet(ortam.Mudur, AracBilgisi(gemi.Id, giris,
            ortam.TanimServisi.TuccarEkle(ortam.Mudur, "Örnek Tüccar", null).Id));
        return ortam.Araclar.IdIleGetir(satir.Id)!;
    }

    private static AracBilgisi AracBilgisi(int gemiId, DateTime giris, int tuccarId)
    {
        return new AracBilgisi("ORNEK00000A00001", "Otomobil", "Beyaz", 1.5m, 10000m, BosaltmaYontemi.Mekanizmayla,
            gemiId, tuccarId, giris);
    }
}
