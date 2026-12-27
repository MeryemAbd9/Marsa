using Marsa.Arayuz.Kontroller;
using Marsa.VeriErisim.Enumlar;

namespace Marsa.Arayuz.DxEkranlar;

/// <summary>
/// İşlemler (Araçlar) ekranında yazıların ve renklerin tek yerden gelmesi: durum etiketi, boşaltma yöntemi, ağırlık.
/// Para ve tarih biçimi Ücretler ekranıyla aynıdır (UcretGorunumu).
/// </summary>
public static class AracGorunumu
{
    /// <summary>Durum etiketinin yazısı ve rengi. 180 günü geçen araç kırmızı "Süresi doldu" görünür.</summary>
    public static (string Ad, Color Renk) DurumBilgisi(AracDurumu durum, bool suresiDoldu)
    {
        if (suresiDoldu)
        {
            return ("Süresi doldu", Tema.Hata);
        }

        return durum switch
        {
            AracDurumu.Sahada => ("Sahada", Tema.KartMaviVurgu),
            AracDurumu.OdemeTalebiCikarildi => ("Talep çıkarıldı", Tema.KartTuruncuVurgu),
            AracDurumu.Odendi => ("Ödendi", Tema.Radar),
            AracDurumu.Cikti => ("Çıktı", Tema.YaziSoluk),
            AracDurumu.LimanaDevredildi => ("Limana devredildi", Tema.KartMorVurgu),
            _ => throw new ArgumentException("Araç durumu tanımlı değil.")
        };
    }

    public static string YontemAdi(BosaltmaYontemi yontem) => yontem switch
    {
        BosaltmaYontemi.KendiMotoruyla => "Kendi motoruyla",
        BosaltmaYontemi.Mekanizmayla => "Mekanizmayla (arızalı)",
        _ => "-"
    };

    /// <summary>"Otomobil / Beyaz"; ikisi de boşsa "-".</summary>
    public static string AracAdi(string? tur, string? renk)
    {
        string metin = string.Join(" / ", new[] { tur, renk }.Where(s => !string.IsNullOrWhiteSpace(s)));
        return metin.Length == 0 ? "-" : metin;
    }

    public static string Ton(decimal agirlik) => agirlik.ToString("0.###", UcretGorunumu.Turkce) + " ton";
}
