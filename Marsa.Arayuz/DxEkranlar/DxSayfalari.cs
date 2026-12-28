using Marsa.IsMantigi;
using Marsa.IsMantigi.Guvenlik;
using Marsa.VeriErisim.Varliklar;

namespace Marsa.Arayuz.DxEkranlar;

/// <summary>
/// AnaForm'un DevExpress kullanan sayfaları aldığı tek yer (İşlemler, Ücretler, Raporlar, Ayarlar).
/// DevExpress kaldırılırsa DxEkranlar klasörü ve AnaForm'daki bu sınıfı kullanan satırlar silinir.
/// </summary>
public static class DxSayfalari
{
    /// <summary>Rolün menüsünde "İşlemler" varsa (araçlar) sayfayı kurar, yoksa null verir.</summary>
    public static IslemlerSayfasi? IslemlerSayfasiOlustur(ServisKurulumu servisler, Kullanici kullanici)
    {
        if (!MenuYetkileri.SayfalariGetir(kullanici.Rol).Contains(MenuSayfasi.Islemler))
        {
            return null;
        }
        return new IslemlerSayfasi(servisler, kullanici);
    }

    /// <summary>Rolün menüsünde "Ücretler" varsa sayfayı kurar, yoksa null verir.</summary>
    public static UcretlerSayfasi? UcretlerSayfasiOlustur(ServisKurulumu servisler, Kullanici kullanici)
    {
        if (!MenuYetkileri.SayfalariGetir(kullanici.Rol).Contains(MenuSayfasi.Ucretler))
        {
            return null;
        }
        return new UcretlerSayfasi(servisler, kullanici);
    }

    /// <summary>Rolün menüsünde "Raporlar" varsa (Maliye, Müdür) sayfayı kurar, yoksa null verir.</summary>
    public static RaporlarSayfasi? RaporlarSayfasiOlustur(ServisKurulumu servisler, Kullanici kullanici)
    {
        if (!MenuYetkileri.SayfalariGetir(kullanici.Rol).Contains(MenuSayfasi.Raporlar))
        {
            return null;
        }
        return new RaporlarSayfasi(servisler, kullanici);
    }

    /// <summary>Rolün menüsünde "Ayarlar" varsa ve ayarları yönetebiliyorsa (sadece Müdür) sayfayı kurar, yoksa null verir.</summary>
    public static AyarlarSayfasi? AyarlarSayfasiOlustur(ServisKurulumu servisler, Kullanici kullanici)
    {
        if (!MenuYetkileri.SayfalariGetir(kullanici.Rol).Contains(MenuSayfasi.Ayarlar)
            || !YetkiKontrolu.AyarlariYonetebilir(kullanici.Rol))
        {
            return null;
        }
        return new AyarlarSayfasi(servisler, kullanici);
    }
}
