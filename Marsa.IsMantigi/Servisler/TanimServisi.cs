using Marsa.IsMantigi.Guvenlik;
using Marsa.VeriErisim.Depolar;
using Marsa.VeriErisim.Varliklar;

namespace Marsa.IsMantigi.Servisler;

/// <summary>
/// Tüccar ve acente tanımları. Kayıtlar silinmez; sadece eklenir ve düzenlenir.
/// </summary>
public class TanimServisi
{
    private readonly IRepository<Tuccar> _tuccarlar;
    private readonly IRepository<Acente> _acenteler;

    public TanimServisi(IRepository<Tuccar> tuccarlar, IRepository<Acente> acenteler)
    {
        _tuccarlar = tuccarlar;
        _acenteler = acenteler;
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
