using Marsa.IsMantigi.Guvenlik;
using Marsa.VeriErisim.Depolar;
using Marsa.VeriErisim.Enumlar;
using Marsa.VeriErisim.Varliklar;

namespace Marsa.IsMantigi.Servisler;

/// <summary>
/// Kullanıcı ekleme, şifre değiştirme ve hesap aktifliği.
/// </summary>
public class KullaniciServisi
{
    /// <summary>Bütün şifreler için en az uzunluk (ilk kurulumdaki müdür şifresi dahil).</summary>
    public const int EnAzSifreUzunlugu = 6;

    private readonly IRepository<Kullanici> _kullanicilar;

    public KullaniciServisi(IRepository<Kullanici> kullanicilar)
    {
        _kullanicilar = kullanicilar;
    }

    public Kullanici Ekle(Kullanici yapan, string adSoyad, string kullaniciAdi, string sifre, KullaniciRolu rol, int? tuccarId)
    {
        MudurMu(yapan);

        if (string.IsNullOrWhiteSpace(adSoyad) || string.IsNullOrWhiteSpace(kullaniciAdi))
        {
            throw new ArgumentException("Ad soyad ve kullanıcı adı boş olamaz.");
        }
        SifreKontrol(sifre);

        if (rol == KullaniciRolu.Tuccar && tuccarId == null)
        {
            throw new ArgumentException("Tüccar hesabı bir tüccara bağlanmalıdır.");
        }

        string ad = kullaniciAdi.Trim().ToLowerInvariant();

        if (_kullanicilar.TumunuGetir().Any(k => k.KullaniciAdi == ad))
        {
            throw new InvalidOperationException("Bu kullanıcı adı zaten kullanılıyor.");
        }

        var kullanici = new Kullanici
        {
            AdSoyad = adSoyad.Trim(),
            KullaniciAdi = ad,
            SifreHash = SifreHasher.Hashle(sifre),
            Rol = rol,
            TuccarId = rol == KullaniciRolu.Tuccar ? tuccarId : null
        };

        _kullanicilar.Ekle(kullanici);
        return kullanici;
    }

    public void SifreDegistir(Kullanici kullanici, string eskiSifre, string yeniSifre)
    {
        if (!SifreHasher.Dogrula(eskiSifre, kullanici.SifreHash))
        {
            throw new UnauthorizedAccessException("Mevcut şifre hatalı.");
        }
        SifreKontrol(yeniSifre);

        kullanici.SifreHash = SifreHasher.Hashle(yeniSifre);
        _kullanicilar.Guncelle(kullanici);
    }

    public void AktiflikDegistir(Kullanici yapan, Kullanici hedef, bool aktif)
    {
        MudurMu(yapan);

        if (yapan.Id == hedef.Id)
        {
            throw new InvalidOperationException("Kendi hesabınızı pasif yapamazsınız.");
        }

        hedef.AktifMi = aktif;
        _kullanicilar.Guncelle(hedef);
    }

    public List<Kullanici> Kullanicilar()
    {
        return _kullanicilar.TumunuGetir().OrderBy(k => k.AdSoyad).ToList();
    }

    private static void MudurMu(Kullanici kullanici)
    {
        if (kullanici.Rol != KullaniciRolu.Mudur)
        {
            throw new UnauthorizedAccessException("Bu işlemi sadece müdür yapabilir.");
        }
    }

    /// <summary>Şifre kuralına uymuyorsa anlaşılır mesajla durdurur.</summary>
    public static void SifreKontrol(string sifre)
    {
        if (string.IsNullOrWhiteSpace(sifre) || sifre.Length < EnAzSifreUzunlugu)
        {
            throw new ArgumentException($"Şifre en az {EnAzSifreUzunlugu} karakter olmalıdır.");
        }
    }
}