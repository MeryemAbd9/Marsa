using Marsa.IsMantigi.Guvenlik;
using Marsa.IsMantigi.Servisler;
using Marsa.VeriErisim.Enumlar;
using Marsa.VeriErisim.Sabitler;
using Marsa.VeriErisim.Varliklar;

namespace Marsa.Testler;

/// <summary>Yardım ekranı metinleri: rol ayrımı ve kural sayılarının ayarlardan gelmesi.</summary>
public class YardimTestleri
{
    private readonly AracTestOrtami _o = new();
    private readonly YardimServisi _yardim;

    public YardimTestleri()
    {
        _yardim = new YardimServisi(_o.AyarServisi);
    }

    private string TumCevaplar(KullaniciRolu rol) =>
        string.Join("\n", _yardim.SikSorulanlar(rol).Select(s => s.Soru + " " + s.Cevap));

    private string TumRehber(KullaniciRolu rol) =>
        string.Join("\n", _yardim.EkranRehberi(rol).SelectMany(b => b.Adimlar.Prepend(b.Aciklama).Prepend(b.Baslik)));

    private void AyarDegistir(string anahtar, decimal deger)
    {
        Ayar ayar = _o.Ayarlar.TumunuGetir().Single(a => a.Anahtar == anahtar);
        ayar.Deger = deger;
    }

    public static TheoryData<KullaniciRolu> Roller() => new(Enum.GetValues<KullaniciRolu>());

    [Theory]
    [MemberData(nameof(Roller))]
    public void Rehber_RolunMenusundekiSayfalarlaAyniSirada(KullaniciRolu rol)
    {
        List<MenuSayfasi> menu = MenuYetkileri.SayfalariGetir(rol).ToList();

        List<YardimBolumu> rehber = _yardim.EkranRehberi(rol);

        Assert.Equal(menu, rehber.Select(b => b.Sayfa));
        Assert.All(rehber, b =>
        {
            Assert.False(string.IsNullOrWhiteSpace(b.Aciklama));
            Assert.NotEmpty(b.Adimlar);
        });
    }

    [Theory]
    [MemberData(nameof(Roller))]
    public void HerRol_YardimSayfasiniVeSifreSorusunuGorur(KullaniciRolu rol)
    {
        Assert.Contains(_yardim.EkranRehberi(rol), b => b.Sayfa == MenuSayfasi.Yardim);
        Assert.Contains(_yardim.SikSorulanlar(rol), s => s.Soru.StartsWith("Şifremi unuttum"));
    }

    [Fact]
    public void Tuccar_SadeceKendiEkranlariniVeAracSorulariniGorur()
    {
        List<YardimBolumu> rehber = _yardim.EkranRehberi(KullaniciRolu.Tuccar);
        string sorular = TumCevaplar(KullaniciRolu.Tuccar);

        Assert.DoesNotContain(rehber, b => b.Sayfa is MenuSayfasi.Gemiler or MenuSayfasi.Raporlar or MenuSayfasi.Ayarlar);
        Assert.DoesNotContain("Gemi neden ayrılamıyor", sorular);
        Assert.DoesNotContain("gecikme ücreti nasıl", sorular, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("zil", sorular);
        Assert.Contains("Araç neden çıkış yapamıyor", sorular);
        Assert.Contains("Vergi / Kimlik No", sorular);
    }

    [Fact]
    public void Tuccar_RehberindeCalisanIslemleriYok()
    {
        string rehber = TumRehber(KullaniciRolu.Tuccar);

        Assert.DoesNotContain("+ Yeni araç", rehber);
        Assert.DoesNotContain("Ödeme al", rehber);
        Assert.DoesNotContain("Çıkış yap", rehber);
        Assert.DoesNotContain("Limana devret", rehber);
    }

    [Theory]
    [InlineData(KullaniciRolu.Tuccar, true)]
    [InlineData(KullaniciRolu.Mudur, true)]
    [InlineData(KullaniciRolu.Maliye, false)]
    [InlineData(KullaniciRolu.SahaGozetmeni, false)]
    [InlineData(KullaniciRolu.SahaSorumlusu, false)]
    [InlineData(KullaniciRolu.RihtimGozetmeni, false)]
    public void AsistanSorusu_SadeceTuccarVeMudurde(KullaniciRolu rol, bool gorur)
    {
        bool soruVar = _yardim.SikSorulanlar(rol).Any(s => s.Soru == "Asistan ne yapabilir?");

        Assert.Equal(gorur, soruVar);
    }

    [Fact]
    public void RihtimGozetmeni_AracSorulariniGormez_GemiSorulariniGorur()
    {
        string sorular = TumCevaplar(KullaniciRolu.RihtimGozetmeni);

        Assert.DoesNotContain("Araç neden çıkış yapamıyor", sorular);
        Assert.Contains("Gemi neden ayrılamıyor", sorular);
        Assert.Contains("Gemi gecikme ücreti nasıl hesaplanır", sorular);
    }

    [Fact]
    public void Maliye_GecikmeSorusunuGorur_GemiAyrilisSorusunuGormez()
    {
        string sorular = TumCevaplar(KullaniciRolu.Maliye);

        Assert.Contains("Gemi gecikme ücreti nasıl hesaplanır", sorular);
        Assert.DoesNotContain("Gemi neden ayrılamıyor", sorular);
    }

    [Fact]
    public void Cevaplar_VarsayilanAyarSayilariniKullanir()
    {
        string sorular = TumCevaplar(KullaniciRolu.Mudur);

        Assert.Contains("10 gün içinde", sorular);
        Assert.Contains("5 güne düşer", sorular);
        Assert.Contains("6. günden", sorular);
        Assert.Contains("%50", sorular);
        Assert.Contains("180 günü", sorular);
        Assert.Contains("0,06 USD", sorular);
        Assert.Contains("3 saat mühlet", sorular);
        Assert.Contains("2 katı", sorular);
        Assert.Contains("3 katı", sorular);
        Assert.Contains("15 gün", sorular);
    }

    [Fact]
    public void AyarDegisince_CevaptakiSayilarDaDegisir()
    {
        AyarDegistir(AyarAnahtarlari.MuafiyetGunu, 12);
        AyarDegistir(AyarAnahtarlari.CezaliMuafiyetGunu, 7);
        AyarDegistir(AyarAnahtarlari.DegerTavanOrani, 0.4m);
        AyarDegistir(AyarAnahtarlari.AzamiSahaGunu, 211);
        AyarDegistir(AyarAnahtarlari.RihtimTonBasinaUcret, 0.08m);
        AyarDegistir(AyarAnahtarlari.BosaltmaSonrasiMuhletSaat, 4);
        AyarDegistir(AyarAnahtarlari.MuzaafCarpani, 2.5m);
        AyarDegistir(AyarAnahtarlari.TripleCarpani, 3.5m);
        AyarDegistir(AyarAnahtarlari.TripleGunEsigi, 6);
        AyarDegistir(AyarAnahtarlari.AsistanUyariGunu, 21);

        string sorular = TumCevaplar(KullaniciRolu.Mudur);

        Assert.Contains("12 gün içinde", sorular);
        Assert.Contains("7 güne düşer", sorular);
        Assert.Contains("8. günden", sorular);
        Assert.Contains("%40", sorular);
        Assert.Contains("211 günü", sorular);
        Assert.Contains("0,08 USD", sorular);
        Assert.Contains("4 saat mühlet", sorular);
        Assert.Contains("6 güne kadarsa", sorular);
        Assert.Contains("2,5 katı", sorular);
        Assert.Contains("3,5 katı", sorular);
        Assert.Contains("21 gün", sorular);
        // Eski sayılar koda yazılı olsaydı burada görünürdü
        Assert.DoesNotContain("180", sorular);
        Assert.DoesNotContain("0,06", sorular);
        Assert.DoesNotContain("%50", sorular);
    }

    [Fact]
    public void AyarEksikse_AnlasilirHataVerir()
    {
        Ayar ayar = _o.Ayarlar.TumunuGetir().Single(a => a.Anahtar == AyarAnahtarlari.TripleGunEsigi);
        ayar.Anahtar = "Silindi";

        var hata = Assert.Throws<InvalidOperationException>(() => _yardim.SikSorulanlar(KullaniciRolu.Mudur));

        Assert.Contains(AyarAnahtarlari.TripleGunEsigi, hata.Message);
    }

    [Fact]
    public void Hakkinda_ProjeBilgisiVeIkiNotIcerir()
    {
        ProgramBilgisi bilgi = YardimServisi.Hakkinda();

        Assert.Equal("Marsa", bilgi.Ad);
        Assert.Contains("Fırat Üniversitesi YMH219 Nesne Tabanlı Programlama", bilgi.Proje);
        Assert.Contains(bilgi.Notlar, n => n.Contains("fiyatlar örnektir", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(bilgi.Notlar, n => n.Contains("yapay zekâ") && n.Contains("kontrol edin"));
    }
}
