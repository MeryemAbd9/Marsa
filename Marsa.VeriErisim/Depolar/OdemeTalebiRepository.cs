using Marsa.VeriErisim.Enumlar;
using Marsa.VeriErisim.Varliklar;
using Microsoft.EntityFrameworkCore;

namespace Marsa.VeriErisim.Depolar;

/// <summary>
/// Ödeme taleplerine özel işlemler.
/// </summary>
public class OdemeTalebiRepository : Repository<OdemeTalebi>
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

    public bool GemininBekleyenTalebiVarMi(int gemiId)
    {
        return _tablo.Any(t => t.GemiId == gemiId && t.Durum == OdemeTalebiDurumu.Bekliyor);
    }
}