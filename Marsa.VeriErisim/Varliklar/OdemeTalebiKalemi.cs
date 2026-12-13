using Marsa.VeriErisim.Enumlar;

namespace Marsa.VeriErisim.Varliklar;

/// <summary>
/// Ödeme talebindeki tek bir satır (örneğin: "Araç X, ardiye, 10 gün, 27.60 USD").
/// </summary>
public class OdemeTalebiKalemi
{
    public int Id { get; set; }

    public int OdemeTalebiId { get; set; }
    public OdemeTalebi OdemeTalebi { get; set; } = null!;

    /// <summary>
    /// Rıhtım ücretinde araç olmadığı için boş olabilir.
    /// </summary>
    public int? AracId { get; set; }
    public Arac? Arac { get; set; }

    public UcretTuru UcretTuru { get; set; }

    public string Aciklama { get; set; } = string.Empty;

    /// <summary>
    /// Gün sayısı (ardiye, rıhtım) veya 1 (boşaltma, garaj).
    /// </summary>
    public int Miktar { get; set; }

    public decimal BirimFiyatUsd { get; set; }

    public decimal TutarUsd { get; set; }
}