using Marsa.IsMantigi;
using Marsa.IsMantigi.Guvenlik;
using Marsa.VeriErisim.Varliklar;

namespace Marsa.Arayuz.DxEkranlar;

/// <summary>
/// AnaForm'un DevExpress kullanan sayfaları aldığı tek yer (Ücretler; sonra Araçlar ve Raporlar).
/// DevExpress kaldırılırsa DxEkranlar klasörü ve AnaForm'daki bu sınıfı kullanan satırlar silinir.
/// </summary>
public static class DxSayfalari
{
    /// <summary>Rolün menüsünde "Ücretler" varsa sayfayı kurar, yoksa null verir.</summary>
    public static UcretlerSayfasi? UcretlerSayfasiOlustur(ServisKurulumu servisler, Kullanici kullanici)
    {
        if (!MenuYetkileri.SayfalariGetir(kullanici.Rol).Contains(MenuSayfasi.Ucretler))
        {
            return null;
        }
        return new UcretlerSayfasi(servisler, kullanici);
    }
}
