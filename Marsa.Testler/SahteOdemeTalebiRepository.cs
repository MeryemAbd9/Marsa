using Marsa.VeriErisim.Depolar;
using Marsa.VeriErisim.Enumlar;
using Marsa.VeriErisim.Varliklar;

namespace Marsa.Testler;

/// <summary>
/// Ödeme talepleri için bellekte çalışan sahte depo.
/// </summary>
public class SahteOdemeTalebiRepository : SahteRepository<OdemeTalebi>, IOdemeTalebiRepository
{
    public OdemeTalebi? DetayliGetir(int id) => IdIleGetir(id);

    public List<OdemeTalebi> BekleyenTalepler() =>
        TumunuGetir().Where(t => t.Durum == OdemeTalebiDurumu.Bekliyor).ToList();

    public int YilIcindekiSayi(int yil) => TumunuGetir().Count(t => t.DuzenlemeTarihi.Year == yil);

    public List<OdemeTalebi> GemininTalepleri(int gemiId) => TumunuGetir().Where(t => t.GemiId == gemiId).ToList();

    public List<OdemeTalebi> KalemleriyleGetir() => TumunuGetir();

    public List<OdemeTalebi> AracinTalepleri(int aracId) =>
        TumunuGetir().Where(t => t.Kalemler.Any(k => k.AracId == aracId)).ToList();
}
