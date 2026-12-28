namespace Marsa.VeriErisim.Varliklar;

/// <summary>
/// Araçların sahibi olan tüccar. Araç ücretlerini (boşaltma, garaj, ardiye) tüccar öder.
/// </summary>
public class Tuccar
{
    public int Id { get; set; }

    public string AdSoyad { get; set; } = string.Empty;

    public string? Telefon { get; set; }

    /// <summary>
    /// Vergi / Kimlik No: sadece rakam, 5-20 hane (başka ülkelerin numaraları da sığsın diye).
    /// İsteğe bağlı (araç formundan açılan eski kayıtlarda yok); doldurulmuşsa benzersizdir.
    /// </summary>
    public string? VergiKimlikNo { get; set; }

    public ICollection<Arac> Araclar { get; set; } = new List<Arac>();
}
