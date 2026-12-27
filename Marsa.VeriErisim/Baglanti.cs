namespace Marsa.VeriErisim;

/// <summary>
/// Veritabanı bağlantı cümlesinin tek kaynağı.
/// MARSA_BAGLANTI ortam değişkeni varsa o kullanılır (geliştirme bilgisayarı).
/// Yoksa şifresiz LocalDB varsayılanı kullanılır (setup ile kurulan bilgisayar).
/// Varsayılanda şifre veya sunucu adresi yoktur; Windows hesabıyla bağlanır (CLAUDE.md'deki istisna).
/// </summary>
public static class Baglanti
{
    /// <summary>Bağlantı cümlesinin okunduğu Windows ortam değişkeni.</summary>
    public const string OrtamDegiskeni = "MARSA_BAGLANTI";

    /// <summary>
    /// Bilgisayardaki LocalDB'de MarsaDb. İlk açılışta LocalDB'nin başlaması uzun sürebildiği için
    /// bağlantı bekleme süresi 60 saniyedir.
    /// </summary>
    public const string VarsayilanLocalDb =
        @"Server=(localdb)\MSSQLLocalDB;Database=MarsaDb;Trusted_Connection=True;TrustServerCertificate=True;Connect Timeout=60";

    /// <summary>Ortam değişkenine bakarak kullanılacak bağlantı cümlesini verir.</summary>
    public static string Getir() => Sec(Environment.GetEnvironmentVariable(OrtamDegiskeni));

    /// <summary>Ortam değişkeninin değeri doluysa o, boşsa varsayılan LocalDB.</summary>
    public static string Sec(string? ortamDegeri) =>
        string.IsNullOrWhiteSpace(ortamDegeri) ? VarsayilanLocalDb : ortamDegeri.Trim();
}
