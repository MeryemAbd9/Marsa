using Marsa.VeriErisim.Enumlar;

namespace Marsa.Arayuz.Kontroller;

/// <summary>
/// Rol ve hesap durumunun ekranda görünen adı ve rengi (üst çubuk, Ayarlar > Kullanıcılar).
/// </summary>
public static class HesapGorunumu
{
    public static string RolAdi(KullaniciRolu rol) => rol switch
    {
        KullaniciRolu.RihtimGozetmeni => "Rıhtım gözetmeni",
        KullaniciRolu.SahaGozetmeni => "Saha gözetmeni",
        KullaniciRolu.SahaSorumlusu => "Saha sorumlusu",
        KullaniciRolu.Maliye => "Maliye",
        KullaniciRolu.Mudur => "Müdür",
        KullaniciRolu.Tuccar => "Tüccar",
        _ => throw new ArgumentException("Kullanıcının rolü tanımlı değil.")
    };

    /// <summary>Durum etiketi. Açık şifre talebi varsa, müdür görsün diye "Şifre talebi" yazar.</summary>
    public static (string Ad, Color Renk) DurumBilgisi(HesapDurumu durum, bool sifreTalebiVar)
    {
        if (sifreTalebiVar && durum == HesapDurumu.Aktif)
        {
            return ("Şifre talebi", Tema.KartTuruncuVurgu);
        }

        return durum switch
        {
            HesapDurumu.Aktif => ("Aktif", Tema.Radar),
            HesapDurumu.Pasif => ("Pasif", Tema.YaziSoluk),
            HesapDurumu.OnayBekliyor => ("Onay bekliyor", Tema.KartTuruncuVurgu),
            HesapDurumu.Reddedildi => ("Reddedildi", Tema.Hata),
            _ => throw new ArgumentException("Hesap durumu tanımlı değil.")
        };
    }
}
