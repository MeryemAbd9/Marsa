using Marsa.IsMantigi.YapayZeka;

namespace Marsa.Testler;

/// <summary>
/// Testlerde gerçek yapay zekâ yerine kullanılır: kendisine gönderilen talimatı ve mesajları saklar,
/// sabit bir cevap döndürür veya istenirse YapayZekaHatasi fırlatır. Ağa çıkmaz.
/// </summary>
public class SahteYapayZekaIstemcisi : IYapayZekaIstemcisi
{
    public string Ad => "Sahte yapay zekâ";

    /// <summary>Son çağrıdaki sistem talimatı (içinde VERİ bölümü var).</summary>
    public string SonTalimat { get; private set; } = string.Empty;

    /// <summary>Son çağrıda gönderilen sohbet mesajları.</summary>
    public List<SohbetMesaji> SonMesajlar { get; private set; } = [];

    public int CagriSayisi { get; private set; }

    /// <summary>Doluysa cevap yerine bu mesajla YapayZekaHatasi fırlatılır.</summary>
    public string? Hata { get; set; }

    public Task<string> CevapAlAsync(string sistemTalimati, IReadOnlyList<SohbetMesaji> mesajlar,
        CancellationToken iptal = default)
    {
        CagriSayisi++;
        SonTalimat = sistemTalimati;
        SonMesajlar = mesajlar.ToList();

        if (Hata != null)
        {
            throw new YapayZekaHatasi(Hata);
        }
        return Task.FromResult("Sahte cevap");
    }
}
