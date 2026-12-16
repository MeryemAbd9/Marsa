using Marsa.IsMantigi.Guvenlik;
using Marsa.VeriErisim.Depolar;
using Marsa.VeriErisim.Enumlar;
using Marsa.VeriErisim.Varliklar;

namespace Marsa.IsMantigi.Servisler;

/// <summary>
/// Kullanıcı girişi ve ilk müdür hesabının oluşturulması.
/// </summary>
public class GirisServisi
{
    private readonly IRepository<Kullanici> _kullanicilar;

    public GirisServisi(IRepository<Kullanici> kullanicilar)
    {
        _kullanicilar = kullanicilar;
    }

    public Kullanici GirisYap(string kullaniciAdi, string sifre)
    {
        if (string.IsNullOrWhiteSpace(kullaniciAdi) || string.IsNullOrWhiteSpace(sifre))
        {
            throw new ArgumentException("Kullanıcı adı ve şifre boş olamaz.");
        }

        string ad = kullaniciAdi.Trim().ToLowerInvariant();
        Kullanici? kullanici = _kullanicilar.TumunuGetir().FirstOrDefault(k => k.KullaniciAdi == ad);

        // Güvenlik: hangisinin yanlış olduğunu söylemiyoruz
        if (kullanici == null || !SifreHasher.Dogrula(sifre, kullanici.SifreHash))
        {
            throw new UnauthorizedAccessException("Kullanıcı adı veya şifre hatalı.");
        }

        if (!kullanici.AktifMi)
        {
            throw new UnauthorizedAccessException("Bu hesap pasif durumdadır.");
        }

        return kullanici;
    }

    public void IlkMuduruOlustur(string sifre)
    {
        if (_kullanicilar.TumunuGetir().Any())
        {
            return;
        }

        _kullanicilar.Ekle(new Kullanici
        {
            AdSoyad = "Sistem Müdürü",
            KullaniciAdi = "mudur",
            SifreHash = SifreHasher.Hashle(sifre),
            Rol = KullaniciRolu.Mudur
        });
    }
}