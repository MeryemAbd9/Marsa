namespace Marsa.IsMantigi.Hesaplama;

/// <summary>
/// Araç ücreti kuralları (Ayar tablosundan gelir).
/// </summary>
public class AracUcretiAyarlari
{
    public int MuafiyetGunu { get; set; }
    public int CezaliMuafiyetGunu { get; set; }
    public decimal DegerTavanOrani { get; set; }
}