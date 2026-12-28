using Marsa.IsMantigi.Guvenlik;
using Marsa.VeriErisim.Depolar;
using Marsa.VeriErisim.Varliklar;

namespace Marsa.IsMantigi.Servisler;

/// <summary>
/// Gemi kaydı, boşaltma bitişi ve ayrılış işlemleri.
/// </summary>
public class GemiServisi
{
    private readonly IRepository<Gemi> _gemiler;
    private readonly IRepository<Rihtim> _rihtimlar;
    private readonly IRepository<Acente> _acenteler;
    private readonly OdemeTalebiServisi _odemeTalebiServisi;
    private readonly ISaat _saat;

    public GemiServisi(IRepository<Gemi> gemiler, IRepository<Rihtim> rihtimlar, IRepository<Acente> acenteler,
        OdemeTalebiServisi odemeTalebiServisi, ISaat? saat = null)
    {
        _gemiler = gemiler;
        _rihtimlar = rihtimlar;
        _acenteler = acenteler;
        _odemeTalebiServisi = odemeTalebiServisi;
        _saat = saat ?? SistemSaati.Ornek;
    }

    public Gemi Kaydet(Kullanici yapan, GemiBilgisi bilgi)
    {
        YetkiKontrolu.Dogrula(YetkiKontrolu.GemiKaydiYapabilir(yapan.Rol));
        BilgileriKontrolEt(bilgi, null);

        var gemi = new Gemi();
        BilgileriYaz(gemi, bilgi);
        _gemiler.Ekle(gemi);
        return gemi;
    }

    /// <summary>Yanlış girilen bilgileri düzeltir. Ödeme talebi çıktıktan sonra düzeltilemez.</summary>
    public void Duzelt(Kullanici yapan, int gemiId, GemiBilgisi bilgi)
    {
        YetkiKontrolu.Dogrula(YetkiKontrolu.GemiKaydiYapabilir(yapan.Rol));
        Gemi gemi = Getir(gemiId);

        if (!DuzeltilebilirMi(gemi))
        {
            throw new InvalidOperationException("Ödeme talebi çıkan veya ayrılan geminin bilgileri değiştirilemez.");
        }
        BilgileriKontrolEt(bilgi, gemi);

        BilgileriYaz(gemi, bilgi);
        _gemiler.Guncelle(gemi);
    }

    public void BosaltmaBitti(Kullanici yapan, int gemiId, DateTime zaman)
    {
        YetkiKontrolu.Dogrula(YetkiKontrolu.GemiKaydiYapabilir(yapan.Rol));
        Gemi gemi = Getir(gemiId);

        if (gemi.BosaltmaBitisZamani != null)
        {
            throw new InvalidOperationException("Boşaltma bitişi zaten girilmiş, değiştirilemez.");
        }
        GelecekOlamaz(zaman);
        if (zaman < gemi.YanasmaZamani)
        {
            throw new ArgumentException("Boşaltma bitişi, yanaşmadan önce olamaz.");
        }

        gemi.BosaltmaBitisZamani = zaman;
        _gemiler.Guncelle(gemi);
    }

    public void Ayrildi(Kullanici yapan, int gemiId, DateTime zaman)
    {
        YetkiKontrolu.Dogrula(YetkiKontrolu.GemiKaydiYapabilir(yapan.Rol));
        Gemi gemi = Getir(gemiId);

        if (gemi.AyrilisZamani != null)
        {
            throw new InvalidOperationException("Ayrılış zaten girilmiş, değiştirilemez.");
        }
        if (gemi.BosaltmaBitisZamani == null)
        {
            throw new InvalidOperationException("Boşaltma bitmeden gemi ayrılamaz.");
        }
        GelecekOlamaz(zaman);
        if (zaman < gemi.BosaltmaBitisZamani)
        {
            throw new ArgumentException("Ayrılış, boşaltma bitişinden önce olamaz.");
        }
        OdemeTamamMi(gemi, zaman);

        gemi.AyrilisZamani = zaman;
        _gemiler.Guncelle(gemi);
    }

    /// <summary>Bütün gemileri en yeni yanaşandan eskiye doğru verir.</summary>
    public List<GemiSatiri> GemileriGetir(Kullanici kullanici)
    {
        YetkiKontrolu.Dogrula(YetkiKontrolu.GemileriGorebilir(kullanici.Rol));

        Dictionary<int, int> rihtimNolari = _rihtimlar.TumunuGetir().ToDictionary(r => r.Id, r => r.Numara);
        Dictionary<int, string> acenteAdlari = _acenteler.TumunuGetir().ToDictionary(a => a.Id, a => a.Ad);

        return _gemiler.TumunuGetir()
            .OrderByDescending(g => g.YanasmaZamani)
            .Select(g => SatirYap(g, rihtimNolari[g.RihtimId], acenteAdlari[g.AcenteId], BorcBul(g)))
            .ToList();
    }

    /// <summary>Seçilen geminin bilgilerini ve şu anki borcunu verir.</summary>
    public GemiDetayi DetayGetir(Kullanici kullanici, int gemiId)
    {
        YetkiKontrolu.Dogrula(YetkiKontrolu.GemileriGorebilir(kullanici.Rol));
        Gemi gemi = Getir(gemiId);

        GemiBorcu? borc = BorcBul(gemi, ayrilanlarDahil: true);
        int rihtimNo = _rihtimlar.TumunuGetir().Single(r => r.Id == gemi.RihtimId).Numara;
        string acenteAdi = _acenteler.TumunuGetir().Single(a => a.Id == gemi.AcenteId).Ad;

        return new GemiDetayi(
            SatirYap(gemi, rihtimNo, acenteAdi, borc),
            new GemiBilgisi(gemi.Ad, gemi.SeferNo, gemi.BosAgirlikTon, gemi.RihtimId, gemi.AcenteId, gemi.YanasmaZamani),
            gemi.BosaltmaBitisZamani,
            gemi.AyrilisZamani,
            borc,
            DuzeltilebilirMi(gemi));
    }

    /// <summary>Rıhtımları numara sırasıyla, üzerindeki gemiyle birlikte verir.</summary>
    public List<RihtimDurumu> RihtimlariGetir(Kullanici kullanici)
    {
        YetkiKontrolu.Dogrula(YetkiKontrolu.GemileriGorebilir(kullanici.Rol));

        List<Gemi> duranlar = _gemiler.TumunuGetir().Where(g => g.AyrilisZamani == null).ToList();
        return _rihtimlar.TumunuGetir()
            .OrderBy(r => r.Numara)
            .Select(r => new RihtimDurumu(r.Id, r.Numara, duranlar.FirstOrDefault(g => g.RihtimId == r.Id)?.Ad))
            .ToList();
    }

    private void BilgileriKontrolEt(GemiBilgisi bilgi, Gemi? duzeltilen)
    {
        if (string.IsNullOrWhiteSpace(bilgi.Ad) || string.IsNullOrWhiteSpace(bilgi.SeferNo))
        {
            throw new ArgumentException("Gemi adı ve sefer numarası boş olamaz.");
        }
        if (bilgi.BosAgirlikTon <= 0)
        {
            throw new ArgumentException("Boş ağırlık sıfırdan büyük olmalıdır.");
        }
        if (bilgi.RihtimId == 0 || bilgi.AcenteId == 0)
        {
            throw new ArgumentException("Rıhtım ve acente seçilmelidir.");
        }
        if (bilgi.YanasmaZamani == default)
        {
            throw new ArgumentException("Yanaşma zamanı girilmelidir.");
        }
        GelecekOlamaz(bilgi.YanasmaZamani);
        if (bilgi.YanasmaZamani > duzeltilen?.BosaltmaBitisZamani)
        {
            throw new ArgumentException("Yanaşma, boşaltma bitişinden sonra olamaz.");
        }

        List<Gemi> digerleri = _gemiler.TumunuGetir().Where(g => g.Id != duzeltilen?.Id).ToList();

        if (digerleri.Any(g => AyniMi(g.Ad, bilgi.Ad) && AyniMi(g.SeferNo, bilgi.SeferNo)))
        {
            throw new InvalidOperationException("Bu gemi aynı sefer numarasıyla zaten kayıtlı.");
        }
        if (digerleri.Any(g => g.RihtimId == bilgi.RihtimId && g.AyrilisZamani == null))
        {
            throw new InvalidOperationException("Bu rıhtımda henüz ayrılmamış bir gemi var.");
        }
        if (digerleri.Any(g => g.RihtimId == bilgi.RihtimId && g.AyrilisZamani > bilgi.YanasmaZamani))
        {
            throw new InvalidOperationException("Girilen yanaşma zamanında bu rıhtımda başka bir gemi vardı.");
        }
    }

    private static void BilgileriYaz(Gemi gemi, GemiBilgisi bilgi)
    {
        gemi.Ad = bilgi.Ad.Trim();
        gemi.SeferNo = bilgi.SeferNo.Trim();
        gemi.BosAgirlikTon = bilgi.BosAgirlikTon;
        gemi.RihtimId = bilgi.RihtimId;
        gemi.AcenteId = bilgi.AcenteId;
        gemi.YanasmaZamani = bilgi.YanasmaZamani;
    }

    // Ayrılış anındaki ücretin tamamı ödenmiş olmalıdır
    private void OdemeTamamMi(Gemi gemi, DateTime ayrilisZamani)
    {
        GemiBorcu borc = _odemeTalebiServisi.GemiBorcuHesapla(gemi.Id, ayrilisZamani);

        if (borc.BekleyenTalep != null)
        {
            throw new InvalidOperationException($"{borc.BekleyenTalep.TalepNo} numaralı talep ödenmeden gemi ayrılamaz.");
        }
        if (borc.Kalan > 0)
        {
            throw new InvalidOperationException(borc.Odenen > 0
                ? "Rıhtım ücreti ödemeden sonra arttı. Fark için yeni talep çıkarılıp ödenmeden gemi ayrılamaz."
                : "Rıhtım ücreti ödenmeden gemi ayrılamaz. Önce ödeme talebi çıkarılmalıdır.");
        }
    }

    private bool DuzeltilebilirMi(Gemi gemi) =>
        gemi.AyrilisZamani == null && !_odemeTalebiServisi.GemininGecerliTalebiVarMi(gemi.Id);

    private GemiBorcu? BorcBul(Gemi gemi, bool ayrilanlarDahil = false)
    {
        if (gemi.BosaltmaBitisZamani == null || (gemi.AyrilisZamani != null && !ayrilanlarDahil))
        {
            return null;
        }
        return _odemeTalebiServisi.GemiBorcuHesapla(gemi.Id, gemi.AyrilisZamani ?? _saat.Simdi);
    }

    private static GemiSatiri SatirYap(Gemi gemi, int rihtimNo, string acenteAdi, GemiBorcu? borc) =>
        new(gemi.Id, gemi.Ad, gemi.SeferNo, rihtimNo, acenteAdi, gemi.YanasmaZamani, AsamaBul(gemi, borc));

    private static GemiAsamasi AsamaBul(Gemi gemi, GemiBorcu? borc)
    {
        if (gemi.AyrilisZamani != null)
        {
            return GemiAsamasi.Ayrildi;
        }
        if (borc == null)
        {
            return GemiAsamasi.BosaltmaSuruyor;
        }
        if (borc.BekleyenTalep != null)
        {
            return GemiAsamasi.OdemeBekliyor;
        }
        return borc.Kalan > 0 ? GemiAsamasi.TalepGerekli : GemiAsamasi.AyrilisaHazir;
    }

    private static bool AyniMi(string birinci, string ikinci) =>
        string.Equals(birinci.Trim(), ikinci.Trim(), StringComparison.OrdinalIgnoreCase);

    private void GelecekOlamaz(DateTime zaman)
    {
        if (zaman > _saat.Simdi)
        {
            throw new ArgumentException("Gelecek bir tarih girilemez.");
        }
    }

    private Gemi Getir(int gemiId)
    {
        return _gemiler.IdIleGetir(gemiId)
            ?? throw new InvalidOperationException("Gemi bulunamadı.");
    }
}
