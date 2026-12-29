using Marsa.IsMantigi.Servisler;
using Marsa.VeriErisim.Enumlar;
using Marsa.VeriErisim.Varliklar;

namespace Marsa.Testler;

/// <summary>
/// Acente ve tüccar silme: sadece Müdür siler; bağlı kayıt (gemi, araç, kullanıcı hesabı, ödeme talebi) varsa
/// silinmez ve anlaşılır Türkçe mesaj verilir. Sahte depolar kullanılır (veritabanı yok).
/// </summary>
public class TanimSilmeTestleri
{
    private readonly AracTestOrtami _ortam = new();
    private readonly TanimServisi _tanim;

    public TanimSilmeTestleri()
    {
        _tanim = new TanimServisi(_ortam.Tuccarlar, _ortam.Acenteler, _ortam.Gemiler, _ortam.Araclar,
            _ortam.Kullanicilar, _ortam.Talepler);
    }

    // ---------- Acente ----------

    [Fact]
    public void Acente_BagliKaydiYoksaSilinir()
    {
        Acente acente = _tanim.AcenteEkle(_ortam.Mudur, "Yanlış Açılan Acente", null);
        Assert.Null(_tanim.AcenteSilmeEngeli(acente.Id));

        _tanim.AcenteSil(_ortam.Mudur, acente.Id);

        Assert.Null(_ortam.Acenteler.IdIleGetir(acente.Id));
        Assert.DoesNotContain(_tanim.Acenteler(), a => a.Id == acente.Id);
    }

    [Fact]
    public void Acente_GemisiVarsaSilinmez()
    {
        // Örnek Acente (Id 1) ortamdaki iki geminin acentesi
        var hata = Assert.Throws<InvalidOperationException>(() => _tanim.AcenteSil(_ortam.Mudur, 1));

        Assert.Equal("Bu acenteye bağlı gemiler olduğu için silinemez.", hata.Message);
        Assert.NotNull(_ortam.Acenteler.IdIleGetir(1));
    }

    [Fact]
    public void Acente_OdemeTalebiVarsaSilinmez()
    {
        Acente acente = _tanim.AcenteEkle(_ortam.Mudur, "Talepli Acente", null);
        _ortam.Talepler.Ekle(new OdemeTalebi { TalepNo = "OT-0000-00001", AcenteId = acente.Id });

        var hata = Assert.Throws<InvalidOperationException>(() => _tanim.AcenteSil(_ortam.Mudur, acente.Id));

        Assert.Contains("ödeme talepleri", hata.Message);
        Assert.NotNull(_ortam.Acenteler.IdIleGetir(acente.Id));
    }

    // ---------- Tüccar ----------

    [Fact]
    public void Tuccar_BagliKaydiYoksaSilinir()
    {
        Tuccar tuccar = _tanim.TuccarEkle(_ortam.Mudur, "Yanlış Açılan Tüccar", null);
        Assert.Null(_tanim.TuccarSilmeEngeli(tuccar.Id));

        _tanim.TuccarSil(_ortam.Mudur, tuccar.Id);

        Assert.Null(_ortam.Tuccarlar.IdIleGetir(tuccar.Id));
    }

    [Fact]
    public void Tuccar_AraciVarsaSilinmez()
    {
        Tuccar tuccar = _tanim.TuccarEkle(_ortam.Mudur, "Araçlı Tüccar", null);
        _ortam.Servis.Kaydet(_ortam.Mudur, AracTestOrtami.Bilgi(tuccarId: tuccar.Id));

        var hata = Assert.Throws<InvalidOperationException>(() => _tanim.TuccarSil(_ortam.Mudur, tuccar.Id));

        Assert.Equal("Bu tüccara bağlı araçlar olduğu için silinemez.", hata.Message);
        Assert.NotNull(_ortam.Tuccarlar.IdIleGetir(tuccar.Id));
    }

    [Fact]
    public void Tuccar_KullaniciHesabiVarsaSilinmez()
    {
        // Örnek Tüccar B (Id 2): aracı yok ama kullanıcı hesabı var
        var hata = Assert.Throws<InvalidOperationException>(() => _tanim.TuccarSil(_ortam.Mudur, 2));

        Assert.StartsWith("Bu tüccara bağlı kullanıcı hesabı olduğu için silinemez.", hata.Message);
        Assert.NotNull(_ortam.Tuccarlar.IdIleGetir(2));
    }

    [Fact]
    public void Tuccar_OdemeTalebiVarsaSilinmez()
    {
        Tuccar tuccar = _tanim.TuccarEkle(_ortam.Mudur, "Talepli Tüccar", null);
        _ortam.Talepler.Ekle(new OdemeTalebi { TalepNo = "OT-0000-00002", TuccarId = tuccar.Id });

        var hata = Assert.Throws<InvalidOperationException>(() => _tanim.TuccarSil(_ortam.Mudur, tuccar.Id));

        Assert.Equal("Bu tüccara ait ödeme talepleri olduğu için silinemez.", hata.Message);
    }

    // ---------- Yetki ve bulunamayan kayıt ----------

    [Theory]
    [InlineData(KullaniciRolu.RihtimGozetmeni)]
    [InlineData(KullaniciRolu.SahaGozetmeni)]
    [InlineData(KullaniciRolu.SahaSorumlusu)]
    [InlineData(KullaniciRolu.Maliye)]
    [InlineData(KullaniciRolu.Tuccar)]
    public void SadeceMudurSilebilir(KullaniciRolu rol)
    {
        Tuccar tuccar = _tanim.TuccarEkle(_ortam.Mudur, "Boş Tüccar", null);
        Acente acente = _tanim.AcenteEkle(_ortam.Mudur, "Boş Acente", null);
        var kullanici = new Kullanici { Rol = rol };

        Assert.Throws<UnauthorizedAccessException>(() => _tanim.TuccarSil(kullanici, tuccar.Id));
        Assert.Throws<UnauthorizedAccessException>(() => _tanim.AcenteSil(kullanici, acente.Id));
        Assert.NotNull(_ortam.Tuccarlar.IdIleGetir(tuccar.Id));
        Assert.NotNull(_ortam.Acenteler.IdIleGetir(acente.Id));
    }

    [Fact]
    public void OlmayanKayitAnlasilirMesajVerir()
    {
        Assert.Equal("Tüccar bulunamadı.",
            Assert.Throws<InvalidOperationException>(() => _tanim.TuccarSil(_ortam.Mudur, 999)).Message);
        Assert.Equal("Acente bulunamadı.",
            Assert.Throws<InvalidOperationException>(() => _tanim.AcenteSil(_ortam.Mudur, 999)).Message);
    }
}
