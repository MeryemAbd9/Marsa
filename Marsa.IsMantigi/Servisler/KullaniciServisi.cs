using Marsa.IsMantigi.Guvenlik;
using Marsa.VeriErisim.Depolar;
using Marsa.VeriErisim.Enumlar;
using Marsa.VeriErisim.Varliklar;

namespace Marsa.IsMantigi.Servisler;

/// <summary>Müdürün eklediği hesap ve ekranda bir kez gösterilecek geçici şifresi.</summary>
public record YeniKullaniciSonucu(Kullanici Kullanici, string GeciciSifre);

/// <summary>
/// Kullanıcı hesapları: müdürün kullanıcı eklemesi, kayıt başvurularını ve şifre taleplerini onaylaması,
/// aktif/pasif yapma, şifre sıfırlama ve kullanıcının kendi şifresini belirlemesi. Hesaplar silinmez.
/// Müdür kullanıcının gerçek şifresini hiç bilmez: program geçici şifre üretir, kullanıcı ilk girişte değiştirir.
/// </summary>
public class KullaniciServisi
{
    /// <summary>Bütün şifreler için en az uzunluk (ilk kurulumdaki müdür şifresi dahil).</summary>
    public const int EnAzSifreUzunlugu = HesapKurallari.EnAzSifreUzunlugu;

    private readonly IRepository<Kullanici> _kullanicilar;
    private readonly IRepository<Tuccar> _tuccarlar;

    public KullaniciServisi(IRepository<Kullanici> kullanicilar, IRepository<Tuccar> tuccarlar)
    {
        _kullanicilar = kullanicilar;
        _tuccarlar = tuccarlar;
    }

    /// <summary>
    /// Müdür yeni kullanıcı ekler (çalışan veya tüccar). Şifreyi program üretir; kullanıcı ilk girişte değiştirir.
    /// Rol Tüccar ise kayıtlı bir tüccara bağlanmalıdır.
    /// </summary>
    public YeniKullaniciSonucu Ekle(Kullanici yapan, string adSoyad, string kullaniciAdi, KullaniciRolu rol, int? tuccarId)
    {
        MudurMu(yapan);

        if (string.IsNullOrWhiteSpace(adSoyad))
        {
            throw new ArgumentException("Ad soyad boş olamaz.");
        }
        string ad = HesapKurallari.KullaniciAdiDuzenle(kullaniciAdi);
        if (!Enum.IsDefined(rol))
        {
            throw new ArgumentException("Rol seçin.");
        }
        if (rol == KullaniciRolu.Tuccar && (tuccarId == null || _tuccarlar.IdIleGetir(tuccarId.Value) == null))
        {
            throw new ArgumentException("Tüccar hesabı kayıtlı bir tüccara bağlanmalıdır.");
        }
        KullaniciAdiBosMu(ad);

        string geciciSifre = GeciciSifre.Uret();
        var kullanici = new Kullanici
        {
            AdSoyad = adSoyad.Trim(),
            KullaniciAdi = ad,
            SifreHash = SifreHasher.Hashle(geciciSifre),
            Rol = rol,
            Durum = HesapDurumu.Aktif,
            SifreDegistirmeli = true,
            TuccarId = rol == KullaniciRolu.Tuccar ? tuccarId : null
        };

        _kullanicilar.Ekle(kullanici);
        return new YeniKullaniciSonucu(kullanici, geciciSifre);
    }

    /// <summary>Kullanıcı mevcut şifresini bilerek değiştirir.</summary>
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

    /// <summary>
    /// Geçici şifreyle giren kullanıcı programa girmeden önce kendi şifresini iki kez yazar.
    /// Yeni şifre geçici şifreyle aynı olamaz.
    /// </summary>
    public void YeniSifreBelirle(Kullanici kullanici, string yeniSifre, string yeniSifreTekrar)
    {
        if (!kullanici.SifreDegistirmeli)
        {
            throw new InvalidOperationException("Bu hesabın şifresini değiştirmesi gerekmiyor.");
        }
        HesapKurallari.SifreKontrol(yeniSifre, yeniSifreTekrar);
        if (SifreHasher.Dogrula(yeniSifre, kullanici.SifreHash))
        {
            throw new ArgumentException("Yeni şifre, geçici şifreyle aynı olamaz.");
        }

        kullanici.SifreHash = SifreHasher.Hashle(yeniSifre);
        kullanici.SifreDegistirmeli = false;
        _kullanicilar.Guncelle(kullanici);
    }

    /// <summary>Aktif hesabı pasif, pasif hesabı aktif yapar. Onay bekleyen ve reddedilen başvurular burada değişmez.</summary>
    public void AktiflikDegistir(Kullanici yapan, int hedefId, bool aktif)
    {
        MudurMu(yapan);
        Kullanici hedef = Getir(hedefId);

        if (yapan.Id == hedef.Id)
        {
            throw new InvalidOperationException("Kendi hesabınızı pasif yapamazsınız.");
        }
        if (hedef.Durum is not (HesapDurumu.Aktif or HesapDurumu.Pasif))
        {
            throw new InvalidOperationException("Kayıt başvurusu önce onaylanmalı veya reddedilmelidir.");
        }

        hedef.Durum = aktif ? HesapDurumu.Aktif : HesapDurumu.Pasif;
        _kullanicilar.Guncelle(hedef);
    }

    /// <summary>Tüccarın kendi kayıt başvurusunu onaylar; hesap giriş yapabilir hale gelir.</summary>
    public void BasvuruyuOnayla(Kullanici yapan, int hedefId)
    {
        Kullanici hedef = BekleyenBasvuru(yapan, hedefId);
        hedef.Durum = HesapDurumu.Aktif;
        _kullanicilar.Guncelle(hedef);
    }

    /// <summary>Kayıt başvurusunu reddeder. Hesap silinmez; "Reddedildi" olarak kalır ve giriş yapamaz.</summary>
    public void BasvuruyuReddet(Kullanici yapan, int hedefId)
    {
        Kullanici hedef = BekleyenBasvuru(yapan, hedefId);
        hedef.Durum = HesapDurumu.Reddedildi;
        _kullanicilar.Guncelle(hedef);
    }

    /// <summary>
    /// Müdür bir kullanıcının şifresini sıfırlar (listedeki "Şifre sıfırla" veya şifre talebini onaylama).
    /// Program geçici şifre üretir ve sadece bir kez döndürür; açık şifre talebi kapanır.
    /// </summary>
    public string SifreSifirla(Kullanici yapan, int hedefId)
    {
        MudurMu(yapan);
        Kullanici hedef = Getir(hedefId);

        if (yapan.Id == hedef.Id)
        {
            throw new InvalidOperationException("Kendi şifrenizi buradan sıfırlayamazsınız.");
        }
        if (hedef.Durum is not (HesapDurumu.Aktif or HesapDurumu.Pasif))
        {
            throw new InvalidOperationException("Onaylanmamış başvurunun şifresi sıfırlanamaz.");
        }

        string geciciSifre = GeciciSifre.Uret();
        hedef.SifreHash = SifreHasher.Hashle(geciciSifre);
        hedef.SifreDegistirmeli = true;
        hedef.SifreTalebiZamani = null;
        _kullanicilar.Guncelle(hedef);
        return geciciSifre;
    }

    /// <summary>"Şifremi unuttum" talebini onaylar: geçici şifre üretilir (SifreSifirla ile aynı).</summary>
    public string SifreTalebiniOnayla(Kullanici yapan, int hedefId)
    {
        AcikSifreTalebi(yapan, hedefId);
        return SifreSifirla(yapan, hedefId);
    }

    /// <summary>"Şifremi unuttum" talebini reddeder; şifre değişmez.</summary>
    public void SifreTalebiniReddet(Kullanici yapan, int hedefId)
    {
        Kullanici hedef = AcikSifreTalebi(yapan, hedefId);
        hedef.SifreTalebiZamani = null;
        _kullanicilar.Guncelle(hedef);
    }

    /// <summary>Müdürün bakması gereken iş sayısı: onay bekleyen kayıt başvuruları + açık şifre talepleri.</summary>
    public int BekleyenIslemSayisi(Kullanici yapan)
    {
        MudurMu(yapan);
        return _kullanicilar.TumunuGetir().Count(k => k.Durum == HesapDurumu.OnayBekliyor || k.SifreTalebiZamani != null);
    }

    public List<Kullanici> Kullanicilar()
    {
        return _kullanicilar.TumunuGetir().OrderBy(k => k.AdSoyad).ToList();
    }

    /// <summary>Şifre kuralına uymuyorsa anlaşılır mesajla durdurur.</summary>
    public static void SifreKontrol(string sifre) => HesapKurallari.SifreKontrol(sifre);

    private Kullanici Getir(int id) =>
        _kullanicilar.IdIleGetir(id) ?? throw new InvalidOperationException("Kullanıcı bulunamadı.");

    private Kullanici BekleyenBasvuru(Kullanici yapan, int hedefId)
    {
        MudurMu(yapan);
        Kullanici hedef = Getir(hedefId);
        if (hedef.Durum != HesapDurumu.OnayBekliyor)
        {
            throw new InvalidOperationException("Bu hesap onay beklemiyor.");
        }
        return hedef;
    }

    private Kullanici AcikSifreTalebi(Kullanici yapan, int hedefId)
    {
        MudurMu(yapan);
        Kullanici hedef = Getir(hedefId);
        if (hedef.SifreTalebiZamani == null)
        {
            throw new InvalidOperationException("Bu kullanıcının açık şifre talebi yok.");
        }
        return hedef;
    }

    private void KullaniciAdiBosMu(string ad)
    {
        if (_kullanicilar.TumunuGetir().Any(k => k.KullaniciAdi == ad))
        {
            throw new InvalidOperationException("Bu kullanıcı adı zaten kullanılıyor.");
        }
    }

    private static void MudurMu(Kullanici kullanici)
    {
        if (kullanici.Rol != KullaniciRolu.Mudur)
        {
            throw new UnauthorizedAccessException("Bu işlemi sadece müdür yapabilir.");
        }
    }
}
