using Marsa.VeriErisim.Depolar;
using Marsa.VeriErisim.Varliklar;

namespace Marsa.IsMantigi.Servisler;

/// <summary>
/// Gemi kaydı, boşaltma bitişi ve ayrılış işlemleri.
/// </summary>
public class GemiServisi
{
    private readonly IRepository<Gemi> _gemiler;

    public GemiServisi(IRepository<Gemi> gemiler)
    {
        _gemiler = gemiler;
    }

    public Gemi Kaydet(Gemi gemi)
    {
        if (string.IsNullOrWhiteSpace(gemi.Ad) || string.IsNullOrWhiteSpace(gemi.SeferNo))
        {
            throw new ArgumentException("Gemi adı ve sefer numarası boş olamaz.");
        }
        if (gemi.BosAgirlikTon <= 0)
        {
            throw new ArgumentException("Boş ağırlık sıfırdan büyük olmalıdır.");
        }
        if (gemi.RihtimId == 0 || gemi.AcenteId == 0)
        {
            throw new ArgumentException("Rıhtım ve acente seçilmelidir.");
        }
        if (_gemiler.TumunuGetir().Any(g => g.RihtimId == gemi.RihtimId && g.AyrilisZamani == null))
        {
            throw new InvalidOperationException("Bu rıhtımda henüz ayrılmamış bir gemi var.");
        }

        if (gemi.YanasmaZamani == default)
        {
            gemi.YanasmaZamani = DateTime.Now;
        }

        _gemiler.Ekle(gemi);
        return gemi;
    }

    public void BosaltmaBitti(int gemiId, DateTime zaman)
    {
        Gemi gemi = Getir(gemiId);

        if (zaman < gemi.YanasmaZamani)
        {
            throw new ArgumentException("Boşaltma bitişi, yanaşmadan önce olamaz.");
        }

        gemi.BosaltmaBitisZamani = zaman;
        _gemiler.Guncelle(gemi);
    }

    public void Ayrildi(int gemiId, DateTime zaman)
    {
        Gemi gemi = Getir(gemiId);

        if (gemi.BosaltmaBitisZamani == null)
        {
            throw new InvalidOperationException("Boşaltma bitmeden gemi ayrılamaz.");
        }
        if (zaman < gemi.BosaltmaBitisZamani)
        {
            throw new ArgumentException("Ayrılış, boşaltma bitişinden önce olamaz.");
        }

        gemi.AyrilisZamani = zaman;
        _gemiler.Guncelle(gemi);
    }

    public List<Gemi> RihtimdakiGemiler()
    {
        return _gemiler.TumunuGetir().Where(g => g.AyrilisZamani == null).ToList();
    }

    private Gemi Getir(int gemiId)
    {
        return _gemiler.IdIleGetir(gemiId)
            ?? throw new InvalidOperationException("Gemi bulunamadı.");
    }
}