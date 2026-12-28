using System.Text.RegularExpressions;

namespace Marsa.IsMantigi.Guvenlik;

/// <summary>
/// Kullanıcı adı, şifre ve Vergi / Kimlik No kuralları. Kayıt formu, müdürün kullanıcı ekleme formu ve
/// tüccar formu aynı kuralları buradan kullanır.
/// </summary>
public static partial class HesapKurallari
{
    /// <summary>Bütün şifreler için en az uzunluk (ilk kurulumdaki müdür şifresi dahil).</summary>
    public const int EnAzSifreUzunlugu = 6;

    public const int EnAzVergiNoHanesi = 5;
    public const int EnFazlaVergiNoHanesi = 20;

    [GeneratedRegex("^[a-z0-9._-]{3,30}$")]
    private static partial Regex KullaniciAdiDeseni();

    /// <summary>
    /// Kullanıcı adını küçük harfe çevirip kontrol eder: 3-30 karakter; harf (Türkçe karaktersiz), rakam, nokta, tire, alt çizgi.
    /// </summary>
    public static string KullaniciAdiDuzenle(string? kullaniciAdi)
    {
        string ad = (kullaniciAdi ?? "").Trim().ToLowerInvariant();
        if (!KullaniciAdiDeseni().IsMatch(ad))
        {
            throw new ArgumentException("Kullanıcı adı 3-30 karakter olmalı; sadece harf (ı, ş, ğ, ü, ö, ç olmadan), " +
                                        "rakam, nokta, tire ve alt çizgi içerebilir. Örnek: ahmet.yilmaz");
        }
        return ad;
    }

    /// <summary>Şifre kuralına uymuyorsa anlaşılır mesajla durdurur.</summary>
    public static void SifreKontrol(string? sifre)
    {
        if (string.IsNullOrWhiteSpace(sifre) || sifre.Length < EnAzSifreUzunlugu)
        {
            throw new ArgumentException($"Şifre en az {EnAzSifreUzunlugu} karakter olmalıdır.");
        }
    }

    /// <summary>Şifre kurala uymalı ve iki kez aynı yazılmalı.</summary>
    public static void SifreKontrol(string? sifre, string? sifreTekrar)
    {
        SifreKontrol(sifre);
        if (sifre != sifreTekrar)
        {
            throw new ArgumentException("Şifreler aynı değil.");
        }
    }

    /// <summary>
    /// Vergi / Kimlik No'yu düzenler: boşluklar atılır; boşsa null döner.
    /// Doluysa sadece rakam ve 5-20 hane olmalı (başka ülkelerin numaraları da sığsın diye geniş aralık).
    /// </summary>
    public static string? VergiNoDuzenle(string? vergiNo)
    {
        string no = (vergiNo ?? "").Replace(" ", "").Trim();
        if (no.Length == 0)
        {
            return null;
        }
        if (!no.All(char.IsAsciiDigit) || no.Length < EnAzVergiNoHanesi || no.Length > EnFazlaVergiNoHanesi)
        {
            throw new ArgumentException(
                $"Vergi / Kimlik No sadece rakamlardan oluşmalı ve {EnAzVergiNoHanesi}-{EnFazlaVergiNoHanesi} hane olmalıdır.");
        }
        return no;
    }
}
