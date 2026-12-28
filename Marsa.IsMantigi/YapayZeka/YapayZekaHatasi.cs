namespace Marsa.IsMantigi.YapayZeka;

/// <summary>
/// Yapay zekâ servisi kullanılamadığında (anahtar yok, internet yok, kota doldu, Ollama kapalı...) fırlatılır.
/// Mesajı kullanıcıya olduğu gibi gösterilebilir; içinde API anahtarı asla bulunmaz.
/// </summary>
public class YapayZekaHatasi : Exception
{
    public YapayZekaHatasi(string mesaj) : base(mesaj)
    {
    }
}
