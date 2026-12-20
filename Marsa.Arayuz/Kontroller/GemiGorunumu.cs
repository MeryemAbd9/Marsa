using Marsa.IsMantigi.Servisler;

namespace Marsa.Arayuz.Kontroller;

/// <summary>
/// Gemi aşamalarının ekranda görünen adı ve rengi.
/// </summary>
public static class GemiGorunumu
{
    public static (string Ad, Color Renk) AsamaBilgisi(GemiAsamasi asama)
    {
        return asama switch
        {
            GemiAsamasi.BosaltmaSuruyor => ("Boşaltılıyor", Tema.KartMaviVurgu),
            GemiAsamasi.TalepGerekli => ("Talep gerekli", Tema.KartMorVurgu),
            GemiAsamasi.OdemeBekliyor => ("Ödeme bekliyor", Tema.KartTuruncuVurgu),
            GemiAsamasi.AyrilisaHazir => ("Ayrılışa hazır", Tema.Radar),
            GemiAsamasi.Ayrildi => ("Ayrıldı", Tema.YaziSoluk),
            _ => throw new ArgumentException("Gemi aşaması tanımlı değil.")
        };
    }
}
