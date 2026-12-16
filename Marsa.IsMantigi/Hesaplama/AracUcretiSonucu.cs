namespace Marsa.IsMantigi.Hesaplama;

/// <summary>
/// Araç ücreti hesabının sonucu ve detayları.
/// </summary>
public class AracUcretiSonucu
{
    public decimal BosaltmaUcreti { get; set; }
    public decimal GarajUcreti { get; set; }

    public int SahadaKalinanGun { get; set; }
    public int ArdiyeGunu { get; set; }
    public decimal ArdiyeUcreti { get; set; }

    public decimal HesaplananToplam => BosaltmaUcreti + GarajUcreti + ArdiyeUcreti;

    public decimal Tavan { get; set; }
    public bool TavanUygulandiMi => HesaplananToplam > Tavan;
    public decimal Toplam => TavanUygulandiMi ? Tavan : HesaplananToplam;
}