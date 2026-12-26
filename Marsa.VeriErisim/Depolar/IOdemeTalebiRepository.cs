using Marsa.VeriErisim.Varliklar;

namespace Marsa.VeriErisim.Depolar;

/// <summary>
/// Ödeme taleplerine özel işlemlerin arayüzü. Testlerde yerine sahte depo konabilir.
/// </summary>
public interface IOdemeTalebiRepository : IRepository<OdemeTalebi>
{
    OdemeTalebi? DetayliGetir(int id);

    List<OdemeTalebi> BekleyenTalepler();

    int YilIcindekiSayi(int yil);

    List<OdemeTalebi> GemininTalepleri(int gemiId);

    /// <summary>Bütün talepler, kalemleriyle birlikte (liste ekranı için).</summary>
    List<OdemeTalebi> KalemleriyleGetir();

    /// <summary>Kalemlerinde bu aracın geçtiği talepler (kalemleriyle birlikte).</summary>
    List<OdemeTalebi> AracinTalepleri(int aracId);
}
