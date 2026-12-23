using Marsa.IsMantigi.Servisler;
using Marsa.VeriErisim.Enumlar;
using Marsa.VeriErisim.Sabitler;
using Marsa.VeriErisim.Varliklar;

namespace Marsa.Testler;

/// <summary>
/// Gemi testlerinin ortak hazırlığı: sahte depolar, örnek ayarlar ve servisler.
/// </summary>
public class GemiTestOrtami
{
    public readonly SahteRepository<Gemi> Gemiler = new();
    public readonly SahteRepository<Acente> Acenteler = new();
    public readonly SahteOdemeTalebiRepository Talepler = new();
    public readonly OdemeTalebiServisi TalepServisi;
    public readonly MakbuzServisi MakbuzServisi;
    public readonly GemiServisi Servis;

    public readonly Kullanici Mudur = new() { Id = 1, Rol = KullaniciRolu.Mudur };

    public GemiTestOrtami()
    {
        var rihtimlar = new SahteRepository<Rihtim>();
        rihtimlar.Ekle(new Rihtim { Id = 1, Numara = 9 });
        rihtimlar.Ekle(new Rihtim { Id = 2, Numara = 14 });
        Acenteler.Ekle(new Acente { Id = 1, Ad = "Örnek Acente" });

        var ayarlar = new SahteRepository<Ayar>();
        ayarlar.Ekle(new Ayar { Anahtar = AyarAnahtarlari.RihtimTonBasinaUcret, Deger = 0.06m });
        ayarlar.Ekle(new Ayar { Anahtar = AyarAnahtarlari.BosaltmaSonrasiMuhletSaat, Deger = 3 });
        ayarlar.Ekle(new Ayar { Anahtar = AyarAnahtarlari.MuzaafCarpani, Deger = 2 });
        ayarlar.Ekle(new Ayar { Anahtar = AyarAnahtarlari.TripleCarpani, Deger = 3 });
        ayarlar.Ekle(new Ayar { Anahtar = AyarAnahtarlari.TripleGunEsigi, Deger = 5 });

        // Gemi işlemleri araçları ve tarifeleri kullanmaz; boş depolar yeterli
        var araclar = new SahteAracRepository();
        var ucretServisi = new UcretServisi(araclar, Gemiler, new SahteRepository<Tarife>(), new AyarServisi(ayarlar));
        TalepServisi = new OdemeTalebiServisi(Talepler, araclar, Gemiler, ucretServisi);
        MakbuzServisi = new MakbuzServisi(new SahteRepository<Makbuz>(), Talepler, araclar, ucretServisi);
        Servis = new GemiServisi(Gemiler, rihtimlar, Acenteler, TalepServisi);
    }

    public static GemiBilgisi Bilgi(string ad = "ÖRNEK-1", string seferNo = "S-1", decimal agirlik = 1000,
        int rihtimId = 1, int acenteId = 1, DateTime? yanasma = null) =>
        new(ad, seferNo, agirlik, rihtimId, acenteId, yanasma ?? DateTime.Now.AddDays(-10));

    /// <summary>1000 tonluk gemi (günlük 60 USD): 4 gün boşaltma, sonra verilen süre kadar bekleme.</summary>
    public Gemi BosaltmasiBitenGemi(TimeSpan bekleme)
    {
        DateTime bitis = DateTime.Now - bekleme;
        Gemi gemi = Servis.Kaydet(Mudur, Bilgi(yanasma: bitis.AddDays(-3.5)));
        Servis.BosaltmaBitti(Mudur, gemi.Id, bitis);
        return gemi;
    }

    /// <summary>Verilen tutarda ödenmiş bir talep ekler.</summary>
    public void OdenmisTalepEkle(Gemi gemi, decimal tutar) =>
        Talepler.Ekle(new OdemeTalebi { GemiId = gemi.Id, ToplamUsd = tutar, Durum = OdemeTalebiDurumu.Odendi });

    public GemiAsamasi Asama(Gemi gemi) => Servis.GemileriGetir(Mudur).Single(g => g.Id == gemi.Id).Asama;
}
