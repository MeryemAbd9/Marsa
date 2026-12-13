namespace Marsa.VeriErisim.Varliklar;

/// <summary>
/// Araçların sahibi olan tüccar. Araç ücretlerini (boşaltma, garaj, ardiye) tüccar öder.
/// </summary>
public class Tuccar
{
    public int Id { get; set; }

    public string AdSoyad { get; set; } = string.Empty;

    public string? Telefon { get; set; }

    public ICollection<Arac> Araclar { get; set; } = new List<Arac>();
}