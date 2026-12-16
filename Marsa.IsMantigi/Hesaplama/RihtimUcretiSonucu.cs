namespace Marsa.IsMantigi.Hesaplama;

/// <summary>
/// Rıhtım ücreti hesabının sonucu ve detayları.
/// </summary>
public class RihtimUcretiSonucu
{
    public decimal GunlukUcret { get; set; }

    public int BosaltmaGunu { get; set; }
    public decimal BosaltmaUcreti { get; set; }

    public int GecikmeGunu { get; set; }
    public decimal Carpan { get; set; }
    public decimal GecikmeUcreti { get; set; }

    public decimal Toplam => BosaltmaUcreti + GecikmeUcreti;
}