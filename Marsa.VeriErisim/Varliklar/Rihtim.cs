namespace Marsa.VeriErisim.Varliklar;

/// <summary>
/// Limandaki rıhtımı temsil eder (örneğin 9 ve 14 numaralı rıhtımlar).
/// </summary>
public class Rihtim
{
    public int Id { get; set; }

    public int Numara { get; set; }
    
    public ICollection<Gemi> Gemiler { get; set; } = new List<Gemi>();
}