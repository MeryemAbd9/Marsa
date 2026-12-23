using Marsa.VeriErisim.Varliklar;

namespace Marsa.VeriErisim.Depolar;

/// <summary>
/// Araçlara özel işlemlerin arayüzü. Testlerde yerine sahte depo konabilir.
/// </summary>
public interface IAracRepository : IRepository<Arac>
{
    /// <summary>Şasi numarası tam eşleşen aracı bulur (büyük/küçük harf fark etmez).</summary>
    Arac? SasiNoIleBul(string sasiNo);

    /// <summary>Şasi numarası verilen metinle biten araçları bulur.</summary>
    List<Arac> SasiNoSonuIleBul(string son);

    /// <summary>Çıkış zamanı girilmemiş araçlar.</summary>
    List<Arac> SahadakiAraclar();
}
