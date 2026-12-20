using Marsa.VeriErisim.Enumlar;

namespace Marsa.IsMantigi.Guvenlik;

/// <summary>
/// Ana ekranın yan menüsündeki sayfalar.
/// </summary>
public enum MenuSayfasi
{
    AnaSayfa = 1,
    Gemiler = 2,
    Islemler = 3,
    Ucretler = 4,
    Raporlar = 5,
    Ayarlar = 6,
    Yardim = 7
}

/// <summary>
/// Hangi rolün hangi menü sayfalarını göreceğini belirler.
/// </summary>
public static class MenuYetkileri
{
    /// <summary>Rolün görebileceği sayfaları menüdeki sırasıyla verir.</summary>
    public static MenuSayfasi[] SayfalariGetir(KullaniciRolu rol)
    {
        return rol switch
        {
            KullaniciRolu.RihtimGozetmeni =>
                [MenuSayfasi.AnaSayfa, MenuSayfasi.Gemiler, MenuSayfasi.Yardim],

            KullaniciRolu.SahaGozetmeni =>
                [MenuSayfasi.AnaSayfa, MenuSayfasi.Islemler, MenuSayfasi.Yardim],

            KullaniciRolu.SahaSorumlusu =>
                [MenuSayfasi.AnaSayfa, MenuSayfasi.Gemiler, MenuSayfasi.Islemler, MenuSayfasi.Ucretler, MenuSayfasi.Yardim],

            KullaniciRolu.Maliye =>
                [MenuSayfasi.AnaSayfa, MenuSayfasi.Ucretler, MenuSayfasi.Raporlar, MenuSayfasi.Yardim],

            // Müdür bütün sayfaları görür
            KullaniciRolu.Mudur => Enum.GetValues<MenuSayfasi>(),

            KullaniciRolu.Tuccar =>
                [MenuSayfasi.AnaSayfa, MenuSayfasi.Islemler, MenuSayfasi.Ucretler, MenuSayfasi.Yardim],

            _ => throw new ArgumentException("Kullanıcının rolü tanımlı değil.")
        };
    }
}
