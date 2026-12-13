using Marsa.VeriErisim.Enumlar;

namespace Marsa.VeriErisim.Varliklar;

/// <summary>
/// Gemiden inen ve sahada bekleyen araç.
/// Ücretler markaya göre değil, ağırlığa göre hesaplanır.
/// </summary>
public class Arac
{
    public int Id { get; set; }

    private string _sasiNo = string.Empty;
    public string SasiNo
    {
        get => _sasiNo;
        set => _sasiNo = value.Trim().ToUpperInvariant();
    }

    public string? Tur { get; set; }

    public string? Renk { get; set; }

    private decimal _agirlikTon;
    public decimal AgirlikTon
    {
        get => _agirlikTon;
        set
        {
            if (value <= 0)
                throw new ArgumentException("Ağırlık sıfırdan büyük olmalıdır.");
            _agirlikTon = value;
        }
    }

    /// <summary>
    /// Gümrük onaylı fatura değeri (USD). Ücret tavanı (değerin yarısı) için kullanılır.
    /// </summary>
    public decimal DegerUsd { get; set; }

    public BosaltmaYontemi BosaltmaYontemi { get; set; }

    public DateTime SahaGirisZamani { get; set; }

    public DateTime? SahaCikisZamani { get; set; }

    public AracDurumu Durum { get; set; } = AracDurumu.Sahada;

    // Hangi gemiyle geldi?
    public int GemiId { get; set; }
    public Gemi Gemi { get; set; } = null!;

    // Kimin aracı?
    public int TuccarId { get; set; }
    public Tuccar Tuccar { get; set; } = null!;
}