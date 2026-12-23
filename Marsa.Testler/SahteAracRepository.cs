using Marsa.VeriErisim.Depolar;
using Marsa.VeriErisim.Varliklar;

namespace Marsa.Testler;

/// <summary>
/// Araçlar için bellekte çalışan sahte depo.
/// </summary>
public class SahteAracRepository : SahteRepository<Arac>, IAracRepository
{
    public Arac? SasiNoIleBul(string sasiNo) =>
        TumunuGetir().FirstOrDefault(a => a.SasiNo == sasiNo.Trim().ToUpperInvariant());

    public List<Arac> SasiNoSonuIleBul(string son) =>
        TumunuGetir().Where(a => a.SasiNo.EndsWith(son.Trim().ToUpperInvariant(), StringComparison.Ordinal)).ToList();

    public List<Arac> SahadakiAraclar() =>
        TumunuGetir().Where(a => a.SahaCikisZamani == null).ToList();
}
