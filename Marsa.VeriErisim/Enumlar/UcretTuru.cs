namespace Marsa.VeriErisim.Enumlar;

/// <summary>
/// Ücretin türü.
/// </summary>
public enum UcretTuru
{
    /// <summary>
    /// Mekanizmayla boşaltma ücreti. Bir kere alınır, ağırlığa göre.
    /// </summary>
    Bosaltma = 1,

    /// <summary>
    /// Garaj ücreti (ilk 10 gün). Bir kere alınır, ağırlığa göre.
    /// </summary>
    Garaj = 2,

    /// <summary>
    /// Ardiye ücreti. Muafiyetten sonra günlük alınır, gün aralığına göre.
    /// </summary>
    Ardiye = 3,

    /// <summary>
    /// Gemi için rıhtım ücreti (acente öder).
    /// </summary>
    Rihtim = 4,

    /// <summary>
    /// Toplam, araç değerinin yarısını geçerse uygulanan indirim (eksi tutar).
    /// </summary>
    TavanIndirimi = 5
}