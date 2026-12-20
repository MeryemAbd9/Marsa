using Marsa.IsMantigi.Servisler;
using Marsa.VeriErisim.Enumlar;
using Marsa.VeriErisim.Varliklar;

namespace Marsa.Testler;

/// <summary>
/// Rıhtım ücreti talebi, ödeme ve ayrılış kurallarını test eder.
/// </summary>
public class GemiTalebiTestleri
{
    private readonly GemiTestOrtami _ortam = new();

    private Kullanici Mudur => _ortam.Mudur;

    private OdemeTalebi TalepCikar(Gemi gemi) => _ortam.TalepServisi.GemiIcinOlustur(Mudur, gemi.Id);
    private void Ayril(Gemi gemi) => _ortam.Servis.Ayrildi(Mudur, gemi.Id, DateTime.Now);

    [Fact]
    public void BosaltmaBitmeden_TalepCikmazVeGemiAyrilamaz()
    {
        Gemi gemi = _ortam.Servis.Kaydet(Mudur, GemiTestOrtami.Bilgi());

        Assert.Throws<InvalidOperationException>(() => TalepCikar(gemi));
        Assert.Throws<InvalidOperationException>(() => Ayril(gemi));
    }

    [Fact]
    public void ButunAdimlar_SirasiylaTamamlanir()
    {
        Gemi gemi = _ortam.BosaltmasiBitenGemi(TimeSpan.FromHours(1));
        Assert.Equal(GemiAsamasi.TalepGerekli, _ortam.Asama(gemi));
        Assert.Throws<InvalidOperationException>(() => Ayril(gemi));

        // 4 gün x 60 USD, mühlet geçmedi
        OdemeTalebi talep = TalepCikar(gemi);
        Assert.Equal(240, talep.ToplamUsd);
        Assert.Equal(GemiAsamasi.OdemeBekliyor, _ortam.Asama(gemi));
        Assert.Throws<InvalidOperationException>(() => Ayril(gemi));

        _ortam.MakbuzServisi.OdemeAl(talep.Id, Mudur.Id);
        Assert.Equal(GemiAsamasi.AyrilisaHazir, _ortam.Asama(gemi));

        Ayril(gemi);
        Assert.Equal(GemiAsamasi.Ayrildi, _ortam.Asama(gemi));
    }

    [Fact]
    public void GecikmeliGemi_TalepKalemleriToplamaEsittir()
    {
        // 4 gün x 60 + 3 gün x 60 x 2
        OdemeTalebi talep = TalepCikar(_ortam.BosaltmasiBitenGemi(TimeSpan.FromDays(2.5)));

        Assert.Equal(600, talep.ToplamUsd);
        Assert.Equal([240m, 360m], talep.Kalemler.Select(k => k.TutarUsd));
    }

    [Fact]
    public void BekleyenTalepVarken_IkincisiCikmazIptaldenSonraCikar()
    {
        Gemi gemi = _ortam.BosaltmasiBitenGemi(TimeSpan.FromHours(1));
        OdemeTalebi talep = TalepCikar(gemi);
        Assert.Throws<InvalidOperationException>(() => TalepCikar(gemi));

        _ortam.TalepServisi.IptalEt(Mudur, talep.Id);

        Assert.Equal(240, TalepCikar(gemi).ToplamUsd);
    }

    [Fact]
    public void OdenmisGemiye_IkinciKezUcretCikmaz()
    {
        Gemi gemi = _ortam.BosaltmasiBitenGemi(TimeSpan.FromHours(1));
        _ortam.OdenmisTalepEkle(gemi, 240);

        Assert.Throws<InvalidOperationException>(() => TalepCikar(gemi));

        Ayril(gemi);
        Assert.Throws<InvalidOperationException>(() => TalepCikar(gemi));
    }

    [Fact]
    public void OdemedenSonraUcretArtarsa_SadeceFarkIstenirVeOdenmedenAyrilamaz()
    {
        // Şu anki ücret 600, daha önce 240 ödenmiş
        Gemi gemi = _ortam.BosaltmasiBitenGemi(TimeSpan.FromDays(2.5));
        _ortam.OdenmisTalepEkle(gemi, 240);
        Assert.Equal(GemiAsamasi.TalepGerekli, _ortam.Asama(gemi));
        Assert.Throws<InvalidOperationException>(() => Ayril(gemi));

        OdemeTalebi fark = TalepCikar(gemi);
        Assert.Equal(360, fark.ToplamUsd);
        Assert.Equal(360, Assert.Single(fark.Kalemler).TutarUsd);
        Assert.Throws<InvalidOperationException>(() => Ayril(gemi));

        _ortam.MakbuzServisi.OdemeAl(fark.Id, Mudur.Id);
        Ayril(gemi);
    }

    [Fact]
    public void Ayrildi_SadeceBirKezGirilir()
    {
        Gemi gemi = _ortam.BosaltmasiBitenGemi(TimeSpan.FromHours(2));
        _ortam.OdenmisTalepEkle(gemi, 240);
        DateTime ayrilis = DateTime.Now.AddHours(-1);
        _ortam.Servis.Ayrildi(Mudur, gemi.Id, ayrilis);

        Assert.Throws<InvalidOperationException>(() => Ayril(gemi));
        Assert.Equal(ayrilis, gemi.AyrilisZamani);
    }

    [Fact]
    public void Ayrildi_GelecegiVeBosaltmaOncesiniReddeder()
    {
        Gemi gemi = _ortam.BosaltmasiBitenGemi(TimeSpan.FromHours(1));
        _ortam.OdenmisTalepEkle(gemi, 240);

        Assert.Throws<ArgumentException>(() => _ortam.Servis.Ayrildi(Mudur, gemi.Id, DateTime.Now.AddHours(1)));
        Assert.Throws<ArgumentException>(() => _ortam.Servis.Ayrildi(Mudur, gemi.Id, DateTime.Now.AddHours(-2)));
        Assert.Null(gemi.AyrilisZamani);
    }

    [Fact]
    public void KurusAltiYuvarlamaFarki_BorcSayilmaz()
    {
        Gemi gemi = _ortam.BosaltmasiBitenGemi(TimeSpan.FromHours(1));
        _ortam.OdenmisTalepEkle(gemi, 239.9999m);

        Assert.Equal(GemiAsamasi.AyrilisaHazir, _ortam.Asama(gemi));
    }
}
