using Marsa.IsMantigi.Servisler;
using Marsa.IsMantigi.YapayZeka;
using Marsa.VeriErisim.Sabitler;
using Marsa.VeriErisim.Varliklar;

namespace Marsa.Testler;

/// <summary>
/// Yapay zekâ asistanı: yetki, tüccarın sadece kendi verisini görmesi, senaryoların ücret kurallarıyla
/// program tarafından hesaplanması, müdür listeleri ve rapor yorumu. Sahte istemci kullanılır (ağ yok).
/// </summary>
public class AsistanTestleri
{
    private const string SasiA1 = "ORNEK00000A00001";
    private const string SasiA2 = "ORNEK00000A00002";
    private const string SasiB1 = "ORNEK00000B00001";

    private readonly AracTestOrtami _ortam = new();
    private readonly SahteYapayZekaIstemcisi _yz = new();
    private readonly AsistanServisi _servis;

    public AsistanTestleri()
    {
        _servis = new AsistanServisi(_yz, _ortam.Servis, _ortam.TalepServisi, _ortam.UcretServisi, _ortam.GemiServisi,
            _ortam.TahsilatServisi, new RaporServisi(_ortam.TahsilatServisi), _ortam.AyarServisi);
    }

    private static List<SohbetMesaji> Soru(string metin) => [new SohbetMesaji(true, metin)];

    // Tüccar B'nin aracı: verilen gün kadar önce girmiş (yarım gün eklenir, gün sayısı kaymasın)
    private Arac TuccarBAraci(int gun)
    {
        AracSatiri satir = _ortam.Servis.Kaydet(_ortam.Mudur,
            AracTestOrtami.Bilgi(SasiB1, tuccarId: 2, giris: DateTime.Now.AddDays(-(gun - 0.5))));
        return _ortam.Araclar.IdIleGetir(satir.Id)!;
    }

    // ---------- Yetki ----------

    [Fact]
    public async Task Yetki_SadeceTuccarVeMudurSorabilir()
    {
        foreach (Kullanici k in new[] { _ortam.Maliye, _ortam.SahaSorumlusu, _ortam.SahaGozetmeni, _ortam.RihtimGozetmeni })
        {
            await Assert.ThrowsAsync<UnauthorizedAccessException>(() => _servis.SorAsync(k, Soru("Merhaba")));
        }
        Assert.Equal(0, _yz.CagriSayisi);

        Assert.Equal("Sahte cevap", await _servis.SorAsync(_ortam.TuccarA, Soru("Merhaba")));
        Assert.Equal("Sahte cevap", await _servis.SorAsync(_ortam.Mudur, Soru("Merhaba")));
    }

    [Fact]
    public async Task Yetki_RaporYorumuSadeceMudur()
    {
        DateTime bugun = DateTime.Today;
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => _servis.RaporuYorumlaAsync(_ortam.Maliye, bugun, bugun));
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => _servis.RaporuYorumlaAsync(_ortam.TuccarA, bugun, bugun));

        Assert.Equal("Sahte cevap", await _servis.RaporuYorumlaAsync(_ortam.Mudur, bugun, bugun));
    }

    [Fact]
    public void Yetki_TuccarMudurListesiniAlamaz()
    {
        Assert.Throws<UnauthorizedAccessException>(() => _servis.MudurOzetiGetir(_ortam.TuccarA));
    }

    [Fact]
    public async Task Soru_BosVeyaSonMesajKullanicininDegilseHata()
    {
        await Assert.ThrowsAsync<ArgumentException>(() => _servis.SorAsync(_ortam.TuccarA, []));
        await Assert.ThrowsAsync<ArgumentException>(() => _servis.SorAsync(_ortam.TuccarA, Soru("   ")));
        await Assert.ThrowsAsync<ArgumentException>(() => _servis.SorAsync(_ortam.TuccarA,
            [new SohbetMesaji(true, "Soru"), new SohbetMesaji(false, "Cevap")]));
    }

    [Fact]
    public async Task Soru_GecmisKirpilirVeKullaniciMesajiylaBaslar()
    {
        var gecmis = new List<SohbetMesaji>();
        for (int i = 0; i < 15; i++)
        {
            gecmis.Add(new SohbetMesaji(true, $"Soru {i}"));
            gecmis.Add(new SohbetMesaji(false, $"Cevap {i}"));
        }
        gecmis.Add(new SohbetMesaji(true, "Son soru"));

        await _servis.SorAsync(_ortam.TuccarA, gecmis);

        Assert.True(_yz.SonMesajlar.Count <= AsistanServisi.EnFazlaMesaj);
        Assert.True(_yz.SonMesajlar[0].KullaniciMi);
        Assert.Equal("Son soru", _yz.SonMesajlar[^1].Metin);
    }

    [Fact]
    public async Task YapayZekaHatasi_OlduguGibiIletilir()
    {
        _yz.Hata = "Ollama çalışmıyor.";

        var hata = await Assert.ThrowsAsync<YapayZekaHatasi>(() => _servis.SorAsync(_ortam.TuccarA, Soru("Borcum?")));

        Assert.Equal("Ollama çalışmıyor.", hata.Message);
    }

    [Fact]
    public void IstemciAdi_PanelIcinVerilir()
    {
        Assert.Equal("Sahte yapay zekâ", _servis.IstemciAdi);
    }

    // ---------- Tüccar ----------

    [Fact]
    public async Task Tuccar_SadeceKendiAraclariYapayZekayaGider()
    {
        _ortam.GunlukArac(15, SasiA1);
        TuccarBAraci(20);

        await _servis.SorAsync(_ortam.TuccarA, Soru("Araçlarım ne durumda?"));

        Assert.Contains(SasiA1, _yz.SonTalimat);
        Assert.DoesNotContain(SasiB1, _yz.SonTalimat);
        Assert.DoesNotContain("Örnek Tüccar B", _yz.SonTalimat);
        Assert.Contains("TÜCCAR", _yz.SonTalimat);
    }

    [Fact]
    public void Tuccar_SenaryolarProgramTarafindanUcretKurallariylaHesaplanir()
    {
        // 1,5 ton, mekanizmayla: 75 + 42,7 + ardiye (gün - 5) x 2,76
        Arac arac = _ortam.GunlukArac(15, SasiA1);

        List<AracSenaryosu> senaryolar = _servis.SenaryolariGetir(_ortam.TuccarA, arac.Id);

        Assert.Equal(4, senaryolar.Count);
        Assert.Equal([15, 16, 18, 22], senaryolar.Select(s => s.Gun));
        Assert.Equal([145.3m, 148.06m, 153.58m, 164.62m], senaryolar.Select(s => s.ToplamUsd));
        Assert.Equal([145.3m, 148.06m, 153.58m, 164.62m], senaryolar.Select(s => s.KalanUsd));
        Assert.All(senaryolar, s => Assert.False(s.AzamiSureGecerMi));

        // Aynı hesap OdemeTalebiServisi ile (ödeme talebinde kullanılan yol)
        decimal yarin = _ortam.TalepServisi.AracBorcuHesapla(arac.Id, DateTime.Now.AddDays(1)).Kalan;
        Assert.Equal(yarin, senaryolar[1].KalanUsd);
    }

    [Fact]
    public async Task Tuccar_SenaryoTutarlariYapayZekayaHazirGider()
    {
        _ortam.GunlukArac(15, SasiA1);

        await _servis.SorAsync(_ortam.TuccarA, Soru("Yarın alırsam ne kadar öderim?"));

        Assert.Contains(AsistanServisi.Para(145.3m), _yz.SonTalimat);
        Assert.Contains(AsistanServisi.Para(148.06m), _yz.SonTalimat);
        Assert.Contains(AsistanServisi.Para(153.58m), _yz.SonTalimat);
        Assert.Contains(AsistanServisi.Para(164.62m), _yz.SonTalimat);
        Assert.Contains("KENDİN HESAP YAPMA", _yz.SonTalimat);
    }

    [Fact]
    public void Tuccar_OdemedenSonraKalanSadeceFarktir()
    {
        Arac arac = _ortam.GunlukArac(15, SasiA1);
        _ortam.Ode(_ortam.TalepCikar(arac));

        List<AracSenaryosu> senaryolar = _servis.SenaryolariGetir(_ortam.TuccarA, arac.Id);

        Assert.Equal(0m, senaryolar[0].KalanUsd);
        Assert.Equal(148.06m - 145.3m, senaryolar[1].KalanUsd);
    }

    [Fact]
    public void Tuccar_AzamiSureyiGececekSenaryoIsaretlenir()
    {
        Arac arac = _ortam.GunlukArac(177, SasiA1);

        List<AracSenaryosu> senaryolar = _servis.SenaryolariGetir(_ortam.TuccarA, arac.Id);

        // 177, 178, 180 gün: geçmez; 184 gün: geçer
        Assert.Equal([false, false, false, true], senaryolar.Select(s => s.AzamiSureGecerMi));
    }

    [Fact]
    public void Tuccar_BaskasininAracininSenaryosunuGoremez()
    {
        Arac aracB = TuccarBAraci(10);

        Assert.Throws<UnauthorizedAccessException>(() => _servis.SenaryolariGetir(_ortam.TuccarA, aracB.Id));
    }

    [Fact]
    public void Tuccar_UcretKurallariAyarlardanGelir()
    {
        _ortam.GunlukArac(15, SasiA1);

        string veri = _servis.VeriMetni(_ortam.TuccarA);

        Assert.Contains("10 gün içinde çıkarsa alınmaz", veri);
        Assert.Contains("6. günden itibaren", veri);
        Assert.Contains("Azami saha süresi 180 gündür", veri);
        Assert.Contains("kalan gün: 165", veri);
    }

    // ---------- Müdür ----------

    [Fact]
    public void Mudur_AzamiSureyeYaklasanVeDolanAraclar()
    {
        _ortam.GunlukArac(170, SasiA1);    // 10 gün kaldı: listede
        _ortam.GunlukArac(100, SasiA2);    // 80 gün kaldı: listede değil
        TuccarBAraci(185);                 // süresi doldu: listede, en üstte

        MudurOzeti ozet = _servis.MudurOzetiGetir(_ortam.Mudur);

        Assert.Equal(15, ozet.UyariGunu);
        Assert.Equal([SasiB1, SasiA1], ozet.Araclar.Select(a => a.SasiNo));
        Assert.True(ozet.Araclar[0].SuresiDolduMu);
        Assert.Equal(10, ozet.Araclar[1].KalanGun);
        Assert.Equal("Örnek Tüccar A", ozet.Araclar[1].TuccarAdi);
    }

    [Fact]
    public void Mudur_UyariGunuAyarTablosundanOkunur()
    {
        _ortam.GunlukArac(170, SasiA1);
        _ortam.Ayarlar.TumunuGetir().Single(a => a.Anahtar == AyarAnahtarlari.AsistanUyariGunu).Deger = 5;

        MudurOzeti ozet = _servis.MudurOzetiGetir(_ortam.Mudur);

        Assert.Equal(5, ozet.UyariGunu);
        Assert.Empty(ozet.Araclar);
    }

    [Fact]
    public void Mudur_GecikmedekiGemiVeGunlukArtisi()
    {
        DateTime simdi = DateTime.Now;
        // 1000 ton (günlük 60 USD), boşaltma 6,5 gün önce bitti: 3 saat mühletten sonra 7 gecikme günü → x3
        _ortam.Gemiler.Ekle(new Gemi
        {
            Id = 3, Ad = "ÖRNEK-3", SeferNo = "S-3", BosAgirlikTon = 1000, RihtimId = 2, AcenteId = 1,
            YanasmaZamani = simdi.AddDays(-10.5), BosaltmaBitisZamani = simdi.AddDays(-6.5)
        });
        // Mühlet içindeki gemi (1 saat önce bitti): gecikme yok, listede değil
        _ortam.Gemiler.Ekle(new Gemi
        {
            Id = 4, Ad = "ÖRNEK-4", SeferNo = "S-4", BosAgirlikTon = 1000, RihtimId = 1, AcenteId = 1,
            YanasmaZamani = simdi.AddDays(-3), BosaltmaBitisZamani = simdi.AddHours(-1)
        });

        MudurOzeti ozet = _servis.MudurOzetiGetir(_ortam.Mudur);

        GemiGecikmeSatiri gemi = Assert.Single(ozet.Gemiler);
        Assert.Equal("ÖRNEK-3", gemi.GemiAdi);
        Assert.Equal(7, gemi.GecikmeGunu);
        Assert.Equal(3m, gemi.Carpan);
        Assert.Equal(180m, gemi.GunlukArtisUsd);    // yarın 8. gecikme günü: 60 x 3
        Assert.Equal(gemi.ToplamUsd, gemi.KalanUsd);
    }

    [Fact]
    public void Mudur_DundenKalanTaleplerVeOdenmemisTuccarlar()
    {
        OdemeTalebi dunku = _ortam.TalepCikar(_ortam.GunlukArac(15, SasiA1));
        dunku.DuzenlemeTarihi = DateTime.Now.AddDays(-1);
        OdemeTalebi bugunku = _ortam.TalepCikar(_ortam.GunlukArac(3, SasiA2));
        _ortam.Ode(_ortam.TalepServisi.AracIcinOlustur(_ortam.SahaSorumlusu, TuccarBAraci(5).SasiNo));    // ödendi

        MudurOzeti ozet = _servis.MudurOzetiGetir(_ortam.Mudur);

        Assert.Equal(dunku.TalepNo, Assert.Single(ozet.DundenKalanTalepler).TalepNo);

        TuccarBorcSatiri tuccar = Assert.Single(ozet.Tuccarlar);
        Assert.Equal("Örnek Tüccar A", tuccar.TuccarAdi);
        Assert.Equal(2, tuccar.TalepSayisi);
        Assert.Equal(dunku.ToplamUsd + bugunku.ToplamUsd, tuccar.ToplamUsd);
        Assert.Equal(1, tuccar.SuresiDolanTalep);
    }

    [Fact]
    public async Task Mudur_ListelerYapayZekayaGider()
    {
        _ortam.GunlukArac(170, SasiA1);

        await _servis.SorAsync(_ortam.Mudur, Soru("Dikkat gerektirenler neler?"));

        Assert.Contains("MÜDÜR", _yz.SonTalimat);
        Assert.Contains(SasiA1, _yz.SonTalimat);
        Assert.Contains("kalan 10 gün", _yz.SonTalimat);
        Assert.Contains("GECİKMEDEKİ GEMİLER (0)", _yz.SonTalimat);
    }

    [Fact]
    public async Task Mudur_BosListeAcikcaYokYazar_TalimatSoruyuTekrarlamaDer()
    {
        // Hiç araç yok: dört listenin dördü de boş
        await _servis.SorAsync(_ortam.Mudur, Soru("Dikkat gerektirenler neler?"));

        string veri = _yz.SonTalimat[_yz.SonTalimat.IndexOf("VERİ:", StringComparison.Ordinal)..];
        int yokSayisi = veri.Split(AsistanServisi.BosListeYazisi).Length - 1;
        Assert.Equal(4, yokSayisi);
        Assert.Contains("soruyu veya liste başlığını tekrar etme", _yz.SonTalimat);
        Assert.Contains(AsistanServisi.BosListeYazisi, _servis.MudurListeMetni(_ortam.Mudur));
    }

    // ---------- Rapor yorumu ----------

    [Fact]
    public async Task Rapor_ProgramSayilariVeOncekiDonemGider()
    {
        Makbuz makbuz = _ortam.Ode(_ortam.TalepCikar(_ortam.GunlukArac(15, SasiA1)));    // 145,3 USD bugün
        DateTime bugun = DateTime.Today;

        await _servis.RaporuYorumlaAsync(_ortam.Mudur, bugun.AddDays(-6), bugun);

        Assert.Contains("(7 gün)", _yz.SonTalimat);
        Assert.Contains("Toplam tahsilat: " + AsistanServisi.Para(makbuz.TutarUsd), _yz.SonTalimat);
        Assert.Contains("Araç tahsilatı: " + AsistanServisi.Para(145.3m) + " (%100,0)", _yz.SonTalimat);
        Assert.Contains("Makbuz sayısı: 1", _yz.SonTalimat);
        Assert.Contains("Tahsilat olmayan gün sayısı: 6", _yz.SonTalimat);
        Assert.Contains("Önceki dönem", _yz.SonTalimat);
        Assert.Contains("yeni sayı üretme", _yz.SonTalimat);
    }
}
