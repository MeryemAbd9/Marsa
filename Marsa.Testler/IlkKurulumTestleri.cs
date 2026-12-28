using Marsa.IsMantigi;
using Marsa.IsMantigi.Servisler;
using Marsa.VeriErisim;
using Marsa.VeriErisim.Enumlar;
using Marsa.VeriErisim.Varliklar;

namespace Marsa.Testler;

/// <summary>
/// Başka bilgisayarda ilk açılış: bağlantı seçimi, anlaşılır bağlantı hatası ve ilk müdür hesabı.
/// Veritabanına bağlanmaz; sahte depo kullanır.
/// </summary>
public class IlkKurulumTestleri
{
    private readonly SahteRepository<Kullanici> _depo = new();
    private readonly GirisServisi _servis;

    public IlkKurulumTestleri()
    {
        _servis = new GirisServisi(_depo);
    }

    // ---------- Bağlantı ----------

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Baglanti_OrtamDegiskeniYoksaVarsayilanLocalDb(string? ortamDegeri)
    {
        string baglanti = Baglanti.Sec(ortamDegeri);

        Assert.Equal(Baglanti.VarsayilanLocalDb, baglanti);
        Assert.Contains(@"(localdb)\MSSQLLocalDB", baglanti);
        Assert.Contains("Database=MarsaDb", baglanti);
    }

    [Fact]
    public void Baglanti_OrtamDegiskeniVarsaOKullanilir()
    {
        Assert.Equal("Server=ornek;Database=OrnekDb", Baglanti.Sec("  Server=ornek;Database=OrnekDb "));
    }

    [Fact]
    public void Baglanti_VarsayilandaSifreYok()
    {
        // Varsayılan GitHub'da durur; içinde şifre veya kullanıcı adı olmamalı (Windows hesabıyla bağlanır)
        Assert.DoesNotContain("Password", Baglanti.VarsayilanLocalDb, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("Pwd", Baglanti.VarsayilanLocalDb, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("User Id", Baglanti.VarsayilanLocalDb, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("Trusted_Connection=True", Baglanti.VarsayilanLocalDb);
    }

    [Fact]
    public void BaglantiHatasi_LocalDbYoksaKurulumuOnerir()
    {
        // SQL istemcisinin LocalDB kurulu değilken verdiği hata, başka bir hatanın içinde gelse de tanınır
        var icHata = new Exception("A network-related or instance-specific error occurred while establishing a connection " +
            "to SQL Server. (provider: SQL Network Interfaces, error: 52 - Unable to locate a Local Database Runtime installation.)");
        var hata = new InvalidOperationException("Bağlantı açılamadı.", icHata);

        string mesaj = ServisKurulumu.BaglantiHatasiniAcikla(hata);

        Assert.Contains("LocalDB bulunamadı", mesaj);
        Assert.Contains("kurulum dosyasıyla", mesaj);
    }

    [Fact]
    public void BaglantiHatasi_BaskaHatadaAsilMesajGosterilir()
    {
        string mesaj = ServisKurulumu.BaglantiHatasiniAcikla(new Exception("Login failed for user."));

        Assert.StartsWith("Veritabanına bağlanılamadı", mesaj);
        Assert.Contains("Login failed", mesaj);
    }

    // ---------- İlk müdür ----------

    [Fact]
    public void IlkKurulum_KullaniciYokkenGerekli()
    {
        Assert.True(_servis.IlkKurulumGerekliMi());
    }

    [Fact]
    public void IlkKurulum_MudurKaydedilinceGirisYapilirVeArtikGerekmez()
    {
        _servis.IlkMuduruKaydet("Liman2026", "Liman2026");

        Assert.False(_servis.IlkKurulumGerekliMi());
        Kullanici mudur = _servis.GirisYap(GirisServisi.IlkMudurKullaniciAdi, "Liman2026");
        Assert.Equal(KullaniciRolu.Mudur, mudur.Rol);
        Assert.Equal(HesapDurumu.Aktif, mudur.Durum);
        // İlk müdür şifresini kendisi belirledi: değiştirmesi gerekmez
        Assert.False(mudur.SifreDegistirmeli);
        // Şifre düz saklanmaz
        Assert.NotEqual("Liman2026", mudur.SifreHash);
    }

    [Fact]
    public void IlkKurulum_SifrelerAyniDegilseKaydedilmez()
    {
        var hata = Assert.Throws<ArgumentException>(() => _servis.IlkMuduruKaydet("Liman2026", "Liman2027"));

        Assert.Contains("aynı değil", hata.Message);
        Assert.True(_servis.IlkKurulumGerekliMi());
    }

    [Theory]
    [InlineData("")]
    [InlineData("     ")]
    [InlineData("12345")]
    public void IlkKurulum_KisaVeyaBosSifreKabulEdilmez(string sifre)
    {
        Assert.Throws<ArgumentException>(() => _servis.IlkMuduruKaydet(sifre, sifre));
        Assert.True(_servis.IlkKurulumGerekliMi());
    }

    [Fact]
    public void IlkKurulum_EnAzUzunluktakiSifreKabulEdilir()
    {
        string sifre = new('a', KullaniciServisi.EnAzSifreUzunlugu);

        _servis.IlkMuduruKaydet(sifre, sifre);

        Assert.False(_servis.IlkKurulumGerekliMi());
    }

    [Fact]
    public void IlkKurulum_KullaniciVarkenIkinciMudurAcilamaz()
    {
        _servis.IlkMuduruKaydet("Liman2026", "Liman2026");

        Assert.Throws<InvalidOperationException>(() => _servis.IlkMuduruKaydet("Baska2026", "Baska2026"));
        Assert.Single(_depo.TumunuGetir());
        // Eski şifre geçerli kalır
        _servis.GirisYap(GirisServisi.IlkMudurKullaniciAdi, "Liman2026");
    }

    [Fact]
    public void OrtamDegiskeniYolu_KullaniciVarkenHicbirSeyYapmaz()
    {
        _servis.IlkMuduruKaydet("Liman2026", "Liman2026");

        _servis.IlkMuduruOlustur("Baska2026");

        Assert.Single(_depo.TumunuGetir());
        Assert.Throws<UnauthorizedAccessException>(() => _servis.GirisYap(GirisServisi.IlkMudurKullaniciAdi, "Baska2026"));
    }
}
