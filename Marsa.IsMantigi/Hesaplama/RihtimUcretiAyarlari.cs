namespace Marsa.IsMantigi.Hesaplama;

/// <summary>
/// Rıhtım ücreti kuralları (Ayar tablosundan gelir).
/// </summary>
public class RihtimUcretiAyarlari
{
    public decimal TonBasinaGunlukUcret { get; set; }
    public int MuhletSaat { get; set; }
    public decimal MuzaafCarpani { get; set; }
    public decimal TripleCarpani { get; set; }
    public int TripleGunEsigi { get; set; }
}