using Marsa.VeriErisim.Enumlar;

namespace Marsa.IsMantigi.Guvenlik;

/// <summary>
/// Gemi işlemlerini hangi rolün yapabileceğini belirler. Servisler işlemden önce buradan kontrol eder.
/// </summary>
public static class YetkiKontrolu
{
    public static bool GemileriGorebilir(KullaniciRolu rol) =>
        rol is KullaniciRolu.RihtimGozetmeni or KullaniciRolu.SahaSorumlusu or KullaniciRolu.Mudur;

    /// <summary>Gemi kaydı, düzeltme, boşaltma bitişi, ayrılış ve acente ekleme.</summary>
    public static bool GemiKaydiYapabilir(KullaniciRolu rol) =>
        rol is KullaniciRolu.RihtimGozetmeni or KullaniciRolu.Mudur;

    /// <summary>Ödeme talebi çıkarma ve iptal etme.</summary>
    public static bool TalepCikarabilir(KullaniciRolu rol) =>
        rol is KullaniciRolu.SahaSorumlusu or KullaniciRolu.Mudur;

    /// <summary>İzin yoksa işlemi durdurur.</summary>
    public static void Dogrula(bool izinliMi)
    {
        if (!izinliMi)
        {
            throw new UnauthorizedAccessException("Bu işlem için yetkiniz yok.");
        }
    }
}
