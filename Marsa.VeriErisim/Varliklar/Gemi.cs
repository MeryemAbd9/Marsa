namespace Marsa.VeriErisim.Varliklar;

/// <summary>
/// Limana gelen araç gemisi (Ro-Ro).
/// </summary>
public class Gemi
{
    public int Id { get; set; }

    public string Ad { get; set; } = string.Empty;

    public string SeferNo { get; set; } = string.Empty;

    /// <summary>
    /// Geminin boş ağırlığı (ton). Rıhtım ücreti bununla hesaplanır.
    /// </summary>
    public decimal BosAgirlikTon { get; set; }

    public DateTime YanasmaZamani { get; set; }

    public DateTime? BosaltmaBitisZamani { get; set; }

    public DateTime? AyrilisZamani { get; set; }

    // Hangi rıhtımda?
    public int RihtimId { get; set; }
    public Rihtim Rihtim { get; set; } = null!;

    // Acentesi kim?
    public int AcenteId { get; set; }
    public Acente Acente { get; set; } = null!;

    // Bu gemiden inen araçlar
    public ICollection<Arac> Araclar { get; set; } = new List<Arac>();
}