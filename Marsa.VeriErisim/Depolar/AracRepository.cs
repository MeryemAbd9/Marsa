using Marsa.VeriErisim.Varliklar;
using Microsoft.EntityFrameworkCore;

namespace Marsa.VeriErisim.Depolar;

/// <summary>
/// Araçlara özel işlemler (şasi numarasıyla arama vb.).
/// </summary>
public class AracRepository : Repository<Arac>, IAracRepository
{
    public AracRepository(MarsaDbContext db) : base(db)
    {
    }

    public Arac? SasiNoIleBul(string sasiNo)
    {
        string aranan = sasiNo.Trim().ToUpperInvariant();

        return _tablo
            .Include(a => a.Tuccar)
            .Include(a => a.Gemi)
            .FirstOrDefault(a => a.SasiNo == aranan);
    }

    public List<Arac> SasiNoSonuIleBul(string son)
    {
        string aranan = son.Trim().ToUpperInvariant();

        return _tablo
            .Include(a => a.Tuccar)
            .Include(a => a.Gemi)
            .Where(a => a.SasiNo.EndsWith(aranan))
            .ToList();
    }

    public List<Arac> SahadakiAraclar()
    {
        return _tablo
            .Include(a => a.Tuccar)
            .Where(a => a.SahaCikisZamani == null)
            .ToList();
    }
}
