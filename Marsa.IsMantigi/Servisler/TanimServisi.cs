using Marsa.IsMantigi.Guvenlik;
using Marsa.VeriErisim.Depolar;
using Marsa.VeriErisim.Varliklar;

namespace Marsa.IsMantigi.Servisler;

/// <summary>
/// Tüccar ve acente tanımları: ekleme, düzenleme ve silme.
/// Silme sadece Müdür içindir ve sadece hiçbir kayda bağlı olmayan (yanlış veya fazla açılmış) tanımlarda yapılır;
/// gemisi olan acente, aracı / hesabı / ödeme talebi olan tüccar silinemez (finansal geçmiş korunur).
/// </summary>
public class TanimServisi
{
    private readonly IRepository<Tuccar> _tuccarlar;
    private readonly IRepository<Acente> _acenteler;
    private readonly IRepository<Gemi> _gemiler;
    private readonly IRepository<Arac> _araclar;
    private readonly IRepository<Kullanici> _kullanicilar;
    private readonly IRepository<OdemeTalebi> _talepler;

    public TanimServisi(IRepository<Tuccar> tuccarlar, IRepository<Acente> acenteler, IRepository<Gemi> gemiler,
        IRepository<Arac> araclar, IRepository<Kullanici> kullanicilar, IRepository<OdemeTalebi> talepler)
    {
        _tuccarlar = tuccarlar;
        _acenteler = acenteler;
        _gemiler = gemiler;
        _araclar = araclar;
        _kullanicilar = kullanicilar;
        _talepler = talepler;
    }

    /// <summary>
    /// Tüccarı veritabanından siler (sadece Müdür). Aracı, kullanıcı hesabı veya ödeme talebi varsa silinmez.
    /// </summary>
    public void TuccarSil(Kullanici yapan, int tuccarId)
    {
        YetkiKontrolu.Dogrula(YetkiKontrolu.TanimSilebilir(yapan.Rol));
        Tuccar tuccar = _tuccarlar.IdIleGetir(tuccarId) ?? throw new InvalidOperationException("Tüccar bulunamadı.");

        string? engel = TuccarSilmeEngeli(tuccarId);
        if (engel != null)
        {
            throw new InvalidOperationException(engel);
        }
        _tuccarlar.Sil(tuccar);
    }

    /// <summary>Tüccar silinebiliyorsa null, silinemiyorsa nedeni.</summary>
    public string? TuccarSilmeEngeli(int tuccarId)
    {
        if (_araclar.TumunuGetir().Any(a => a.TuccarId == tuccarId))
        {
            return "Bu tüccara bağlı araçlar olduğu için silinemez.";
        }
        if (_kullanicilar.TumunuGetir().Any(k => k.TuccarId == tuccarId))
        {
            return "Bu tüccara bağlı kullanıcı hesabı olduğu için silinemez. Hesabı pasif yapabilirsiniz.";
        }
        if (_talepler.TumunuGetir().Any(t => t.TuccarId == tuccarId))
        {
            return "Bu tüccara ait ödeme talepleri olduğu için silinemez.";
        }
        return null;
    }

    /// <summary>
    /// Acenteyi veritabanından siler (sadece Müdür). Gemisi (veya ödeme talebi) varsa silinmez.
    /// </summary>
    public void AcenteSil(Kullanici yapan, int acenteId)
    {
        YetkiKontrolu.Dogrula(YetkiKontrolu.TanimSilebilir(yapan.Rol));
        Acente acente = _acenteler.IdIleGetir(acenteId) ?? throw new InvalidOperationException("Acente bulunamadı.");

        string? engel = AcenteSilmeEngeli(acenteId);
        if (engel != null)
        {
            throw new InvalidOperationException(engel);
        }
        _acenteler.Sil(acente);
    }

    /// <summary>Acente silinebiliyorsa null, silinemiyorsa nedeni.</summary>
    public string? AcenteSilmeEngeli(int acenteId)
    {
        if (_gemiler.TumunuGetir().Any(g => g.AcenteId == acenteId))
        {
            return "Bu acenteye bağlı gemiler olduğu için silinemez.";
        }
        // Rıhtım talebi her zaman bir gemiye bağlıdır; yine de veri bütünlüğü için ayrıca bakılır
        if (_talepler.TumunuGetir().Any(t => t.AcenteId == acenteId))
        {
            return "Bu acenteye ait ödeme talepleri olduğu için silinemez.";
        }
        return null;
    }

    /// <summary>
    /// Yeni tüccar ekler (araç formunda veya Ayarlar'da). Sadece araç kaydı yapabilenler (Saha gözetmeni, Müdür) ekleyebilir.
    /// Vergi / Kimlik No isteğe bağlıdır; yazılırsa başka tüccarda olmamalıdır.
    /// </summary>
    public Tuccar TuccarEkle(Kullanici yapan, string adSoyad, string? telefon, string? vergiKimlikNo = null)
    {
        YetkiKontrolu.Dogrula(YetkiKontrolu.AracKaydiYapabilir(yapan.Rol));
        AdKontrol(adSoyad);
        string? vergiNo = VergiNoKontrol(vergiKimlikNo, haricId: null);

        var tuccar = new Tuccar { AdSoyad = adSoyad.Trim(), Telefon = Bosa(telefon), VergiKimlikNo = vergiNo };
        _tuccarlar.Ekle(tuccar);
        return tuccar;
    }

    /// <summary>
    /// Tüccar bilgisini düzeltir. Önce bütün kurallar kontrol edilir, sonra kayıt değişir
    /// (hata olursa bellekteki kayıt yarım değişmiş kalmaz).
    /// </summary>
    public void TuccarDuzelt(Kullanici yapan, int tuccarId, string adSoyad, string? telefon, string? vergiKimlikNo)
    {
        YetkiKontrolu.Dogrula(YetkiKontrolu.AracKaydiYapabilir(yapan.Rol));
        AdKontrol(adSoyad);
        string? vergiNo = VergiNoKontrol(vergiKimlikNo, haricId: tuccarId);
        Tuccar tuccar = _tuccarlar.IdIleGetir(tuccarId) ?? throw new InvalidOperationException("Tüccar bulunamadı.");

        tuccar.AdSoyad = adSoyad.Trim();
        tuccar.Telefon = Bosa(telefon);
        tuccar.VergiKimlikNo = vergiNo;
        _tuccarlar.Guncelle(tuccar);
    }

    /// <summary>Tüccar bilgisini günceller. Sadece araç kaydı yapabilenler (Saha gözetmeni, Müdür) güncelleyebilir.</summary>
    public void TuccarGuncelle(Kullanici yapan, Tuccar tuccar)
    {
        YetkiKontrolu.Dogrula(YetkiKontrolu.AracKaydiYapabilir(yapan.Rol));
        AdKontrol(tuccar.AdSoyad);
        tuccar.VergiKimlikNo = VergiNoKontrol(tuccar.VergiKimlikNo, haricId: tuccar.Id);
        _tuccarlar.Guncelle(tuccar);
    }

    public List<Tuccar> Tuccarlar()
    {
        return _tuccarlar.TumunuGetir().OrderBy(t => t.AdSoyad).ToList();
    }

    public Acente AcenteEkle(Kullanici yapan, string ad, string? telefon)
    {
        YetkiKontrolu.Dogrula(YetkiKontrolu.GemiKaydiYapabilir(yapan.Rol));
        AdKontrol(ad);

        var acente = new Acente { Ad = ad.Trim(), Telefon = Bosa(telefon) };
        _acenteler.Ekle(acente);
        return acente;
    }

    /// <summary>Acente bilgisini düzeltir (önce kontrol, sonra değişiklik).</summary>
    public void AcenteDuzelt(Kullanici yapan, int acenteId, string ad, string? telefon)
    {
        YetkiKontrolu.Dogrula(YetkiKontrolu.GemiKaydiYapabilir(yapan.Rol));
        AdKontrol(ad);
        Acente acente = _acenteler.IdIleGetir(acenteId) ?? throw new InvalidOperationException("Acente bulunamadı.");

        acente.Ad = ad.Trim();
        acente.Telefon = Bosa(telefon);
        _acenteler.Guncelle(acente);
    }

    public void AcenteGuncelle(Kullanici yapan, Acente acente)
    {
        YetkiKontrolu.Dogrula(YetkiKontrolu.GemiKaydiYapabilir(yapan.Rol));
        AdKontrol(acente.Ad);
        _acenteler.Guncelle(acente);
    }

    public List<Acente> Acenteler()
    {
        return _acenteler.TumunuGetir().OrderBy(a => a.Ad).ToList();
    }

    // Biçimi kontrol eder; aynı numara başka tüccarda varsa durdurur. Boşsa null döner.
    private string? VergiNoKontrol(string? vergiKimlikNo, int? haricId)
    {
        string? vergiNo = HesapKurallari.VergiNoDuzenle(vergiKimlikNo);
        if (vergiNo != null && _tuccarlar.TumunuGetir().Any(t => t.VergiKimlikNo == vergiNo && t.Id != haricId))
        {
            throw new InvalidOperationException("Bu Vergi / Kimlik No başka bir tüccara kayıtlı.");
        }
        return vergiNo;
    }

    private static string? Bosa(string? metin) => string.IsNullOrWhiteSpace(metin) ? null : metin.Trim();

    private static void AdKontrol(string ad)
    {
        if (string.IsNullOrWhiteSpace(ad))
        {
            throw new ArgumentException("Ad boş olamaz.");
        }
    }
}
