using Marsa.VeriErisim.Enumlar;

namespace Marsa.VeriErisim.Varliklar;

/// <summary>
/// Liman bülteninden gelen ücret tarifesi.
/// Fiyatlar kodda değil, bu tabloda tutulur; kararname ile değişince sadece tablo güncellenir.
/// </summary>
public class Tarife
{
    public int Id { get; set; }

    public UcretTuru UcretTuru { get; set; }

    /// <summary>
    /// Ağırlık aralığının alt sınırı (ton). Boşaltma ve garaj için kullanılır.
    /// </summary>
    public decimal? MinAgirlikTon { get; set; }

    /// <summary>
    /// Ağırlık aralığının üst sınırı (ton). Boş ise "ve üzeri" demektir.
    /// </summary>
    public decimal? MaxAgirlikTon { get; set; }

    /// <summary>
    /// Gün aralığının başlangıcı. Ardiye için kullanılır.
    /// </summary>
    public int? BaslangicGunu { get; set; }

    /// <summary>
    /// Gün aralığının sonu. Ardiye için kullanılır.
    /// </summary>
    public int? BitisGunu { get; set; }

    /// <summary>
    /// Boşaltma ve garajda araç başına fiyat, ardiyede günlük fiyat (USD).
    /// </summary>
    public decimal BirimFiyatUsd { get; set; }

    /// <summary>
    /// Bu fiyatın geçerli olmaya başladığı tarih (yeni kararname tarihi).
    /// </summary>
    public DateTime GecerlilikBaslangici { get; set; }
}