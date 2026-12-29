using Marsa.IsMantigi.Servisler;
using Marsa.VeriErisim.Enumlar;
using Marsa.VeriErisim.Varliklar;

namespace Marsa.Testler;

/// <summary>
/// İşlemler (Araçlar) ekranının kullandığı servis metotlarını test eder:
/// liste, detay (ücret, uyarı, düğme bayrakları), form seçenekleri ve tüccar ekleme yetkisi.
/// </summary>
public class AracEkraniTestleri
{
    private readonly AracTestOrtami _ortam = new();

    private AracDetayi Detay(Kullanici kullanici, Arac arac) => _ortam.Servis.DetayGetir(kullanici, arac.Id);

    private Kullanici Rol(KullaniciRolu rol) => rol switch
    {
        KullaniciRolu.Mudur => _ortam.Mudur,
        KullaniciRolu.SahaGozetmeni => _ortam.SahaGozetmeni,
        KullaniciRolu.SahaSorumlusu => _ortam.SahaSorumlusu,
        KullaniciRolu.Maliye => _ortam.Maliye,
        KullaniciRolu.RihtimGozetmeni => _ortam.RihtimGozetmeni,
        _ => _ortam.TuccarA
    };

    // ---------- Liste ----------

    [Theory]
    [InlineData(KullaniciRolu.SahaGozetmeni, true)]
    [InlineData(KullaniciRolu.SahaSorumlusu, true)]
    [InlineData(KullaniciRolu.Maliye, true)]
    [InlineData(KullaniciRolu.Mudur, true)]
    [InlineData(KullaniciRolu.Tuccar, true)]
    [InlineData(KullaniciRolu.RihtimGozetmeni, false)]
    public void Liste_RoleGoreAcilir(KullaniciRolu rol, bool gorur)
    {
        if (gorur)
        {
            _ortam.Servis.AraclariGetir(Rol(rol));
        }
        else
        {
            Assert.Throws<UnauthorizedAccessException>(() => _ortam.Servis.AraclariGetir(Rol(rol)));
        }
    }

    [Fact]
    public void Liste_EnYeniOnceGelirGunVeSureBilgisiDoludur()
    {
        _ortam.GunlukArac(181, "ORNEK00000A00001");
        _ortam.GunlukArac(15, "ORNEK00000A00002");

        List<AracSatiri> liste = _ortam.Servis.AraclariGetir(_ortam.Mudur);

        Assert.Equal(["ORNEK00000A00002", "ORNEK00000A00001"], liste.Select(a => a.SasiNo));
        Assert.Equal(15, liste[0].Gun);
        Assert.False(liste[0].SuresiDolduMu);
        Assert.Equal(181, liste[1].Gun);
        Assert.True(liste[1].SuresiDolduMu);
        Assert.Equal("ÖRNEK-1", liste[0].GemiAdi);
        Assert.Equal("Örnek Tüccar A", liste[0].TuccarAdi);
    }

    [Fact]
    public void Liste_TuccarSadeceKendiAraclariniGorur()
    {
        _ortam.Servis.Kaydet(_ortam.Mudur, AracTestOrtami.Bilgi("ORNEK00000A00001", tuccarId: 1));
        _ortam.Servis.Kaydet(_ortam.Mudur, AracTestOrtami.Bilgi("ORNEK00000B00001", tuccarId: 2));

        Assert.Equal(["ORNEK00000A00001"], _ortam.Servis.AraclariGetir(_ortam.TuccarA).Select(a => a.SasiNo));
        Assert.Equal(["ORNEK00000B00001"], _ortam.Servis.AraclariGetir(_ortam.TuccarB).Select(a => a.SasiNo));
        Assert.Equal(2, _ortam.Servis.AraclariGetir(_ortam.SahaSorumlusu).Count);
    }

    [Fact]
    public void Liste_TuccaraBaglanmamisHesapGoremez()
    {
        var bagsiz = new Kullanici { Id = 50, Rol = KullaniciRolu.Tuccar, TuccarId = null };

        Assert.Throws<UnauthorizedAccessException>(() => _ortam.Servis.AraclariGetir(bagsiz));
    }

    // ---------- Detay: ücret ----------

    [Fact]
    public void Detay_BugunkuUcretiVeKalanGunuVerir()
    {
        // 1,5 ton, mekanizmayla, 15 gün = 75 + 42,7 + 10 x 2,76 = 145,3 USD
        Arac arac = _ortam.GunlukArac(15);

        AracDetayi detay = Detay(_ortam.Mudur, arac);

        Assert.Equal(145.3m, detay.ToplamUsd);
        Assert.Equal(0, detay.OdenenUsd);
        Assert.Equal(145.3m, detay.KalanUsd);
        Assert.Equal(165, detay.AzamiSureyeKalanGun);
        Assert.Equal([UcretTuru.Bosaltma, UcretTuru.Garaj, UcretTuru.Ardiye], detay.Kalemler.Select(k => k.UcretTuru));
        Assert.Equal(10, detay.Kalemler[2].Miktar);
        Assert.Equal(2.76m, detay.Kalemler[2].BirimFiyatUsd);
        Assert.Equal("S-1", detay.GemiSeferNo);
        Assert.Equal(arac.SasiNo, detay.Bilgi.SasiNo);
        Assert.Equal(AracTestOrtami.DuranGemiId, detay.Bilgi.GemiId);
        Assert.Null(detay.Uyari);
    }

    [Fact]
    public void Detay_TavanAsilincaIndirimKalemiEklenir()
    {
        // Değer 200 USD: tavan 100 USD
        Arac arac = _ortam.GunlukArac(15, deger: 200);

        AracDetayi detay = Detay(_ortam.Mudur, arac);

        Assert.Equal(100m, detay.ToplamUsd);
        KalemSatiri indirim = Assert.Single(detay.Kalemler, k => k.UcretTuru == UcretTuru.TavanIndirimi);
        Assert.Equal(-45.3m, indirim.TutarUsd);
    }

    [Fact]
    public void Detay_DevredilenAracinUcretiGosterilmez()
    {
        Arac arac = _ortam.GunlukArac(181);
        _ortam.Servis.LimanaDevret(_ortam.Mudur, arac.SasiNo);

        AracDetayi detay = Detay(_ortam.Mudur, arac);

        Assert.Null(detay.ToplamUsd);
        Assert.Empty(detay.Kalemler);
        Assert.Null(detay.AzamiSureyeKalanGun);
        Assert.False(detay.DevredilebilirMi);
        Assert.Equal("Araç zaten limana devredildi.", detay.DevirEngeli);
    }

    // ---------- Detay: yetki ----------

    [Fact]
    public void Detay_TuccarBaskasininAraciniAcamaz()
    {
        AracSatiri baskasinin = _ortam.Servis.Kaydet(_ortam.Mudur, AracTestOrtami.Bilgi("ORNEK00000B00001", tuccarId: 2));

        Assert.Throws<UnauthorizedAccessException>(() => _ortam.Servis.DetayGetir(_ortam.TuccarA, baskasinin.Id));
        Assert.Equal(baskasinin.Id, _ortam.Servis.DetayGetir(_ortam.TuccarB, baskasinin.Id).Satir.Id);
    }

    [Fact]
    public void Detay_OlmayanAracHataVerir()
    {
        Assert.Throws<InvalidOperationException>(() => _ortam.Servis.DetayGetir(_ortam.Mudur, 999));
        Assert.Throws<UnauthorizedAccessException>(() => _ortam.Servis.DetayGetir(_ortam.RihtimGozetmeni, 999));
    }

    // ---------- Detay: düğmeler ----------

    // Sahadaki (talebi olmayan) araç: kim hangi düğmeyi görür
    [Theory]
    [InlineData(KullaniciRolu.SahaGozetmeni, true, false, false, false)]
    [InlineData(KullaniciRolu.SahaSorumlusu, false, true, false, false)]
    [InlineData(KullaniciRolu.Mudur, true, true, false, false)]
    [InlineData(KullaniciRolu.Maliye, false, false, false, false)]
    [InlineData(KullaniciRolu.Tuccar, false, false, false, false)]
    public void Detay_SahadakiAracinDugmeleriRoleGoredir(KullaniciRolu rol, bool duzelt, bool talep, bool cikis, bool devir)
    {
        Arac arac = _ortam.GunlukArac(15);

        AracDetayi detay = Detay(Rol(rol), arac);

        Assert.Equal(duzelt, detay.DuzeltilebilirMi);
        Assert.Equal(talep, detay.TalepCikarilabilirMi);
        Assert.Equal(cikis, detay.CikisYapilabilirMi);
        Assert.Equal(devir, detay.DevredilebilirMi);
    }

    [Fact]
    public void Detay_EngelNedeniSadeceIslemiYapabilenRoleYazilir()
    {
        Arac arac = _ortam.GunlukArac(15);

        AracDetayi gozetmen = Detay(_ortam.SahaGozetmeni, arac);
        Assert.Equal("Ödeme yapılmadan araç çıkış yapamaz.", gozetmen.CikisEngeli);
        Assert.Null(gozetmen.DevirEngeli);

        AracDetayi mudur = Detay(_ortam.Mudur, arac);
        Assert.Equal("Araç henüz azami saha süresini doldurmadı.", mudur.DevirEngeli);

        AracDetayi tuccar = Detay(_ortam.TuccarA, arac);
        Assert.Null(tuccar.DuzeltmeEngeli);
        Assert.Null(tuccar.TalepEngeli);
        Assert.Null(tuccar.CikisEngeli);
        Assert.Null(tuccar.DevirEngeli);
    }

    [Fact]
    public void Detay_TalepCikincaDuzeltmeVeYeniTalepKapanir()
    {
        Arac arac = _ortam.GunlukArac(15);
        OdemeTalebi talep = _ortam.TalepCikar(arac);

        AracDetayi detay = Detay(_ortam.Mudur, arac);

        Assert.Equal(talep.TalepNo, detay.BekleyenTalepNo);
        Assert.False(detay.DuzeltilebilirMi);
        Assert.NotNull(detay.DuzeltmeEngeli);
        Assert.False(detay.TalepCikarilabilirMi);
        Assert.Equal("Bu araç için bekleyen bir ödeme talebi var. Süresi geçtiyse önce iptal edin.", detay.TalepEngeli);
        Assert.False(detay.CikisYapilabilirMi);
        Assert.Null(detay.Uyari);
    }

    [Fact]
    public void Detay_SuresiDolanTalepIcinUyariVerilir()
    {
        Arac arac = _ortam.GunlukArac(15);
        OdemeTalebi talep = _ortam.TalepCikar(arac);
        talep.DuzenlemeTarihi = DateTime.Now.AddDays(-1);

        AracDetayi detay = Detay(_ortam.SahaSorumlusu, arac);

        Assert.NotNull(detay.Uyari);
        Assert.Contains(talep.TalepNo, detay.Uyari);
        Assert.Contains("Ücretler", detay.Uyari);
    }

    [Fact]
    public void Detay_OdenenAracCikabilirAmaYeniTalepCikmaz()
    {
        Arac arac = _ortam.GunlukArac(15);
        _ortam.Ode(_ortam.TalepCikar(arac));

        AracDetayi detay = Detay(_ortam.Mudur, arac);

        Assert.True(detay.CikisYapilabilirMi);
        Assert.Null(detay.CikisEngeli);
        Assert.False(detay.TalepCikarilabilirMi);
        Assert.Equal("Bu aracın ödenecek ücret farkı yok.", detay.TalepEngeli);
        Assert.Equal(145.3m, detay.OdenenUsd);
        Assert.Equal(0, detay.KalanUsd);
        Assert.True(Detay(_ortam.SahaGozetmeni, arac).CikisYapilabilirMi);
    }

    [Fact]
    public void Detay_OdemedenSonraArdiyeArtincaFarkTalebiIstenir()
    {
        Arac arac = _ortam.GunlukArac(5);
        _ortam.Ode(_ortam.TalepCikar(arac));
        AracTestOrtami.GunGecir(arac, 10);

        AracDetayi detay = Detay(_ortam.Mudur, arac);

        Assert.True(detay.KalanUsd > 0);
        Assert.False(detay.CikisYapilabilirMi);
        Assert.StartsWith("Ödemeden sonra ardiye arttı", detay.CikisEngeli);
        Assert.True(detay.TalepCikarilabilirMi);
        Assert.NotNull(detay.Uyari);
    }

    [Fact]
    public void Detay_AzamiSureyiGecenAracSadeceDevredilir()
    {
        Arac arac = _ortam.GunlukArac(181);

        AracDetayi detay = Detay(_ortam.Mudur, arac);

        Assert.True(detay.Satir.SuresiDolduMu);
        Assert.Equal(0, detay.AzamiSureyeKalanGun);
        Assert.NotNull(detay.Uyari);
        Assert.True(detay.DevredilebilirMi);
        Assert.False(detay.TalepCikarilabilirMi);
        Assert.StartsWith("Araç azami saha süresini geçti", detay.TalepEngeli);
        Assert.False(detay.CikisYapilabilirMi);
    }

    [Fact]
    public void Detay_CikanAracinGunuSabitKalirVeDugmeYoktur()
    {
        Arac arac = _ortam.GunlukArac(15);
        _ortam.Ode(_ortam.TalepCikar(arac));
        _ortam.CikisYap(arac);

        AracDetayi detay = Detay(_ortam.Mudur, arac);

        Assert.Equal(AracDurumu.Cikti, detay.Satir.Durum);
        Assert.Equal(15, detay.Satir.Gun);
        Assert.Null(detay.AzamiSureyeKalanGun);
        Assert.Equal(145.3m, detay.ToplamUsd);
        Assert.False(detay.DuzeltilebilirMi);
        Assert.False(detay.TalepCikarilabilirMi);
        Assert.False(detay.CikisYapilabilirMi);
        Assert.False(detay.DevredilebilirMi);
    }

    // ---------- Form seçenekleri ----------

    [Fact]
    public void Form_SadeceAyrilmamisGemilerVeTuccarlarGelir()
    {
        AracFormSecenekleri secenekler = _ortam.Servis.FormSecenekleri(_ortam.SahaGozetmeni);

        SecimSatiri gemi = Assert.Single(secenekler.Gemiler);
        Assert.Equal(AracTestOrtami.DuranGemiId, gemi.Id);
        Assert.Equal("ÖRNEK-1 (sefer S-1)", gemi.Ad);
        Assert.Equal(["Örnek Tüccar A", "Örnek Tüccar B"], secenekler.Tuccarlar.Select(t => t.Ad));
    }

    [Fact]
    public void Form_DuzeltmedeAracinAyrilmisGemisiDeListededir()
    {
        // Ayrılmış gemiden gelen araç (gemi ayrılmadan önce kaydedilmiş gibi doğrudan depoya)
        var arac = new Arac
        {
            SasiNo = "ORNEK00000C00001", AgirlikTon = 1.5m, DegerUsd = 10000, BosaltmaYontemi = BosaltmaYontemi.KendiMotoruyla,
            GemiId = AracTestOrtami.AyrilanGemiId, TuccarId = 1, SahaGirisZamani = DateTime.Now.AddDays(-28), Durum = AracDurumu.Sahada
        };
        _ortam.Araclar.Ekle(arac);

        AracFormSecenekleri secenekler = _ortam.Servis.FormSecenekleri(_ortam.Mudur, arac.Id);

        // En son yanaşan önce: ayrılan gemi 30 gün, duran gemi 400 gün önce yanaştı
        Assert.Equal([AracTestOrtami.AyrilanGemiId, AracTestOrtami.DuranGemiId], secenekler.Gemiler.Select(g => g.Id));
    }

    [Theory]
    [InlineData(KullaniciRolu.SahaGozetmeni, true)]
    [InlineData(KullaniciRolu.Mudur, true)]
    [InlineData(KullaniciRolu.SahaSorumlusu, false)]
    [InlineData(KullaniciRolu.Maliye, false)]
    [InlineData(KullaniciRolu.Tuccar, false)]
    public void Form_SadeceAracKaydiYapabilenAcar(KullaniciRolu rol, bool acar)
    {
        if (acar)
        {
            _ortam.Servis.FormSecenekleri(Rol(rol));
        }
        else
        {
            Assert.Throws<UnauthorizedAccessException>(() => _ortam.Servis.FormSecenekleri(Rol(rol)));
        }
    }

    // ---------- Tüccar ekleme ----------

    [Theory]
    [InlineData(KullaniciRolu.SahaGozetmeni, true)]
    [InlineData(KullaniciRolu.Mudur, true)]
    [InlineData(KullaniciRolu.SahaSorumlusu, false)]
    [InlineData(KullaniciRolu.Maliye, false)]
    [InlineData(KullaniciRolu.RihtimGozetmeni, false)]
    [InlineData(KullaniciRolu.Tuccar, false)]
    public void TuccarEkle_SadeceAracKaydiYapabilenEkler(KullaniciRolu rol, bool ekler)
    {
        var tanimlar = new TanimServisi(_ortam.Tuccarlar, _ortam.Acenteler, _ortam.Gemiler, _ortam.Araclar,
            _ortam.Kullanicilar, _ortam.Talepler);

        if (ekler)
        {
            Tuccar tuccar = tanimlar.TuccarEkle(Rol(rol), "  Örnek Tüccar C ", "000 000 00 00");
            Assert.Equal("Örnek Tüccar C", tuccar.AdSoyad);
            Assert.Equal(3, _ortam.Tuccarlar.TumunuGetir().Count);
        }
        else
        {
            Assert.Throws<UnauthorizedAccessException>(() => tanimlar.TuccarEkle(Rol(rol), "Örnek Tüccar C", null));
            Assert.Equal(2, _ortam.Tuccarlar.TumunuGetir().Count);
        }
    }

    [Theory]
    [InlineData(KullaniciRolu.SahaGozetmeni, true)]
    [InlineData(KullaniciRolu.Mudur, true)]
    [InlineData(KullaniciRolu.SahaSorumlusu, false)]
    [InlineData(KullaniciRolu.Maliye, false)]
    [InlineData(KullaniciRolu.RihtimGozetmeni, false)]
    [InlineData(KullaniciRolu.Tuccar, false)]
    public void TuccarGuncelle_SadeceAracKaydiYapabilenGunceller(KullaniciRolu rol, bool gunceller)
    {
        var tanimlar = new TanimServisi(_ortam.Tuccarlar, _ortam.Acenteler, _ortam.Gemiler, _ortam.Araclar,
            _ortam.Kullanicilar, _ortam.Talepler);
        Tuccar tuccar = _ortam.Tuccarlar.IdIleGetir(1)!;
        tuccar.Telefon = "111 111 11 11";

        if (gunceller)
        {
            tanimlar.TuccarGuncelle(Rol(rol), tuccar);
        }
        else
        {
            Assert.Throws<UnauthorizedAccessException>(() => tanimlar.TuccarGuncelle(Rol(rol), tuccar));
        }
    }

    [Fact]
    public void TuccarGuncelle_BosAdReddedilir()
    {
        var tanimlar = new TanimServisi(_ortam.Tuccarlar, _ortam.Acenteler, _ortam.Gemiler, _ortam.Araclar,
            _ortam.Kullanicilar, _ortam.Talepler);
        var tuccar = new Tuccar { Id = 1, AdSoyad = " " };

        Assert.Throws<ArgumentException>(() => tanimlar.TuccarGuncelle(_ortam.Mudur, tuccar));
    }

    [Fact]
    public void TuccarEkle_BosAdReddedilir()
    {
        var tanimlar = new TanimServisi(_ortam.Tuccarlar, _ortam.Acenteler, _ortam.Gemiler, _ortam.Araclar,
            _ortam.Kullanicilar, _ortam.Talepler);

        Assert.Throws<ArgumentException>(() => tanimlar.TuccarEkle(_ortam.Mudur, "  ", null));
    }
}
