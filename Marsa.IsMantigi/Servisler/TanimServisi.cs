using Marsa.IsMantigi.Guvenlik;
using Marsa.VeriErisim.Depolar;
using Marsa.VeriErisim.Varliklar;

namespace Marsa.IsMantigi.Servisler;

/// <summary>
/// Tüccar ve acente tanımları.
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

    public Tuccar TuccarEkle(string adSoyad, string? telefon)
    {
        AdKontrol(adSoyad);

        var tuccar = new Tuccar { AdSoyad = adSoyad.Trim(), Telefon = telefon?.Trim() };
        _tuccarlar.Ekle(tuccar);
        return tuccar;
    }

    public void TuccarGuncelle(Tuccar tuccar)
    {
        AdKontrol(tuccar.AdSoyad);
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

        var acente = new Acente { Ad = ad.Trim(), Telefon = telefon?.Trim() };
        _acenteler.Ekle(acente);
        return acente;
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

    private static void AdKontrol(string ad)
    {
        if (string.IsNullOrWhiteSpace(ad))
        {
            throw new ArgumentException("Ad boş olamaz.");
        }
    }
}