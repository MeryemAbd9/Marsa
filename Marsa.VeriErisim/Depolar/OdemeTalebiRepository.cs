using Marsa.VeriErisim.Enumlar;
using Marsa.VeriErisim.Varliklar;
using Microsoft.EntityFrameworkCore;

namespace Marsa.VeriErisim.Depolar;

/// <summary>
/// Ödeme taleplerine özel işlemler.
/// </summary>
public class OdemeTalebiRepository : Repository<OdemeTalebi>, IOdemeTalebiRepository
{
    public OdemeTalebiRepository(MarsaDbContext db) : base(db)
    {
    }

    public OdemeTalebi? DetayliGetir(int id)
    {
        return _tablo
            .Include(t => t.Kalemler).ThenInclude(k => k.Arac)
            .Include(t => t.Tuccar)
            .Include(t => t.Acente)
            .Include(t => t.Gemi)
            .Include(t => t.Makbuz)
            .FirstOrDefault(t => t.Id == id);
    }

    public List<OdemeTalebi> BekleyenTalepler()
    {
        return _tablo
            .Include(t => t.Tuccar)
            .Include(t => t.Acente)
            .Where(t => t.Durum == OdemeTalebiDurumu.Bekliyor)
            .OrderBy(t => t.DuzenlemeTarihi)
            .ToList();
    }

    public int YilIcindekiSayi(int yil)
    {
        return _tablo.Count(t => t.DuzenlemeTarihi.Year == yil);
    }

    public List<OdemeTalebi> GemininTalepleri(int gemiId)
    {
        return _tablo.Where(t => t.GemiId == gemiId).ToList();
    }

    public List<OdemeTalebi> KalemleriyleGetir()
    {
        return _tablo.Include(t => t.Kalemler).ToList();
    }

    public List<OdemeTalebi> AracinTalepleri(int aracId)
    {
        return _tablo
            .Include(t => t.Kalemler)
            .Where(t => t.Kalemler.Any(k => k.AracId == aracId))
            .ToList();
    }
}