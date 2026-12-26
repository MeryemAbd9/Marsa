using Marsa.IsMantigi.Servisler;
using Marsa.VeriErisim.Enumlar;
using Marsa.VeriErisim.Varliklar;

namespace Marsa.Testler;

/// <summary>
/// Ücretler ekranının sorgularını test eder: rollere göre talep ve makbuz listeleri, düğme bayrakları, makbuz belgesi.
/// </summary>
public class TahsilatTestleri
{
    private readonly AracTestOrtami _ortam = new();

    private TahsilatServisi Servis => _ortam.TahsilatServisi;

    // Tüccar A'nın 15 günlük aracı (145,3 USD), Tüccar B'nin aracı ve bir gemi talebi
    private (OdemeTalebi TalepA, OdemeTalebi TalepB, OdemeTalebi GemiTalebi) UcTalepHazirla()
    {
        OdemeTalebi gemi = _ortam.GemiTalebiEkle();
        OdemeTalebi a = _ortam.TalepCikar(_ortam.GunlukArac(15, "ORNEK00000A00001"));

        AracSatiri b = _ortam.Servis.Kaydet(_ortam.Mudur,
            AracTestOrtami.Bilgi("ORNEK00000B00001", tuccarId: 2, giris: DateTime.Now.AddDays(-2.5)));
        OdemeTalebi talepB = _ortam.TalepServisi.AracIcinOlustur(_ortam.SahaSorumlusu, b.SasiNo);

        return (a, talepB, gemi);
    }

    // ---------- Talep listesi ----------

    [Fact]
    public void Talepler_SahaSorumlusuHepsiniEnYenisiOnceGorur()
    {
        var (a, b, gemi) = UcTalepHazirla();

        List<TalepSatiri> liste = Servis.TalepleriGetir(_ortam.SahaSorumlusu);

        Assert.Equal([b.Id, a.Id, gemi.Id], liste.Select(t => t.Id));

        TalepSatiri aracSatiri = liste.Single(t => t.Id == a.Id);
        Assert.Equal(TalepTuru.Arac, aracSatiri.Tur);
        Assert.Equal("Örnek Tüccar A", aracSatiri.Odeyen);
        Assert.Equal("ORNEK00000A00001", aracSatiri.Konu);
        Assert.Equal(145.3m, aracSatiri.ToplamUsd);

        TalepSatiri gemiSatiri = liste.Single(t => t.Id == gemi.Id);
        Assert.Equal(TalepTuru.Gemi, gemiSatiri.Tur);
        Assert.Equal("Örnek Acente", gemiSatiri.Odeyen);
        Assert.Equal("ÖRNEK-2 (sefer S-2)", gemiSatiri.Konu);
    }

    [Fact]
    public void Talepler_TuccarSadeceKendiTaleplerimiGorur()
    {
        var (a, b, _) = UcTalepHazirla();

        Assert.Equal([a.Id], Servis.TalepleriGetir(_ortam.TuccarA).Select(t => t.Id));
        Assert.Equal([b.Id], Servis.TalepleriGetir(_ortam.TuccarB).Select(t => t.Id));
    }

    [Fact]
    public void Talepler_GozetmenlerVeBagsizTuccarGoremez()
    {
        var bagsizTuccar = new Kullanici { Id = 20, Rol = KullaniciRolu.Tuccar, TuccarId = null };

        Assert.Throws<UnauthorizedAccessException>(() => Servis.TalepleriGetir(_ortam.RihtimGozetmeni));
        Assert.Throws<UnauthorizedAccessException>(() => Servis.TalepleriGetir(_ortam.SahaGozetmeni));
        Assert.Throws<UnauthorizedAccessException>(() => Servis.TalepleriGetir(bagsizTuccar));
    }

    [Fact]
    public void Talepler_DunkuAracTalebiSuresiDolmusGorunurGemiTalebiDolmaz()
    {
        var (a, _, gemi) = UcTalepHazirla();
        a.DuzenlemeTarihi = a.DuzenlemeTarihi.AddDays(-1);

        List<TalepSatiri> liste = Servis.TalepleriGetir(_ortam.Mudur);

        Assert.True(liste.Single(t => t.Id == a.Id).SuresiDolduMu);
        Assert.False(liste.Single(t => t.Id == gemi.Id).SuresiDolduMu);
    }

    // ---------- Talep detayı ve düğmeler ----------

    [Fact]
    public void Detay_KalemlerToplamaEsitVeDuzenleyenAdiGelir()
    {
        var (a, _, _) = UcTalepHazirla();

        TalepDetayi detay = Servis.TalepDetayiGetir(_ortam.Maliye, a.Id);

        Assert.Equal([75m, 42.7m, 27.6m], detay.Kalemler.Select(k => k.TutarUsd));
        Assert.Equal(detay.Satir.ToplamUsd, detay.Kalemler.Sum(k => k.TutarUsd));
        Assert.Equal("Örnek Saha Sorumlusu", detay.DuzenleyenAdi);
    }

    [Theory]
    [InlineData(KullaniciRolu.Maliye, true, false)]
    [InlineData(KullaniciRolu.SahaSorumlusu, false, true)]
    [InlineData(KullaniciRolu.Mudur, true, true)]
    [InlineData(KullaniciRolu.Tuccar, false, false)]
    public void Detay_BekleyenTalepteDugmelerRoleGoreAcilir(KullaniciRolu rol, bool odenebilir, bool iptalEdilebilir)
    {
        var (a, _, _) = UcTalepHazirla();
        var kullanici = new Kullanici { Id = 30, Rol = rol, TuccarId = 1 };

        TalepDetayi detay = Servis.TalepDetayiGetir(kullanici, a.Id);

        Assert.Equal(odenebilir, detay.OdenebilirMi);
        Assert.Equal(iptalEdilebilir, detay.IptalEdilebilirMi);
        Assert.Null(detay.OdemeEngeli);
    }

    [Fact]
    public void Detay_SuresiDolanTalepOdenemezNedeniYazarIptalAcikKalir()
    {
        var (a, _, _) = UcTalepHazirla();
        a.DuzenlemeTarihi = a.DuzenlemeTarihi.AddDays(-1);

        TalepDetayi maliye = Servis.TalepDetayiGetir(_ortam.Maliye, a.Id);
        Assert.False(maliye.OdenebilirMi);
        Assert.Contains("süresi doldu", maliye.OdemeEngeli);

        TalepDetayi mudur = Servis.TalepDetayiGetir(_ortam.Mudur, a.Id);
        Assert.False(mudur.OdenebilirMi);
        Assert.True(mudur.IptalEdilebilirMi);

        // Ödeme alamayan role neden gösterilmez
        Assert.Null(Servis.TalepDetayiGetir(_ortam.SahaSorumlusu, a.Id).OdemeEngeli);
    }

    [Fact]
    public void Detay_OdenebilirGorunenTalepGercektenOdenir()
    {
        var (a, _, gemi) = UcTalepHazirla();

        Assert.True(Servis.TalepDetayiGetir(_ortam.Maliye, a.Id).OdenebilirMi);
        Assert.True(Servis.TalepDetayiGetir(_ortam.Maliye, gemi.Id).OdenebilirMi);

        _ortam.Ode(a);
        _ortam.Ode(gemi);
    }

    [Fact]
    public void Detay_OdenmisTalepteMakbuzSadeceMakbuzGorebilenlereVerilir()
    {
        var (a, _, _) = UcTalepHazirla();
        Makbuz makbuz = _ortam.Ode(a);

        TalepDetayi maliye = Servis.TalepDetayiGetir(_ortam.Maliye, a.Id);
        Assert.Equal(makbuz.Id, maliye.MakbuzId);
        Assert.Equal(makbuz.MakbuzNo, maliye.MakbuzNo);
        Assert.False(maliye.OdenebilirMi);
        Assert.False(maliye.IptalEdilebilirMi);
        Assert.Null(maliye.OdemeEngeli);

        Assert.Equal(makbuz.Id, Servis.TalepDetayiGetir(_ortam.TuccarA, a.Id).MakbuzId);
        Assert.Null(Servis.TalepDetayiGetir(_ortam.SahaSorumlusu, a.Id).MakbuzId);
    }

    [Fact]
    public void Detay_TuccarBaskasininTalebiniAcamaz()
    {
        var (_, b, gemi) = UcTalepHazirla();

        Assert.Throws<UnauthorizedAccessException>(() => Servis.TalepDetayiGetir(_ortam.TuccarA, b.Id));
        Assert.Throws<UnauthorizedAccessException>(() => Servis.TalepDetayiGetir(_ortam.TuccarA, gemi.Id));
        Assert.Throws<InvalidOperationException>(() => Servis.TalepDetayiGetir(_ortam.Mudur, 999));
    }

    // ---------- Makbuzlar ----------

    [Fact]
    public void Makbuzlar_MaliyeHepsiniTuccarSadeceKendisininkiniGorur()
    {
        var (a, b, gemi) = UcTalepHazirla();
        Makbuz mGemi = _ortam.Ode(gemi);
        Makbuz mA = _ortam.Ode(a);
        Makbuz mB = _ortam.Ode(b);

        List<MakbuzSatiri> hepsi = Servis.MakbuzlariGetir(_ortam.Maliye);
        Assert.Equal([mB.Id, mA.Id, mGemi.Id], hepsi.Select(m => m.Id));

        MakbuzSatiri satir = hepsi.Single(m => m.Id == mA.Id);
        Assert.Equal(a.TalepNo, satir.TalepNo);
        Assert.Equal("Örnek Tüccar A", satir.Odeyen);
        Assert.Equal(145.3m, satir.TutarUsd);
        Assert.Equal("Örnek Maliye", satir.TahsilEdenAdi);

        Assert.Equal([mA.Id], Servis.MakbuzlariGetir(_ortam.TuccarA).Select(m => m.Id));
    }

    [Theory]
    [InlineData(KullaniciRolu.SahaSorumlusu)]
    [InlineData(KullaniciRolu.SahaGozetmeni)]
    [InlineData(KullaniciRolu.RihtimGozetmeni)]
    public void Makbuzlar_YetkisizRolGoremez(KullaniciRolu rol)
    {
        var kullanici = new Kullanici { Id = 30, Rol = rol };

        Assert.Throws<UnauthorizedAccessException>(() => Servis.MakbuzlariGetir(kullanici));
        Assert.Throws<UnauthorizedAccessException>(() => Servis.MakbuzBelgesiGetir(kullanici, 1));
    }

    [Fact]
    public void MakbuzBelgesi_AracTalebindeBilgilerDogru()
    {
        var (a, _, _) = UcTalepHazirla();
        Makbuz makbuz = _ortam.Ode(a);

        MakbuzBelgesi belge = Servis.MakbuzBelgesiGetir(_ortam.TuccarA, makbuz.Id);

        Assert.Equal(makbuz.MakbuzNo, belge.MakbuzNo);
        Assert.Equal(a.TalepNo, belge.TalepNo);
        Assert.Equal(TalepTuru.Arac, belge.Tur);
        Assert.Equal("Örnek Tüccar A", belge.Odeyen);
        Assert.Equal(145.3m, belge.ToplamUsd);
        Assert.Equal(3, belge.Kalemler.Count);
        Assert.Equal("Örnek Saha Sorumlusu", belge.DuzenleyenAdi);
        Assert.Equal("Örnek Maliye", belge.TahsilEdenAdi);

        Dictionary<string, string> konu = belge.KonuBilgileri.ToDictionary(b => b.Baslik, b => b.Deger);
        Assert.Equal("ORNEK00000A00001", konu["Şasi no"]);
        Assert.Equal("Otomobil / Beyaz", konu["Araç"]);
        Assert.Equal("1,5 ton", konu["Ağırlık"]);
        Assert.Equal("ÖRNEK-1 (sefer S-1)", konu["Geldiği gemi"]);
    }

    [Fact]
    public void MakbuzBelgesi_GemiTalebindeAcenteVeRihtimBilgileriGelir()
    {
        var (_, _, gemi) = UcTalepHazirla();
        Makbuz makbuz = _ortam.MakbuzServisi.OdemeAl(_ortam.Mudur, gemi.Id);

        MakbuzBelgesi belge = Servis.MakbuzBelgesiGetir(_ortam.Maliye, makbuz.Id);

        Assert.Equal(TalepTuru.Gemi, belge.Tur);
        Assert.Equal("Örnek Acente", belge.Odeyen);
        Assert.Equal("000 000 00 00", belge.OdeyenTelefon);
        Assert.Equal(600m, belge.ToplamUsd);
        Assert.Equal("Örnek Müdür", belge.TahsilEdenAdi);

        Dictionary<string, string> konu = belge.KonuBilgileri.ToDictionary(b => b.Baslik, b => b.Deger);
        Assert.Equal("ÖRNEK-2", konu["Gemi"]);
        Assert.Equal("S-2", konu["Sefer no"]);
        Assert.Equal("14", konu["Rıhtım"]);
        Assert.True(konu.ContainsKey("Boşaltma bitişi"));
        Assert.True(konu.ContainsKey("Ayrılış"));
    }

    [Fact]
    public void MakbuzBelgesi_TuccarBaskasininMakbuzunuAcamaz()
    {
        var (_, b, gemi) = UcTalepHazirla();
        Makbuz mB = _ortam.Ode(b);
        Makbuz mGemi = _ortam.Ode(gemi);

        Assert.Throws<UnauthorizedAccessException>(() => Servis.MakbuzBelgesiGetir(_ortam.TuccarA, mB.Id));
        Assert.Throws<UnauthorizedAccessException>(() => Servis.MakbuzBelgesiGetir(_ortam.TuccarA, mGemi.Id));
        Assert.Throws<InvalidOperationException>(() => Servis.MakbuzBelgesiGetir(_ortam.Maliye, 999));
    }
}
