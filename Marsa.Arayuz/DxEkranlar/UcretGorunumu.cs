using System.Globalization;
using Marsa.Arayuz.Kontroller;
using Marsa.IsMantigi.Servisler;
using Marsa.VeriErisim.Enumlar;

namespace Marsa.Arayuz.DxEkranlar;

/// <summary>
/// Ücretler ekranında yazıların ve renklerin tek yerden gelmesi: durum etiketi, ücret türü, para ve tarih biçimi.
/// </summary>
public static class UcretGorunumu
{
    public static readonly CultureInfo Turkce = CultureInfo.GetCultureInfo("tr-TR");

    /// <summary>Durum etiketinin yazısı ve rengi. Renkler ana sayfadaki "Son işlemler" ile aynıdır.</summary>
    public static (string Ad, Color Renk) DurumBilgisi(OdemeTalebiDurumu durum, bool suresiDoldu)
    {
        if (durum == OdemeTalebiDurumu.Bekliyor && suresiDoldu)
        {
            return ("Süresi doldu", Tema.Hata);
        }

        return durum switch
        {
            OdemeTalebiDurumu.Bekliyor => ("Bekliyor", Tema.KartTuruncuVurgu),
            OdemeTalebiDurumu.Odendi => ("Ödendi", Tema.Radar),
            OdemeTalebiDurumu.IptalEdildi => ("İptal edildi", Tema.YaziSoluk),
            _ => throw new ArgumentException("Talep durumu tanımlı değil.")
        };
    }

    public static string TurAdi(TalepTuru tur) => tur == TalepTuru.Arac ? "Araç" : "Gemi";

    public static string UcretTuruAdi(UcretTuru tur) => tur switch
    {
        UcretTuru.Bosaltma => "Boşaltma",
        UcretTuru.Garaj => "Garaj",
        UcretTuru.Ardiye => "Ardiye",
        UcretTuru.Rihtim => "Rıhtım",
        UcretTuru.TavanIndirimi => "Tavan indirimi",
        _ => tur.ToString()
    };

    public static string Para(decimal tutar) => tutar.ToString("N2", Turkce) + " USD";

    public static string Tarih(DateTime zaman) => zaman.ToString("dd.MM.yyyy HH:mm", Turkce);

    /// <summary>Saatsiz tarih (rapor aralıkları için).</summary>
    public static string Gun(DateTime gun) => gun.ToString("dd.MM.yyyy", Turkce);

    /// <summary>"01.12.2026 – 27.12.2026"; tek günse sadece o gün.</summary>
    public static string Aralik(DateTime baslangic, DateTime bitis) =>
        baslangic.Date == bitis.Date ? Gun(baslangic) : $"{Gun(baslangic)} – {Gun(bitis)}";

    /// <summary>Büyük/küçük harf ve Türkçe harf farkı gözetmeden "içinde geçiyor mu?"</summary>
    public static bool IcindeGeciyor(string? metin, string aranan) =>
        metin != null && Turkce.CompareInfo.IndexOf(metin, aranan, CompareOptions.IgnoreCase) >= 0;
}
