#if DEBUG
using Marsa.IsMantigi;
using Marsa.IsMantigi.Servisler;
using Marsa.VeriErisim.Enumlar;
using Marsa.VeriErisim.Varliklar;

namespace Marsa.Testler;

/// <summary>
/// Sunum için örnek veri yükleyicisinin testleri (sadece Debug). Bellekteki sahte depolarla çalışır,
/// gerçek veritabanına dokunmaz.
/// </summary>
public class OrnekVeriTestleri
{
    private readonly ProgramSaati _saat = new();
    private readonly SaatliOrtam _ortam;
    private readonly OrnekVeriServisi _servis;

    public OrnekVeriTestleri()
    {
        _ortam = new SaatliOrtam(_saat);
        _servis = Servis(_ortam, _saat);
    }

    private static OrnekVeriServisi Servis(SaatliOrtam o, ProgramSaati saat) =>
        new(saat, o.KullaniciServisi, o.KayitServisi, o.TanimServisi, o.GemiServisi, o.AracServisi,
            o.TalepServisi, o.MakbuzServisi, o.TahsilatServisi);

    [Fact]
    public void BosVeritabaninda_KayitlarEklenir()
    {
        OrnekVeriSonucu sonuc = _servis.Yukle(_ortam.Mudur);

        Assert.Equal(5, _ortam.Gemiler.TumunuGetir().Count);
        Assert.Equal(33, _ortam.Araclar.TumunuGetir().Count);
        Assert.Equal(3, _ortam.Acenteler.TumunuGetir().Count);
        Assert.Equal(7, _ortam.Tuccarlar.TumunuGetir().Count);   // 6 tüccar + onay bekleyen başvuru
        Assert.Equal(5, sonuc.GemiSayisi);
        Assert.Equal(33, sonuc.AracSayisi);
        Assert.Equal(_ortam.Talepler.TumunuGetir().Count, sonuc.TalepSayisi);
        Assert.Equal(_ortam.Makbuzlar.TumunuGetir().Count, sonuc.MakbuzSayisi);
    }

    [Fact]
    public void HerRoldenHesapAcilir_IlkGiristeSifreDegistirilir()
    {
        OrnekVeriSonucu sonuc = _servis.Yukle(_ortam.Mudur);

        KullaniciRolu[] roller = [KullaniciRolu.RihtimGozetmeni, KullaniciRolu.SahaGozetmeni,
            KullaniciRolu.SahaSorumlusu, KullaniciRolu.Maliye, KullaniciRolu.Tuccar];
        Assert.Equal(roller, sonuc.Hesaplar.Select(h => h.Rol));
        Assert.All(sonuc.Hesaplar, h => Assert.False(string.IsNullOrWhiteSpace(h.GeciciSifre)));

        foreach (OrnekHesap hesap in sonuc.Hesaplar)
        {
            Kullanici kullanici = _ortam.Kullanicilar.TumunuGetir().Single(k => k.KullaniciAdi == hesap.KullaniciAdi);
            Assert.True(kullanici.SifreDegistirmeli);
            Assert.Equal(HesapDurumu.Aktif, kullanici.Durum);
        }

        // Tüccar hesabının araçları var
        Kullanici tuccar = _ortam.Kullanicilar.TumunuGetir().Single(k => k.KullaniciAdi == "kuzey.yildizi");
        Assert.NotEmpty(_ortam.AracServisi.AraclariGetir(tuccar));
    }

    [Fact]
    public void OnayBekleyenBasvuruEklenir_SifresiGosterilmez()
    {
        OrnekVeriSonucu sonuc = _servis.Yukle(_ortam.Mudur);

        Kullanici basvuru = _ortam.Kullanicilar.TumunuGetir().Single(k => k.KullaniciAdi == "sahil.oto");
        Assert.Equal(HesapDurumu.OnayBekliyor, basvuru.Durum);
        Assert.DoesNotContain(sonuc.Hesaplar, h => h.KullaniciAdi == "sahil.oto");
    }

    [Fact]
    public void KayitVarsa_YuklenmezVeHicbirSeyEklenmez()
    {
        _ortam.TanimServisi.AcenteEkle(_ortam.Mudur, "Önceden eklenmiş acente", null);

        Assert.NotNull(_servis.YuklemeEngeli(_ortam.Mudur));
        Assert.Throws<InvalidOperationException>(() => _servis.Yukle(_ortam.Mudur));
        Assert.Empty(_ortam.Gemiler.TumunuGetir());
        Assert.Single(_ortam.Kullanicilar.TumunuGetir());
    }

    [Fact]
    public void MudurDegilse_Yuklenmez()
    {
        var maliye = new Kullanici { Id = 99, AdSoyad = "Örnek Maliye", Rol = KullaniciRolu.Maliye };

        Assert.NotNull(_servis.YuklemeEngeli(maliye));
        Assert.Throws<InvalidOperationException>(() => _servis.Yukle(maliye));
    }

    [Fact]
    public void AzamiSureyeYakinAracVar()
    {
        _servis.Yukle(_ortam.Mudur);

        AracSatiri arac = _ortam.AracServisi.AraclariGetir(_ortam.Mudur).Single(a => a.SasiNo == "MRSAT9M2400428830");
        // 172 gün (gece 23:30'dan sonra çalıştırılırsa 173)
        Assert.InRange(arac.Gun, 172, 173);
        Assert.False(arac.SuresiDolduMu);
        Assert.Equal(AracDurumu.Sahada, arac.Durum);
    }

    [Fact]
    public void GemilerinAsamalari()
    {
        _servis.Yukle(_ortam.Mudur);
        Dictionary<string, GemiSatiri> gemiler = _ortam.GemiServisi.GemileriGetir(_ortam.Mudur).ToDictionary(g => g.Ad);

        Assert.Equal(GemiAsamasi.Ayrildi, gemiler["MARSA ATLAS"].Asama);
        Assert.Equal(GemiAsamasi.Ayrildi, gemiler["MARSA POLARIS"].Asama);
        Assert.Equal(GemiAsamasi.Ayrildi, gemiler["MARSA HORIZON"].Asama);
        Assert.Equal(GemiAsamasi.OdemeBekliyor, gemiler["MARSA PIONEER"].Asama);
        Assert.Equal(GemiAsamasi.BosaltmaSuruyor, gemiler["MARSA AURORA"].Asama);

        // Rıhtımdaki gemi gecikmede
        GemiBorcu borc = _ortam.TalepServisi.GemiBorcuHesapla(gemiler["MARSA PIONEER"].Id, DateTime.Now);
        Assert.True(borc.Ucret.GecikmeGunu > 0);
    }

    [Fact]
    public void Tahsilatlar_Son30GuneYayilir()
    {
        _servis.Yukle(_ortam.Mudur);
        DateTime sinir = DateTime.Today.AddDays(-30);

        int gunSayisi = _ortam.Makbuzlar.TumunuGetir()
            .Where(m => m.OdemeTarihi >= sinir)
            .Select(m => m.OdemeTarihi.Date)
            .Distinct()
            .Count();

        Assert.True(gunSayisi >= 18, $"Son 30 günde {gunSayisi} günde tahsilat var.");
        Assert.Contains(_ortam.Makbuzlar.TumunuGetir(), m => m.OdemeTarihi.Date == DateTime.Today);
    }

    [Fact]
    public void BekleyenTalepler_BugunVeDunden()
    {
        _servis.Yukle(_ortam.Mudur);
        List<OdemeTalebi> bekleyenler = _ortam.Talepler.BekleyenTalepler();

        Assert.Equal(5, bekleyenler.Count);
        Assert.Single(bekleyenler, t => t.DuzenlemeTarihi.Date == DateTime.Today.AddDays(-1));
        Assert.Single(bekleyenler, t => t.GemiId != null);
        Assert.Equal(4, bekleyenler.Count(t => t.DuzenlemeTarihi.Date == DateTime.Today));
    }

    [Fact]
    public void DegerTavaniUygulananTalepVar()
    {
        _servis.Yukle(_ortam.Mudur);

        Assert.Contains(_ortam.Talepler.TumunuGetir().SelectMany(t => t.Kalemler),
            k => k.UcretTuru == UcretTuru.TavanIndirimi && k.TutarUsd < 0);
    }

    [Fact]
    public void BasariliYuklemedenSonra_SaatGercekSaateDoner()
    {
        _servis.Yukle(_ortam.Mudur);

        Assert.False(_saat.AyarliMi);
        Assert.InRange(_saat.Simdi, DateTime.Now.AddSeconds(-5), DateTime.Now);
    }

    [Fact]
    public void YuklemeYaridaHataVerirse_SaatGercekSaateDoner()
    {
        // 14 numaralı rıhtım yok: ilk gemi eklenir (saat 175 gün öncesine alınmıştır), ikinci gemide hata çıkar
        var saat = new ProgramSaati();
        var ortam = new SaatliOrtam(saat, rihtim14Var: false);
        OrnekVeriServisi servis = Servis(ortam, saat);

        Assert.Throws<InvalidOperationException>(() => servis.Yukle(ortam.Mudur));

        Assert.NotEmpty(ortam.Gemiler.TumunuGetir());
        Assert.False(saat.AyarliMi);
        Assert.InRange(saat.Simdi, DateTime.Now.AddSeconds(-5), DateTime.Now);
    }
}
#endif
