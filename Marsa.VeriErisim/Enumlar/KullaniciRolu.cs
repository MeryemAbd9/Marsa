namespace Marsa.VeriErisim.Enumlar;

/// <summary>
/// Kullanıcının sistemdeki rolü. Her rol sadece kendi ekranlarını görür.
/// </summary>
public enum KullaniciRolu
{
    /// <summary>Gemiyi ve boşaltma bitişini kaydeder.</summary>
    RihtimGozetmeni = 1,

    /// <summary>Araçları sahaya kaydeder ve çıkışlarını yapar.</summary>
    SahaGozetmeni = 2,

    /// <summary>Ödeme talebini çıkarır.</summary>
    SahaSorumlusu = 3,

    /// <summary>Ödemeyi tahsil eder ve makbuz keser.</summary>
    Maliye = 4,

    /// <summary>Tarifeleri, ayarları ve raporları yönetir.</summary>
    Mudur = 5,

    /// <summary>Sadece kendi araçlarını ve taleplerini görür.</summary>
    Tuccar = 6
}