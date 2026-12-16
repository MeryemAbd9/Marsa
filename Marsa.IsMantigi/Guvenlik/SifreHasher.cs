using System.Security.Cryptography;

namespace Marsa.IsMantigi.Guvenlik;

/// <summary>
/// Şifreleri tuz (salt) ile hash'ler ve doğrular. Şifrenin kendisi asla saklanmaz.
/// </summary>
public static class SifreHasher
{
    private const int TuzBoyutu = 16;
    private const int HashBoyutu = 32;
    private const int Tekrar = 100_000;

    public static string Hashle(string sifre)
    {
        byte[] tuz = RandomNumberGenerator.GetBytes(TuzBoyutu);
        byte[] hash = Rfc2898DeriveBytes.Pbkdf2(sifre, tuz, Tekrar, HashAlgorithmName.SHA256, HashBoyutu);

        return $"{Tekrar}.{Convert.ToBase64String(tuz)}.{Convert.ToBase64String(hash)}";
    }

    public static bool Dogrula(string sifre, string kayitliHash)
    {
        string[] parcalar = kayitliHash.Split('.');
        if (parcalar.Length != 3)
        {
            return false;
        }

        int tekrar = int.Parse(parcalar[0]);
        byte[] tuz = Convert.FromBase64String(parcalar[1]);
        byte[] beklenen = Convert.FromBase64String(parcalar[2]);

        byte[] hesaplanan = Rfc2898DeriveBytes.Pbkdf2(sifre, tuz, tekrar, HashAlgorithmName.SHA256, beklenen.Length);

        return CryptographicOperations.FixedTimeEquals(hesaplanan, beklenen);
    }
}