using Marsa.IsMantigi.Guvenlik;
using Marsa.IsMantigi.Servisler;
using Marsa.VeriErisim.Enumlar;
using Marsa.VeriErisim.Varliklar;

namespace Marsa.Testler;

/// <summary>
/// Tüccar kaydı, müdür onayı, "Şifremi unuttum" talebi, geçici şifre, ilk girişte şifre belirleme,
/// Vergi / Kimlik No kuralları ve Ayarlar listeleri. Veritabanına bağlanmaz; sahte depolar kullanır.
/// </summary>
public class HesapTestleri
{
    private const string Sifre = "Gizli123";

    private readonly SahteRepository<Kullanici> _kullanicilar = new();
    private readonly SahteRepository<Tuccar> _tuccarlar = new();
    private readonly KayitServisi _kayit;
    private readonly KullaniciServisi _kullaniciServisi;
    private readonly GirisServisi _giris;
    private readonly Kullanici _mudur;

    public HesapTestleri()
    {
        _kayit = new KayitServisi(_kullanicilar, _tuccarlar);
        _kullaniciServisi = new KullaniciServisi(_kullanicilar, _tuccarlar);
        _giris = new GirisServisi(_kullanicilar);
        _giris.IlkMuduruOlustur("Mudur123");
        _mudur = _kullanicilar.TumunuGetir().Single();
    }

    private static TuccarKayitBilgisi Bilgi(string kullaniciAdi = "ornek.tuccar", string vergiNo = "1234567890",
        string sifre = Sifre, string? tekrar = null, string adSoyad = "Örnek Tüccar") =>
        new(adSoyad, "000 000 00 00", vergiNo, kullaniciAdi, sifre, tekrar ?? sifre);

    private Kullanici Kayit(string kullaniciAdi = "ornek.tuccar", string vergiNo = "1234567890") =>
        _kayit.TuccarKayitOl(Bilgi(kullaniciAdi, vergiNo));

    private Kullanici Calisan(KullaniciRolu rol) => new() { Id = 100 + (int)rol, AdSoyad = "Çalışan", Rol = rol };

    // ---------- Kayıt ol ----------

    [Fact]
    public void Kayit_TuccarHesabiOnayBekliyorOlarakAcilir()
    {
        Kullanici k = Kayit("  Ornek.Tuccar ");

        Assert.Equal("ornek.tuccar", k.KullaniciAdi);
        Assert.Equal(KullaniciRolu.Tuccar, k.Rol);
        Assert.Equal(HesapDurumu.OnayBekliyor, k.Durum);
        Assert.False(k.SifreDegistirmeli);
        Assert.NotEqual(Sifre, k.SifreHash);

        Tuccar tuccar = Assert.Single(_tuccarlar.TumunuGetir());
        Assert.Equal(tuccar.Id, k.TuccarId);
        Assert.Equal("1234567890", tuccar.VergiKimlikNo);
        Assert.Equal("Örnek Tüccar", tuccar.AdSoyad);
    }

    [Fact]
    public void Kayit_AyniVergiNo_MevcutTuccaraBaglanir_BilgileriDegismez()
    {
        _tuccarlar.Ekle(new Tuccar { Id = 7, AdSoyad = "Eski Kayıt", Telefon = "111", VergiKimlikNo = "1234567890" });

        Kullanici k = _kayit.TuccarKayitOl(Bilgi(vergiNo: "12345 67890", adSoyad: "Başka Ad"));

        Tuccar tuccar = Assert.Single(_tuccarlar.TumunuGetir());
        Assert.Equal(7, k.TuccarId);
        Assert.Equal("Eski Kayıt", tuccar.AdSoyad);
        Assert.Equal("111", tuccar.Telefon);
    }

    [Theory]
    [InlineData("", "1234567890", Sifre, Sifre)]            // kullanıcı adı boş
    [InlineData("ab", "1234567890", Sifre, Sifre)]          // çok kısa
    [InlineData("şükrü", "1234567890", Sifre, Sifre)]       // Türkçe karakter
    [InlineData("ornek", "", Sifre, Sifre)]                 // vergi no boş
    [InlineData("ornek", "1234", Sifre, Sifre)]             // 4 hane
    [InlineData("ornek", "123456789012345678901", Sifre, Sifre)] // 21 hane
    [InlineData("ornek", "12345A", Sifre, Sifre)]           // harf
    [InlineData("ornek", "1234567890", "kisa", "kisa")]     // kısa şifre
    [InlineData("ornek", "1234567890", Sifre, "Baska123")]  // şifreler farklı
    public void Kayit_KuralaUymayanBilgi_Reddedilir_HicbirSeyYazilmaz(string ad, string vergiNo, string sifre, string tekrar)
    {
        Assert.Throws<ArgumentException>(() => _kayit.TuccarKayitOl(Bilgi(ad, vergiNo, sifre, tekrar)));

        Assert.Empty(_tuccarlar.TumunuGetir());
        Assert.Single(_kullanicilar.TumunuGetir()); // sadece müdür
    }

    [Fact]
    public void Kayit_BosAdSoyad_Reddedilir()
    {
        Assert.Throws<ArgumentException>(() => _kayit.TuccarKayitOl(Bilgi(adSoyad: "  ")));
    }

    [Fact]
    public void Kayit_AlinmisKullaniciAdi_Reddedilir_TuccarAcilmaz()
    {
        Assert.Throws<InvalidOperationException>(() => Kayit("MUDUR", "5555555"));
        Assert.Empty(_tuccarlar.TumunuGetir());
    }

    [Fact]
    public void Kayit_Vergi20Hane_ve5Hane_Kabul()
    {
        Kayit("bir", "12345");
        Kayit("iki", "12345678901234567890");
        Assert.Equal(2, _tuccarlar.TumunuGetir().Count);
    }

    // ---------- Giriş ve onay ----------

    [Fact]
    public void OnayBekleyen_GirisYapamaz_AnlasilirMesaj()
    {
        Kayit();
        var hata = Assert.Throws<UnauthorizedAccessException>(() => _giris.GirisYap("ornek.tuccar", Sifre));
        Assert.Contains("onay", hata.Message);
    }

    [Fact]
    public void OnayBekleyen_YanlisSifreyle_DurumuSoylenmez()
    {
        Kayit();
        var hata = Assert.Throws<UnauthorizedAccessException>(() => _giris.GirisYap("ornek.tuccar", "yanlis99"));
        Assert.Equal("Kullanıcı adı veya şifre hatalı.", hata.Message);
    }

    [Fact]
    public void Onaylanan_GirisYapar()
    {
        Kullanici k = Kayit();
        _kullaniciServisi.BasvuruyuOnayla(_mudur, k.Id);

        Assert.Equal(k.Id, _giris.GirisYap("ornek.tuccar", Sifre).Id);
    }

    [Fact]
    public void Reddedilen_GirisYapamaz_KayitSilinmez()
    {
        Kullanici k = Kayit();
        _kullaniciServisi.BasvuruyuReddet(_mudur, k.Id);

        var hata = Assert.Throws<UnauthorizedAccessException>(() => _giris.GirisYap("ornek.tuccar", Sifre));
        Assert.Contains("onaylanmadı", hata.Message);
        Assert.Equal(HesapDurumu.Reddedildi, _kullanicilar.IdIleGetir(k.Id)!.Durum);
        // Kullanıcı adı alınmış kalır
        Assert.Throws<InvalidOperationException>(() => Kayit("ornek.tuccar", "999999"));
    }

    [Fact]
    public void OnaylanmisBasvuru_TekrarOnaylanamaz()
    {
        Kullanici k = Kayit();
        _kullaniciServisi.BasvuruyuOnayla(_mudur, k.Id);
        Assert.Throws<InvalidOperationException>(() => _kullaniciServisi.BasvuruyuReddet(_mudur, k.Id));
    }

    [Theory]
    [InlineData(KullaniciRolu.RihtimGozetmeni)]
    [InlineData(KullaniciRolu.SahaGozetmeni)]
    [InlineData(KullaniciRolu.SahaSorumlusu)]
    [InlineData(KullaniciRolu.Maliye)]
    [InlineData(KullaniciRolu.Tuccar)]
    public void MudurDisindakiRoller_HesapIslemiYapamaz(KullaniciRolu rol)
    {
        Kullanici k = Kayit();
        Kullanici calisan = Calisan(rol);

        Assert.Throws<UnauthorizedAccessException>(() => _kullaniciServisi.BasvuruyuOnayla(calisan, k.Id));
        Assert.Throws<UnauthorizedAccessException>(() => _kullaniciServisi.BasvuruyuReddet(calisan, k.Id));
        Assert.Throws<UnauthorizedAccessException>(() => _kullaniciServisi.SifreSifirla(calisan, k.Id));
        Assert.Throws<UnauthorizedAccessException>(() => _kullaniciServisi.AktiflikDegistir(calisan, k.Id, false));
        Assert.Throws<UnauthorizedAccessException>(() => _kullaniciServisi.Ekle(calisan, "Yeni", "yeni.kisi", KullaniciRolu.Maliye, null));
        Assert.Throws<UnauthorizedAccessException>(() => _kullaniciServisi.BekleyenIslemSayisi(calisan));
    }

    // ---------- Müdürün eklediği kullanıcı, geçici şifre ----------

    [Fact]
    public void MudurEkler_GeciciSifreUretilir_IlkGiristeDegistirmeli()
    {
        YeniKullaniciSonucu sonuc = _kullaniciServisi.Ekle(_mudur, " Örnek Maliye ", "Maliye.1", KullaniciRolu.Maliye, null);

        Assert.Equal(GeciciSifre.Uzunluk, sonuc.GeciciSifre.Length);
        Assert.Equal("maliye.1", sonuc.Kullanici.KullaniciAdi);
        Assert.True(sonuc.Kullanici.SifreDegistirmeli);
        Assert.Equal(HesapDurumu.Aktif, sonuc.Kullanici.Durum);

        Kullanici giren = _giris.GirisYap("maliye.1", sonuc.GeciciSifre);
        Assert.True(giren.SifreDegistirmeli);

        _kullaniciServisi.YeniSifreBelirle(giren, "Benim123", "Benim123");
        Assert.False(giren.SifreDegistirmeli);
        Assert.Throws<UnauthorizedAccessException>(() => _giris.GirisYap("maliye.1", sonuc.GeciciSifre));
        Assert.Equal(giren.Id, _giris.GirisYap("maliye.1", "Benim123").Id);
    }

    [Fact]
    public void YeniSifre_GeciciyleAyniOlamaz_IkiKezAyniYazilmali()
    {
        YeniKullaniciSonucu sonuc = _kullaniciServisi.Ekle(_mudur, "Örnek", "ornek.kisi", KullaniciRolu.SahaGozetmeni, null);

        Assert.Throws<ArgumentException>(() =>
            _kullaniciServisi.YeniSifreBelirle(sonuc.Kullanici, sonuc.GeciciSifre, sonuc.GeciciSifre));
        Assert.Throws<ArgumentException>(() => _kullaniciServisi.YeniSifreBelirle(sonuc.Kullanici, "Benim123", "Benim124"));
        Assert.True(sonuc.Kullanici.SifreDegistirmeli);
    }

    [Fact]
    public void YeniSifreBelirle_GerekmiyorsaReddedilir()
    {
        Assert.Throws<InvalidOperationException>(() => _kullaniciServisi.YeniSifreBelirle(_mudur, "Benim123", "Benim123"));
    }

    [Fact]
    public void MudurTuccarEkler_KayitliTuccarZorunlu()
    {
        Assert.Throws<ArgumentException>(() => _kullaniciServisi.Ekle(_mudur, "T", "tuccar.x", KullaniciRolu.Tuccar, null));
        Assert.Throws<ArgumentException>(() => _kullaniciServisi.Ekle(_mudur, "T", "tuccar.x", KullaniciRolu.Tuccar, 42));

        _tuccarlar.Ekle(new Tuccar { AdSoyad = "T" });
        int tuccarId = _tuccarlar.TumunuGetir()[0].Id;
        Assert.Equal(tuccarId, _kullaniciServisi.Ekle(_mudur, "T", "tuccar.x", KullaniciRolu.Tuccar, tuccarId).Kullanici.TuccarId);
    }

    [Fact]
    public void MudurEkler_CalisanaTuccarBaglanmaz_RolSecilmeli_AdTekrarlanmaz()
    {
        _tuccarlar.Ekle(new Tuccar { AdSoyad = "T" });
        Kullanici k = _kullaniciServisi.Ekle(_mudur, "M", "maliye.2", KullaniciRolu.Maliye, 1).Kullanici;
        Assert.Null(k.TuccarId);

        Assert.Throws<ArgumentException>(() => _kullaniciServisi.Ekle(_mudur, "M", "maliye.3", 0, null));
        Assert.Throws<InvalidOperationException>(() => _kullaniciServisi.Ekle(_mudur, "M", "MALIYE.2", KullaniciRolu.Maliye, null));
    }

    [Fact]
    public void GeciciSifre_HerSeferindeFarkli_KarisanKarakterYok()
    {
        var sifreler = Enumerable.Range(0, 50).Select(_ => GeciciSifre.Uret()).ToList();
        Assert.Equal(50, sifreler.Distinct().Count());
        Assert.All(sifreler, s => Assert.DoesNotContain(s, c => "0O1lI".Contains(c)));
    }

    [Fact]
    public void SifreSifirla_EskiSifreGecmez_IlkGiristeDegistirmeli()
    {
        Kullanici k = Kayit();
        _kullaniciServisi.BasvuruyuOnayla(_mudur, k.Id);

        string gecici = _kullaniciServisi.SifreSifirla(_mudur, k.Id);

        Assert.Throws<UnauthorizedAccessException>(() => _giris.GirisYap("ornek.tuccar", Sifre));
        Assert.True(_giris.GirisYap("ornek.tuccar", gecici).SifreDegistirmeli);
    }

    [Fact]
    public void SifreSifirla_KendiHesabinaVeBasvuruyaYapilamaz()
    {
        Kullanici k = Kayit();
        Assert.Throws<InvalidOperationException>(() => _kullaniciServisi.SifreSifirla(_mudur, _mudur.Id));
        Assert.Throws<InvalidOperationException>(() => _kullaniciServisi.SifreSifirla(_mudur, k.Id));
    }

    [Fact]
    public void AktiflikDegistir_PasifGirisYapamaz_TekrarAktifOlur_KendiniPasifYapamaz()
    {
        Kullanici k = Kayit();
        _kullaniciServisi.BasvuruyuOnayla(_mudur, k.Id);

        _kullaniciServisi.AktiflikDegistir(_mudur, k.Id, false);
        Assert.Throws<UnauthorizedAccessException>(() => _giris.GirisYap("ornek.tuccar", Sifre));
        _kullaniciServisi.AktiflikDegistir(_mudur, k.Id, true);
        Assert.Equal(k.Id, _giris.GirisYap("ornek.tuccar", Sifre).Id);

        Assert.Throws<InvalidOperationException>(() => _kullaniciServisi.AktiflikDegistir(_mudur, _mudur.Id, false));
    }

    [Fact]
    public void AktiflikDegistir_OnayBekleyenBasvurudaYapilamaz()
    {
        Kullanici k = Kayit();
        Assert.Throws<InvalidOperationException>(() => _kullaniciServisi.AktiflikDegistir(_mudur, k.Id, true));
        Assert.Equal(HesapDurumu.OnayBekliyor, k.Durum);
    }

    // ---------- Şifremi unuttum ----------

    private Kullanici OnayliTuccar()
    {
        Kullanici k = Kayit();
        _kullaniciServisi.BasvuruyuOnayla(_mudur, k.Id);
        return k;
    }

    [Fact]
    public void SifreTalebi_DogruBilgi_TalepAcilir_BuyukKucukHarfVeBoslukOnemsiz()
    {
        Kullanici k = OnayliTuccar();
        _kayit.SifreTalebiAc(" ORNEK.tuccar ", "12345 67890");
        Assert.NotNull(k.SifreTalebiZamani);
        Assert.Equal(1, _kullaniciServisi.BekleyenIslemSayisi(_mudur));
    }

    [Theory]
    [InlineData("ornek.tuccar", "9999999999")]   // vergi no yanlış
    [InlineData("olmayan.kisi", "1234567890")]   // kullanıcı yok
    [InlineData("mudur", "1234567890")]          // çalışan hesabı (vergi no yok)
    public void SifreTalebi_YanlisBilgi_SessizceBiter_TalepAcilmaz(string ad, string vergiNo)
    {
        Kullanici k = OnayliTuccar();
        _kayit.SifreTalebiAc(ad, vergiNo); // hata vermez: hesabın varlığı belli olmasın
        Assert.Null(k.SifreTalebiZamani);
        Assert.Null(_mudur.SifreTalebiZamani);
    }

    [Fact]
    public void SifreTalebi_OnayBekleyenVePasifHesapIcinAcilmaz()
    {
        Kullanici k = Kayit();
        _kayit.SifreTalebiAc("ornek.tuccar", "1234567890");
        Assert.Null(k.SifreTalebiZamani);

        _kullaniciServisi.BasvuruyuOnayla(_mudur, k.Id);
        _kullaniciServisi.AktiflikDegistir(_mudur, k.Id, false);
        _kayit.SifreTalebiAc("ornek.tuccar", "1234567890");
        Assert.Null(k.SifreTalebiZamani);
    }

    [Fact]
    public void SifreTalebi_AyniAndaTekAcikTalep()
    {
        Kullanici k = OnayliTuccar();
        _kayit.SifreTalebiAc("ornek.tuccar", "1234567890");
        DateTime ilk = k.SifreTalebiZamani!.Value;

        _kayit.SifreTalebiAc("ornek.tuccar", "1234567890");

        Assert.Equal(ilk, k.SifreTalebiZamani);
        Assert.Equal(1, _kullaniciServisi.BekleyenIslemSayisi(_mudur));
    }

    [Fact]
    public void SifreTalebi_BosAlan_Uyarir()
    {
        Assert.Throws<ArgumentException>(() => _kayit.SifreTalebiAc(" ", "1234567890"));
        Assert.Throws<ArgumentException>(() => _kayit.SifreTalebiAc("ornek", ""));
    }

    [Fact]
    public void SifreTalebiOnaylanir_GeciciSifre_TalepKapanir()
    {
        Kullanici k = OnayliTuccar();
        _kayit.SifreTalebiAc("ornek.tuccar", "1234567890");

        string gecici = _kullaniciServisi.SifreTalebiniOnayla(_mudur, k.Id);

        Assert.Null(k.SifreTalebiZamani);
        Assert.True(k.SifreDegistirmeli);
        Assert.Equal(k.Id, _giris.GirisYap("ornek.tuccar", gecici).Id);
        Assert.Equal(0, _kullaniciServisi.BekleyenIslemSayisi(_mudur));
        // Kapanmış talep tekrar onaylanamaz
        Assert.Throws<InvalidOperationException>(() => _kullaniciServisi.SifreTalebiniOnayla(_mudur, k.Id));
    }

    [Fact]
    public void SifreTalebiReddedilir_SifreDegismez()
    {
        Kullanici k = OnayliTuccar();
        _kayit.SifreTalebiAc("ornek.tuccar", "1234567890");

        _kullaniciServisi.SifreTalebiniReddet(_mudur, k.Id);

        Assert.Null(k.SifreTalebiZamani);
        Assert.False(k.SifreDegistirmeli);
        Assert.Equal(k.Id, _giris.GirisYap("ornek.tuccar", Sifre).Id);
    }

    [Fact]
    public void SifreTalebi_KullaniciSifresiniHatirlayipGirerseKapanir()
    {
        Kullanici k = OnayliTuccar();
        _kayit.SifreTalebiAc("ornek.tuccar", "1234567890");

        _giris.GirisYap("ornek.tuccar", Sifre);

        Assert.Null(k.SifreTalebiZamani);
    }

    [Fact]
    public void BekleyenIslemSayisi_BasvuruVeSifreTalepleriToplami()
    {
        OnayliTuccar();
        _kayit.SifreTalebiAc("ornek.tuccar", "1234567890");
        Kayit("ikinci", "2222222");
        Kayit("ucuncu", "3333333");

        Assert.Equal(3, _kullaniciServisi.BekleyenIslemSayisi(_mudur));
    }

    // ---------- Vergi / Kimlik No: tüccar formları ----------

    // Tanım servisi: tüccarlar ve kullanıcılar bu sınıfın depoları, diğerleri boş
    private TanimServisi Tanim(SahteRepository<Acente>? acenteler = null) =>
        new(_tuccarlar, acenteler ?? new SahteRepository<Acente>(), new SahteRepository<Gemi>(),
            new SahteRepository<Arac>(), _kullanicilar, new SahteRepository<OdemeTalebi>());

    [Fact]
    public void TuccarEkle_VergiNoIstegeBagli_DoluysaBenzersiz()
    {
        var tanim = Tanim();

        Assert.Null(tanim.TuccarEkle(_mudur, "Vergisiz", null).VergiKimlikNo);
        Assert.Null(tanim.TuccarEkle(_mudur, "Vergisiz 2", null, "  ").VergiKimlikNo);
        Assert.Equal("12345", tanim.TuccarEkle(_mudur, "A", null, "123 45").VergiKimlikNo);

        Assert.Throws<InvalidOperationException>(() => tanim.TuccarEkle(_mudur, "B", null, "12345"));
        Assert.Throws<ArgumentException>(() => tanim.TuccarEkle(_mudur, "B", null, "12-345"));
    }

    [Fact]
    public void TuccarDuzelt_HataOlursaKayitDegismez()
    {
        var tanim = Tanim();
        Tuccar a = tanim.TuccarEkle(_mudur, "A", "1", "11111");
        Tuccar b = tanim.TuccarEkle(_mudur, "B", "2", "22222");

        Assert.Throws<InvalidOperationException>(() => tanim.TuccarDuzelt(_mudur, b.Id, "B yeni", "3", "11111"));
        Assert.Equal("B", b.AdSoyad);
        Assert.Equal("22222", b.VergiKimlikNo);

        // Kendi numarasıyla kaydetmek serbest
        tanim.TuccarDuzelt(_mudur, a.Id, "A yeni", null, "11111");
        Assert.Equal("A yeni", a.AdSoyad);
        Assert.Null(a.Telefon);
    }

    [Fact]
    public void AcenteDuzelt_Calisir_YetkisizDuzeltemez()
    {
        var acenteler = new SahteRepository<Acente>();
        var tanim = Tanim(acenteler);
        Acente acente = tanim.AcenteEkle(_mudur, "Örnek Acente", null);

        tanim.AcenteDuzelt(_mudur, acente.Id, " Yeni Ad ", " 555 ");
        Assert.Equal("Yeni Ad", acente.Ad);
        Assert.Equal("555", acente.Telefon);

        Assert.Throws<UnauthorizedAccessException>(() => tanim.AcenteDuzelt(Calisan(KullaniciRolu.Maliye), acente.Id, "X", null));
        Assert.Throws<ArgumentException>(() => tanim.AcenteDuzelt(_mudur, acente.Id, " ", null));
    }

    // ---------- Ayarlar listeleri ----------

    [Fact]
    public void YonetimListeleri_SayilarDogru_BekleyenlerEnUstte()
    {
        var ortam = new AracTestOrtami();
        ortam.Tuccarlar.IdIleGetir(1)!.VergiKimlikNo = "1234567890";
        ortam.GunlukArac(3, "ORNEK00000A00001");
        ortam.GunlukArac(3, "ORNEK00000A00002");
        var kayit = new KayitServisi(ortam.Kullanicilar, ortam.Tuccarlar);
        // Tüccar A'nın Vergi / Kimlik No'suyla başvuru: mevcut kayda bağlanır
        Kullanici basvuru = kayit.TuccarKayitOl(Bilgi("a.yeni"));

        var yonetim = new YonetimServisi(ortam.Kullanicilar, ortam.Tuccarlar, ortam.Acenteler, ortam.Araclar,
            ortam.Gemiler, new SahteRepository<Tarife>());

        List<KullaniciSatiri> kullanicilar = yonetim.KullanicilariGetir(ortam.Mudur);
        KullaniciSatiri ilk = kullanicilar[0];
        Assert.Equal(basvuru.Id, ilk.Id);
        Assert.True(ilk.OnayBekliyorMu);
        Assert.Equal("Örnek Tüccar A", ilk.TuccarAdi);
        Assert.Equal(2, ilk.TuccarAracSayisi);
        Assert.Equal(1, ilk.TuccarinDigerHesapSayisi); // ortamdaki TuccarA hesabı

        TuccarSatiri tuccarA = yonetim.TuccarlariGetir(ortam.Mudur).Single(t => t.Id == 1);
        Assert.Equal(2, tuccarA.AracSayisi);
        Assert.Equal(2, tuccarA.HesapSayisi);

        Assert.Contains(yonetim.AcenteleriGetir(ortam.Mudur), a => a.GemiSayisi > 0);
    }

    [Theory]
    [InlineData(KullaniciRolu.Maliye)]
    [InlineData(KullaniciRolu.SahaGozetmeni)]
    [InlineData(KullaniciRolu.Tuccar)]
    public void YonetimListeleri_SadeceMudur(KullaniciRolu rol)
    {
        var yonetim = new YonetimServisi(_kullanicilar, _tuccarlar, new SahteRepository<Acente>(),
            new SahteRepository<Arac>(), new SahteRepository<Gemi>(), new SahteRepository<Tarife>());
        Kullanici k = Calisan(rol);

        Assert.Throws<UnauthorizedAccessException>(() => yonetim.KullanicilariGetir(k));
        Assert.Throws<UnauthorizedAccessException>(() => yonetim.TuccarlariGetir(k));
        Assert.Throws<UnauthorizedAccessException>(() => yonetim.AcenteleriGetir(k));
        Assert.Throws<UnauthorizedAccessException>(() => yonetim.TarifeleriGetir(k));
    }

    [Fact]
    public void Tarifeler_TureVeAgirligaGoreSirali()
    {
        var tarifeler = new SahteRepository<Tarife>();
        tarifeler.Ekle(new Tarife { UcretTuru = UcretTuru.Garaj, MinAgirlikTon = 3, BirimFiyatUsd = 2 });
        tarifeler.Ekle(new Tarife { UcretTuru = UcretTuru.Bosaltma, MinAgirlikTon = 0, BirimFiyatUsd = 1 });
        tarifeler.Ekle(new Tarife { UcretTuru = UcretTuru.Garaj, MinAgirlikTon = 0, BirimFiyatUsd = 3 });
        var yonetim = new YonetimServisi(_kullanicilar, _tuccarlar, new SahteRepository<Acente>(),
            new SahteRepository<Arac>(), new SahteRepository<Gemi>(), tarifeler);

        Assert.Equal([1m, 3m, 2m], yonetim.TarifeleriGetir(_mudur).Select(t => t.BirimFiyatUsd));
    }
}
