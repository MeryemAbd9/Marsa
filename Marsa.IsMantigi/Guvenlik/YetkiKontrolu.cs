using Marsa.VeriErisim.Enumlar;

namespace Marsa.IsMantigi.Guvenlik;

/// <summary>
/// Gemi, araç ve ödeme işlemlerini hangi rolün yapabileceğini belirler. Servisler işlemden önce buradan kontrol eder.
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

    /// <summary>Şasi numarasıyla arama. Tüccar sadece kendi araçlarını görür.</summary>
    public static bool AraclariGorebilir(KullaniciRolu rol) =>
        rol is KullaniciRolu.SahaGozetmeni or KullaniciRolu.SahaSorumlusu or KullaniciRolu.Maliye
            or KullaniciRolu.Mudur or KullaniciRolu.Tuccar;

    /// <summary>Araç kaydı, düzeltme ve çıkış.</summary>
    public static bool AracKaydiYapabilir(KullaniciRolu rol) =>
        rol is KullaniciRolu.SahaGozetmeni or KullaniciRolu.Mudur;

    /// <summary>Ödemeyi tahsil edip makbuz kesme.</summary>
    public static bool OdemeAlabilir(KullaniciRolu rol) =>
        rol is KullaniciRolu.Maliye or KullaniciRolu.Mudur;

    /// <summary>Ödeme talepleri listesi ve detayı. Tüccar sadece kendi taleplerini görür.</summary>
    public static bool UcretleriGorebilir(KullaniciRolu rol) =>
        rol is KullaniciRolu.SahaSorumlusu or KullaniciRolu.Maliye or KullaniciRolu.Mudur or KullaniciRolu.Tuccar;

    /// <summary>Makbuz listesi, önizleme ve PDF. Tüccar sadece kendi makbuzlarını görür.</summary>
    public static bool MakbuzlariGorebilir(KullaniciRolu rol) =>
        rol is KullaniciRolu.Maliye or KullaniciRolu.Mudur or KullaniciRolu.Tuccar;

    /// <summary>Tahsilat raporları (grafik, özet, PDF). Menüdeki "Raporlar" sayfasıyla aynı roller.</summary>
    public static bool RaporlariGorebilir(KullaniciRolu rol) =>
        rol is KullaniciRolu.Maliye or KullaniciRolu.Mudur;

    /// <summary>Yapay zekâ asistanı (sağ alttaki düğme). Tüccar sadece kendi araçlarını sorar.</summary>
    public static bool AsistaniKullanabilir(KullaniciRolu rol) =>
        rol is KullaniciRolu.Tuccar or KullaniciRolu.Mudur;

    /// <summary>Raporlar ekranındaki "YZ ile yorumla" düğmesi.</summary>
    public static bool RaporuYorumlayabilir(KullaniciRolu rol) =>
        rol is KullaniciRolu.Mudur;

    /// <summary>180 günü geçen aracı limana devretme.</summary>
    public static bool LimanaDevredebilir(KullaniciRolu rol) =>
        rol is KullaniciRolu.Mudur;

    /// <summary>Ayarlar ekranı: kullanıcılar, kayıt başvuruları, şifre talepleri, tüccarlar, acenteler, tarifeler.</summary>
    public static bool AyarlariYonetebilir(KullaniciRolu rol) =>
        rol is KullaniciRolu.Mudur;

    /// <summary>Tüccar ve acente kaydını tamamen silmek (sadece hiçbir kayda bağlı değilse).</summary>
    public static bool TanimSilebilir(KullaniciRolu rol) =>
        rol is KullaniciRolu.Mudur;

    /// <summary>İzin yoksa işlemi durdurur.</summary>
    public static void Dogrula(bool izinliMi)
    {
        if (!izinliMi)
        {
            throw new UnauthorizedAccessException("Bu işlem için yetkiniz yok.");
        }
    }
}
