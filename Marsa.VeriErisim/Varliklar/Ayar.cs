namespace Marsa.VeriErisim.Varliklar;

/// <summary>
/// Hesaplama kurallarındaki sayılar (muafiyet günü, çarpanlar, mühlet vb.).
/// Kodda sabit yazılmaz; değişirse sadece bu tablo güncellenir.
/// </summary>
public class Ayar
{
    public int Id { get; set; }

    /// <summary>
    /// Ayarın benzersiz adı, örneğin "MuafiyetGunu".
    /// </summary>
    public string Anahtar { get; set; } = string.Empty;

    public decimal Deger { get; set; }

    public string? Aciklama { get; set; }
}