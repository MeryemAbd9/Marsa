using System.Security.Cryptography;

namespace Marsa.IsMantigi.Guvenlik;

/// <summary>
/// Müdürün kullanıcıya ileteceği rastgele geçici şifre. Müdür kullanıcının gerçek şifresini hiç bilmez:
/// geçici şifreyle giren kullanıcı, programa girmeden önce kendi şifresini belirler.
/// </summary>
public static class GeciciSifre
{
    public const int Uzunluk = 10;

    // Karışabilecek karakterler yok (0/O, 1/l/I): telefonda okunurken yanlış anlaşılmasın
    private const string Karakterler = "ABCDEFGHJKMNPQRSTUVWXYZabcdefghjkmnpqrstuvwxyz23456789";

    /// <summary>Kriptografik rastgele sayıyla (tahmin edilemez) şifre üretir.</summary>
    public static string Uret()
    {
        var harfler = new char[Uzunluk];
        for (int i = 0; i < Uzunluk; i++)
        {
            harfler[i] = Karakterler[RandomNumberGenerator.GetInt32(Karakterler.Length)];
        }
        return new string(harfler);
    }
}
