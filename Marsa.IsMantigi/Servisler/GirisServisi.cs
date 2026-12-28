using Marsa.IsMantigi.Guvenlik;
using Marsa.VeriErisim.Depolar;
using Marsa.VeriErisim.Enumlar;
using Marsa.VeriErisim.Varliklar;

namespace Marsa.IsMantigi.Servisler;

/// <summary>
/// Kullanıcı girişi ve ilk müdür hesabının oluşturulması (ilk kurulum).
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

        // Durum mesajı sadece şifre doğruysa söylenir (yanlış şifreyle hesabın durumu öğrenilemesin)
        switch (kullanici.Durum)
        {
            case HesapDurumu.Aktif:
                break;
            case HesapDurumu.OnayBekliyor:
                throw new UnauthorizedAccessException("Hesabınız müdür onayı bekliyor. Onaylandıktan sonra giriş yapabilirsiniz.");
            case HesapDurumu.Reddedildi:
                throw new UnauthorizedAccessException("Kayıt başvurunuz onaylanmadı. Liman yönetimiyle iletişime geçin.");
            default:
                throw new UnauthorizedAccessException("Bu hesap pasif durumdadır.");
        }

        // Kullanıcı şifresini hatırlayıp girdiyse açık "Şifremi unuttum" talebi kapanır
        if (kullanici.SifreTalebiZamani != null)
        {
            kullanici.SifreTalebiZamani = null;
            _kullanicilar.Guncelle(kullanici);
        }

        return kullanici;
    }

    /// <summary>İlk müdür hesabının kullanıcı adı.</summary>
    public const string IlkMudurKullaniciAdi = "mudur";

    /// <summary>Hiç kullanıcı yoksa true: uygulama giriş ekranından önce "İlk kurulum" penceresini açar.</summary>
    public bool IlkKurulumGerekliMi() => !_kullanicilar.TumunuGetir().Any();

    /// <summary>
    /// Geliştirme bilgisayarı için: MARSA_ILK_SIFRE ortam değişkeniyle, hiç kullanıcı yoksa sessizce müdür oluşturur.
    /// Kullanıcı varsa hiçbir şey yapmaz.
    /// </summary>
    public void IlkMuduruOlustur(string sifre)
    {
        if (!IlkKurulumGerekliMi())
        {
            return;
        }
        MuduruEkle(sifre);
    }

    /// <summary>
    /// "İlk kurulum" penceresinden: şifre iki kez yazılır. Şifreler aynı olmalı ve şifre kuralına uymalı.
    /// Kullanıcı zaten varsa (kurulum yapılmışsa) kimse bu yolla müdür hesabı açamaz.
    /// </summary>
    public void IlkMuduruKaydet(string sifre, string sifreTekrar)
    {
        if (!IlkKurulumGerekliMi())
        {
            throw new InvalidOperationException("İlk kurulum daha önce yapılmış.");
        }
        KullaniciServisi.SifreKontrol(sifre);
        if (sifre != sifreTekrar)
        {
            throw new ArgumentException("Şifreler aynı değil.");
        }
        MuduruEkle(sifre);
    }

    private void MuduruEkle(string sifre)
    {
        _kullanicilar.Ekle(new Kullanici
        {
            AdSoyad = "Sistem Müdürü",
            KullaniciAdi = IlkMudurKullaniciAdi,
            SifreHash = SifreHasher.Hashle(sifre),
            Rol = KullaniciRolu.Mudur
        });
    }
}