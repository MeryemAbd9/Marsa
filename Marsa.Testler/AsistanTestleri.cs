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

        Assert.Equal("Sahte cevap", (await _servis.RaporuYorumlaAsync(_ortam.Mudur, bugun, bugun)).Yorum);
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

    // ---------- Hazır sorular: liste ve toplam programdan ----------

    // A1: 15 gündür sahada (145,30 USD). A2: ödenip çıkmış araç (sahada değil).
    private void SahadaVeCikmisAracHazirla()
    {
        _ortam.GunlukArac(15, SasiA1);
        Arac cikan = _ortam.GunlukArac(3, SasiA2);
        _ortam.Ode(_ortam.TalepCikar(cikan));
        _ortam.CikisYap(cikan);
    }

    [Fact]
    public void Hazir_Borcum_SadeceSahadakiAraclarVeProgramToplami()
    {
        SahadaVeCikmisAracHazirla();

        AsistanIstegi istek = _servis.Hazirla(_ortam.TuccarA, Soru("Borcum ne kadar?"), HazirSoru.Borcum);

        Assert.NotNull(istek.ProgramMetni);
        Assert.Contains(SasiA1, istek.ProgramMetni);
        Assert.DoesNotContain(SasiA2, istek.ProgramMetni);
        Assert.Contains("Toplam: " + AsistanServisi.Para(145.3m), istek.ProgramMetni);
        Assert.Contains("(1)", istek.ProgramMetni);
    }

    [Fact]
    public void Hazir_YapayZekayaSadeceKisaOzetGider()
    {
        SahadaVeCikmisAracHazirla();

        AsistanIstegi istek = _servis.Hazirla(_ortam.TuccarA, Soru("Borcum ne kadar?"), HazirSoru.Borcum);

        // Şasi numarası, tutar ve sahada olmayan araç yapay zekâya gitmez; notlarda hiç sayı yok
        Assert.DoesNotContain(SasiA1, istek.Talimat);
        Assert.DoesNotContain(SasiA2, istek.Talimat);
        Assert.DoesNotContain("USD", istek.Talimat);
        string notlar = istek.Talimat[istek.Talimat.IndexOf("NOTLAR:", StringComparison.Ordinal)..];
        Assert.DoesNotContain(notlar, char.IsDigit);
        Assert.Contains("Ardiyesi işleyen aracınız var", notlar);
        Assert.Contains("en fazla 2 kısa", istek.Talimat);
        // Soru yapay zekâya gitmez (küçük model soruyu kendisi cevaplamaya çalışıyor)
        Assert.DoesNotContain("Borcum", Assert.Single(istek.Mesajlar).Metin);
        Assert.Equal(AsistanServisi.KisaYorumParcasi, istek.EnFazlaParca);
        Assert.Single(istek.Mesajlar);
        Assert.True(istek.Talimat.Length < 1500, $"Talimat {istek.Talimat.Length} karakter.");
    }

    [Fact]
    public void Hazir_YarinVeUcGunSonra_ToplamVeFarkProgramdan()
    {
        _ortam.GunlukArac(15, SasiA1);

        string yarin = _servis.Hazirla(_ortam.TuccarA, Soru("Yarın?"), HazirSoru.YarinAlirsam).ProgramMetni!;
        string ucGun = _servis.Hazirla(_ortam.TuccarA, Soru("3 gün?"), HazirSoru.UcGunSonra).ProgramMetni!;

        Assert.Contains($"16. gün: {AsistanServisi.Para(148.06m)}", yarin);
        Assert.Contains($"fark +{AsistanServisi.Para(2.76m)}", yarin);
        Assert.Contains($"18. gün: {AsistanServisi.Para(153.58m)}", ucGun);
        Assert.Contains($"bugün {AsistanServisi.Para(145.3m)}", ucGun);
    }

    [Fact]
    public void Hazir_AzamiSureyeKalan_ProgramHesaplar()
    {
        _ortam.GunlukArac(15, SasiA1);

        string metin = _servis.Hazirla(_ortam.TuccarA, Soru("180 gün?"), HazirSoru.AzamiSureyeKalan).ProgramMetni!;

        Assert.Contains($"{SasiA1} (Otomobil): 15. gün, 165 gün kaldı", metin);
    }

    [Fact]
    public void Hazir_AracYoksaAcikcaYazar()
    {
        string metin = _servis.Hazirla(_ortam.TuccarA, Soru("Borcum?"), HazirSoru.Borcum).ProgramMetni!;

        Assert.Contains("Sahada aracınız yok", metin);
    }

    [Fact]
    public void Hazir_KalemlerAyarlardanGelir()
    {
        string metin = _servis.Hazirla(_ortam.TuccarA, Soru("Kalemler?"), HazirSoru.KalemlerNeDemek).ProgramMetni!;

        Assert.Contains("10 gün içinde çıkarsa alınmaz", metin);
        Assert.Contains("Azami saha süresi 180 gündür", metin);
    }

    [Fact]
    public void Hazir_MudurDikkatGerektirenler_ListeProgramdan()
    {
        _ortam.GunlukArac(170, SasiA1);

        AsistanIstegi istek = _servis.Hazirla(_ortam.Mudur, Soru("Dikkat?"), HazirSoru.DikkatGerektirenler);

        Assert.Contains($"{SasiA1} — Örnek Tüccar A, 170. gün, 10 gün kaldı", istek.ProgramMetni);
        Assert.Contains("Gecikmedeki gemiler (0):" + Environment.NewLine + "• Yok", istek.ProgramMetni);
        Assert.DoesNotContain(SasiA1, istek.Talimat);
        Assert.Contains("dolmak üzere olan araç var", istek.Talimat);
        Assert.Contains("Gecikmedeki gemi yok.", istek.Talimat);
        Assert.Contains("liman müdürü", istek.Talimat);
    }

    [Theory]
    [InlineData("Ardiyesi işleyen aracınızı erken almanız iyi olur.", false)]
    [InlineData("Araçlarınızın borcu toplamda 15 TL'dir.", true)]
    [InlineData("3 gün sonra ödeyeceğiniz ücret 2 lira olacak.", true)]
    [InlineData("Toplam 1.074,60 USD ödersiniz.", true)]
    public void Hazir_YapayZekaTutarYazarsaUyariCikar(string cevap, bool uyariVar)
    {
        _ortam.GunlukArac(15, SasiA1);
        AsistanIstegi istek = _servis.Hazirla(_ortam.TuccarA, Soru("Borcum?"), HazirSoru.Borcum);

        Assert.Equal(uyariVar, AsistanServisi.TutarUyarisi(istek, cevap) != null);
    }

    [Fact]
    public void Hazir_MudurOdenmemisTuccarlar_ToplamProgramdan()
    {
        OdemeTalebi talep = _ortam.TalepCikar(_ortam.GunlukArac(15, SasiA1));

        string metin = _servis.Hazirla(_ortam.Mudur, Soru("Tüccarlar?"), HazirSoru.OdenmemisTuccarlar).ProgramMetni!;

        Assert.Contains("Örnek Tüccar A — 1 talep, " + AsistanServisi.Para(talep.ToplamUsd), metin);
        Assert.Contains("Toplam: " + AsistanServisi.Para(talep.ToplamUsd), metin);
    }

    [Fact]
    public void Hazir_BaskaRolunSorusuKabulEdilmez()
    {
        Assert.Throws<ArgumentException>(() => _servis.Hazirla(_ortam.TuccarA, Soru("?"), HazirSoru.DikkatGerektirenler));
        Assert.Throws<ArgumentException>(() => _servis.Hazirla(_ortam.Mudur, Soru("?"), HazirSoru.Borcum));
    }

    [Fact]
    public async Task Hazir_YapayZekaYorumuAkistanGelir()
    {
        _ortam.GunlukArac(15, SasiA1);
        _yz.Cevap = "Aracınızın ardiyesi işliyor, erken almanız iyi olur.";

        string cevap = await _servis.SorAsync(_ortam.TuccarA, Soru("Borcum?"), HazirSoru.Borcum);

        Assert.Equal(_yz.Cevap, cevap);
        Assert.Equal(AsistanServisi.KisaYorumParcasi, _yz.SonEnFazlaParca);
    }

    // ---------- Serbest sorular: sadece gereken veri ----------

    [Fact]
    public void Serbest_SahadaOlmayanAraclarGitmez_ProgramListesiGosterilir()
    {
        SahadaVeCikmisAracHazirla();

        AsistanIstegi istek = _servis.Hazirla(_ortam.TuccarA, Soru("Borcum ne kadar?"));

        Assert.Contains(SasiA1, istek.Talimat);
        Assert.DoesNotContain(SasiA2, istek.Talimat);
        Assert.Contains("Toplam: " + AsistanServisi.Para(145.3m), istek.ProgramMetni);
        Assert.Equal(AsistanServisi.SerbestCevapParcasi, istek.EnFazlaParca);
    }

    [Fact]
    public void Serbest_CikanAraclarSadeceSorulursaGider()
    {
        SahadaVeCikmisAracHazirla();

        AsistanIstegi istek = _servis.Hazirla(_ortam.TuccarA, Soru("Çıkan araçlarım hangileri?"));

        Assert.Contains(SasiA2, istek.Talimat);
        Assert.Contains("SAHADA OLMAYAN", istek.Talimat);
    }

    [Fact]
    public void Serbest_KurallarVeSenaryolarSadeceSorulursaGider()
    {
        _ortam.GunlukArac(15, SasiA1);

        string borc = _servis.Hazirla(_ortam.TuccarA, Soru("Borcum ne kadar?")).Talimat;
        string ardiye = _servis.Hazirla(_ortam.TuccarA, Soru("Ardiye ne demek?")).Talimat;

        Assert.DoesNotContain("ÜCRET KALEMLERİNİN ANLAMI", borc);
        Assert.DoesNotContain("senaryolar", borc);
        Assert.Contains("ÜCRET KALEMLERİNİN ANLAMI", ardiye);
    }

    [Fact]
    public void Serbest_TutarSorulmadiysaProgramListesiYok()
    {
        _ortam.GunlukArac(15, SasiA1);

        Assert.Null(_servis.Hazirla(_ortam.TuccarA, Soru("Merhaba")).ProgramMetni);
        Assert.Null(_servis.Hazirla(_ortam.Mudur, Soru("Merhaba")).ProgramMetni);
    }

    [Fact]
    public void Serbest_YarinSorulursaYarinListesiGosterilir()
    {
        _ortam.GunlukArac(15, SasiA1);

        AsistanIstegi istek = _servis.Hazirla(_ortam.TuccarA, Soru("Yarın alırsam kaç para öderim?"));

        Assert.Contains("yarın", istek.ProgramMetni);
        Assert.Contains(AsistanServisi.Para(148.06m), istek.ProgramMetni);
    }

    // ---------- Tutar kontrolü ----------

    [Theory]
    [InlineData("Borcunuz 145,30 USD.", false)]
    [InlineData("Borcunuz 145.30 USD.", false)]
    [InlineData("Toplam borcunuz 1.467,70 USD.", true)]
    [InlineData("Yaklaşık 250 USD ödersiniz.", true)]
    [InlineData("29.12.2026 tarihinde 3 aracınız 15. gününde.", false)]
    [InlineData("Ödemeyi bugün yaparsanız sorun olmaz.", false)]
    public void TutarUyarisi_ProgramdaOlmayanTutarYakalanir(string cevap, bool uyariVar)
    {
        _ortam.GunlukArac(15, SasiA1);
        AsistanIstegi istek = _servis.Hazirla(_ortam.TuccarA, Soru("Borcum ne kadar?"));

        Assert.Equal(uyariVar, AsistanServisi.TutarUyarisi(istek, cevap) != null);
    }

    [Fact]
    public void Tutarlar_TurkceVeNoktaliBicimleriOkunur()
    {
        HashSet<decimal> tutarlar = AsistanServisi.Tutarlar("1.467,70 USD, 145,3 USD, 12.300,00, 75 dolar, 172. gün, 29.12.2026");

        Assert.Equal(new HashSet<decimal> { 1467.70m, 145.3m, 12300m, 75m }, tutarlar);
    }

    // ---------- Isınma ----------

    [Fact]
    public async Task Isinma_SadeceTuccarVeMudur_HataVermez()
    {
        Assert.True(await _servis.IsitAsync(_ortam.TuccarA));
        Assert.False(await _servis.IsitAsync(_ortam.Maliye));
        Assert.Equal(1, _yz.IsitmaSayisi);

        _yz.Hata = "Ollama çalışmıyor.";
        Assert.False(await _servis.IsitAsync(_ortam.Mudur));
    }

    // ---------- Rapor yorumu ----------

    [Fact]
    public async Task Rapor_OzetiProgramHesaplar()
    {
        Makbuz makbuz = _ortam.Ode(_ortam.TalepCikar(_ortam.GunlukArac(15, SasiA1)));    // 145,3 USD bugün
        DateTime bugun = DateTime.Today;

        RaporYorumu sonuc = await _servis.RaporuYorumlaAsync(_ortam.Mudur, bugun.AddDays(-6), bugun);

        string ozet = sonuc.ProgramOzeti;
        Assert.Contains("(7 gün)", ozet);
        Assert.Contains("Toplam tahsilat: " + AsistanServisi.Para(makbuz.TutarUsd) + " (1 makbuz)", ozet);
        Assert.Contains("Gemi (rıhtım) payı: " + AsistanServisi.Para(0) + " (%0,0)", ozet);
        Assert.Contains("Araç payı: " + AsistanServisi.Para(145.3m) + " (%100,0)", ozet);
        Assert.Contains("Günlük ortalama: " + AsistanServisi.Para(20.76m), ozet);    // 145,3 / 7
        Assert.Contains("Tahsilat olan gün: 1 / 7", ozet);
        Assert.Contains($"En yüksek gün: {bugun:dd.MM.yyyy}, " + AsistanServisi.Para(145.3m), ozet);
        Assert.Contains("fark +" + AsistanServisi.Para(145.3m), ozet);
        Assert.Equal("Sahte cevap", sonuc.Yorum);
        Assert.Null(sonuc.Uyari);
    }

    [Fact]
    public void Rapor_YapayZekayaSayiGitmez_SadeceNotlar()
    {
        _ortam.Ode(_ortam.TalepCikar(_ortam.GunlukArac(15, SasiA1)));
        DateTime bugun = DateTime.Today;

        AsistanIstegi istek = _servis.RaporYorumIstegi(_ortam.Mudur, bugun.AddDays(-6), bugun);

        // Notlarda hiç rakam yok (tutar, yüzde, tarih, gün sayısı); talimatta sadece "en fazla 2 cümle" var
        string notlar = istek.Talimat[istek.Talimat.IndexOf("NOTLAR:", StringComparison.Ordinal)..];
        Assert.DoesNotContain(notlar, char.IsDigit);
        Assert.DoesNotContain("USD", istek.Talimat);
        Assert.DoesNotContain("%", istek.Talimat);
        Assert.Equal("Notları 1-2 cümleyle yaz.", Assert.Single(istek.Mesajlar).Metin);    // sabit mesaj, veri yok
        Assert.Contains("Bu aralıkta sadece araç ücreti tahsil edilmiş.", istek.Talimat);
        Assert.Contains("günlerin çoğunda tahsilat yok", istek.Talimat);
        Assert.Contains("Önceki dönemde tahsilat yoktu.", istek.Talimat);
        Assert.Equal(AsistanServisi.KisaYorumParcasi, istek.EnFazlaParca);
        Assert.Empty(istek.BilinenTutarlar);
    }

    [Fact]
    public void Rapor_TahsilatYoksaNotuBunuSoyler()
    {
        DateTime bugun = DateTime.Today;

        AsistanIstegi istek = _servis.RaporYorumIstegi(_ortam.Mudur, bugun, bugun);

        Assert.Contains("Bu aralıkta hiç tahsilat yapılmamış.", istek.Talimat);
        Assert.Contains("En yüksek gün: tahsilat yok", istek.ProgramMetni);
    }

    [Theory]
    [InlineData("Tahsilat %336,3 arttı.", true)]
    [InlineData("Diğer günlerde araç tahsilatı 0,00 USD.", true)]
    [InlineData("Tahsilat araç ücretlerinden geliyor; gemi tahsilatını takip etmenizi öneririz.", false)]
    public async Task Rapor_YapayZekaSayiYazarsaUyariCikar(string cevap, bool uyariVar)
    {
        _yz.Cevap = cevap;
        DateTime bugun = DateTime.Today;

        RaporYorumu sonuc = await _servis.RaporuYorumlaAsync(_ortam.Mudur, bugun.AddDays(-6), bugun);

        Assert.Equal(uyariVar, sonuc.Uyari == AsistanServisi.TutarUyariMetni);
        Assert.Equal(uyariVar, sonuc.Uyari != null);
    }

    // ---------- Süresi dolmuş talep ----------

    [Fact]
    public void Talep_SuresiDolduysaSuresiDolmusYazar_NotIptalDer()
    {
        OdemeTalebi dunku = _ortam.TalepCikar(_ortam.GunlukArac(15, SasiA1));
        dunku.DuzenlemeTarihi = DateTime.Now.AddDays(-1);

        AsistanIstegi istek = _servis.Hazirla(_ortam.TuccarA, Soru("Borcum?"), HazirSoru.Borcum);

        Assert.Contains($"(süresi dolmuş talep {dunku.TalepNo}, iptal edilip yenisi çıkarılmalı)", istek.ProgramMetni);
        Assert.DoesNotContain("bekleyen talep", istek.ProgramMetni);
        Assert.Contains("talebinizin süresi doldu", istek.Talimat);
        Assert.Contains("iptal edilip yenisi çıkarılmalı", istek.Talimat);
        Assert.DoesNotContain("geçerli bekleyen ödeme talebiniz var", istek.Talimat);

        // Serbest soruda yapay zekâya giden veride de aynı
        _servis.Hazirla(_ortam.TuccarA, Soru("Borcum ne kadar?"));
        Assert.Contains($"süresi dolmuş talep {dunku.TalepNo}", _servis.VeriMetni(_ortam.TuccarA));
        Assert.DoesNotContain($"bekleyen talep {dunku.TalepNo}", _servis.VeriMetni(_ortam.TuccarA));
    }

    [Fact]
    public void Talep_BugunCikarildiysaBekleyenYazar()
    {
        OdemeTalebi talep = _ortam.TalepCikar(_ortam.GunlukArac(15, SasiA1));

        AsistanIstegi istek = _servis.Hazirla(_ortam.TuccarA, Soru("Borcum?"), HazirSoru.Borcum);

        Assert.Contains($"(bekleyen talep {talep.TalepNo})", istek.ProgramMetni);
        Assert.Contains("geçerli bekleyen ödeme talebiniz var", istek.Talimat);
        Assert.DoesNotContain("süresi doldu", istek.Talimat);
    }

    // ---------- Saat ----------

    [Fact]
    public void Saat_AsistanISaattenAlir()
    {
        _ortam.GunlukArac(15, SasiA1);
        var saat = new SabitSaat(DateTime.Now.AddDays(5));
        var servis = new AsistanServisi(_yz, _ortam.Servis, _ortam.TalepServisi, _ortam.UcretServisi, _ortam.GemiServisi,
            _ortam.TahsilatServisi, new RaporServisi(_ortam.TahsilatServisi), _ortam.AyarServisi, saat);

        Assert.Contains($"Şu an: {saat.Simdi:dd.MM.yyyy HH:mm}", servis.VeriMetni(_ortam.TuccarA));
        Assert.Contains($"Şu an: {saat.Simdi:dd.MM.yyyy HH:mm}", servis.VeriMetni(_ortam.Mudur));

        // Hazır soruda tutar, asistanın saatine göre (15 + 5 = 20. gün) hesaplanır
        AsistanIstegi istek = servis.Hazirla(_ortam.TuccarA, Soru("Borcum?"), HazirSoru.Borcum);
        Assert.Contains($"{SasiA1} (Otomobil), 20. gün", istek.ProgramMetni);
    }
}
