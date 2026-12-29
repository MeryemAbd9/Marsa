using System.Runtime.CompilerServices;
using Marsa.IsMantigi.YapayZeka;

namespace Marsa.Testler;

/// <summary>
/// Testlerde gerçek yapay zekâ yerine kullanılır: kendisine gönderilen talimatı ve mesajları saklar,
/// sabit bir cevap döndürür (akışta kelime kelime) veya istenirse YapayZekaHatasi fırlatır. Ağa çıkmaz.
/// </summary>
public class SahteYapayZekaIstemcisi : IYapayZekaIstemcisi
{
    public string Ad => "Sahte yapay zekâ";

    /// <summary>Son çağrıdaki sistem talimatı (içinde VERİ veya ÖZET bölümü var).</summary>
    public string SonTalimat { get; private set; } = string.Empty;

    /// <summary>Son çağrıda gönderilen sohbet mesajları.</summary>
    public List<SohbetMesaji> SonMesajlar { get; private set; } = [];

    /// <summary>Son akış çağrısındaki cevap uzunluğu sınırı.</summary>
    public int SonEnFazlaParca { get; private set; }

    public int CagriSayisi { get; private set; }

    public int IsitmaSayisi { get; private set; }

    /// <summary>Döndürülecek cevap.</summary>
    public string Cevap { get; set; } = "Sahte cevap";

    /// <summary>Doluysa cevap yerine bu mesajla YapayZekaHatasi fırlatılır.</summary>
    public string? Hata { get; set; }

    public Task<string> CevapAlAsync(string sistemTalimati, IReadOnlyList<SohbetMesaji> mesajlar,
        CancellationToken iptal = default)
    {
        Kaydet(sistemTalimati, mesajlar);
        return Task.FromResult(Cevap);
    }

    public async IAsyncEnumerable<string> AkisAlAsync(string sistemTalimati, IReadOnlyList<SohbetMesaji> mesajlar,
        int enFazlaParca, [EnumeratorCancellation] CancellationToken iptal = default)
    {
        Kaydet(sistemTalimati, mesajlar);
        SonEnFazlaParca = enFazlaParca;

        // Gerçek akış gibi parça parça (boşluklar korunur)
        foreach (string parca in System.Text.RegularExpressions.Regex.Split(Cevap, @"(?<=\s)"))
        {
            await Task.Yield();
            yield return parca;
        }
    }

    public Task IsitAsync(CancellationToken iptal = default)
    {
        IsitmaSayisi++;
        if (Hata != null)
        {
            throw new YapayZekaHatasi(Hata);
        }
        return Task.CompletedTask;
    }

    private void Kaydet(string sistemTalimati, IReadOnlyList<SohbetMesaji> mesajlar)
    {
        CagriSayisi++;
        SonTalimat = sistemTalimati;
        SonMesajlar = mesajlar.ToList();

        if (Hata != null)
        {
            throw new YapayZekaHatasi(Hata);
        }
    }
}
