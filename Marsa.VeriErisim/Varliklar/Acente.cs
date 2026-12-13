namespace Marsa.VeriErisim.Varliklar;

/// <summary>
/// Gemi acentesi. Rıhtım ücretini acente öder.
/// </summary>
public class Acente
{
    public int Id { get; set; }

    public string Ad { get; set; } = string.Empty;

    public string? Telefon { get; set; }

    public ICollection<Gemi> Gemiler { get; set; } = new List<Gemi>();
}