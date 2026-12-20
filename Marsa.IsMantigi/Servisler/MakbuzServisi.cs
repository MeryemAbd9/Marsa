using Marsa.VeriErisim.Depolar;
using Marsa.VeriErisim.Enumlar;
using Marsa.VeriErisim.Varliklar;

namespace Marsa.IsMantigi.Servisler;

/// <summary>
/// Maliyenin ödemeyi tahsil edip makbuz kesmesi.
/// </summary>
public class MakbuzServisi
{
    private readonly IRepository<Makbuz> _makbuzlar;
    private readonly IOdemeTalebiRepository _talepler;

    public MakbuzServisi(IRepository<Makbuz> makbuzlar, IOdemeTalebiRepository talepler)
    {
        _makbuzlar = makbuzlar;
        _talepler = talepler;
    }

    public Makbuz OdemeAl(int talepId, int tahsilEdenKullaniciId)
    {
        OdemeTalebi talep = _talepler.DetayliGetir(talepId)
            ?? throw new InvalidOperationException("Ödeme talebi bulunamadı.");

        if (talep.Durum != OdemeTalebiDurumu.Bekliyor)
        {
            throw new InvalidOperationException($"Bu talep ödenemez. Durum: {talep.Durum}");
        }

        // Araç talepleri sadece çıkarıldığı gün geçerlidir
        if (talep.TuccarId != null && talep.DuzenlemeTarihi.Date != DateTime.Today)
        {
            throw new InvalidOperationException("Talebin süresi doldu. Lütfen iptal edip yeni talep çıkarın.");
        }

        DateTime simdi = DateTime.Now;

        var makbuz = new Makbuz
        {
            MakbuzNo = YeniMakbuzNo(simdi.Year),
            OdemeTarihi = simdi,
            TutarUsd = talep.ToplamUsd,
            OdemeTalebiId = talep.Id,
            TahsilEdenKullaniciId = tahsilEdenKullaniciId
        };

        talep.Durum = OdemeTalebiDurumu.Odendi;

        foreach (OdemeTalebiKalemi kalem in talep.Kalemler)
        {
            if (kalem.Arac != null)
            {
                kalem.Arac.Durum = AracDurumu.Odendi;
            }
        }

        _makbuzlar.Ekle(makbuz);
        _talepler.Guncelle(talep);

        return makbuz;
    }

    private string YeniMakbuzNo(int yil)
    {
        int sira = _makbuzlar.TumunuGetir().Count(m => m.OdemeTarihi.Year == yil) + 1;
        return $"MK-{yil}-{sira:D5}";
    }
}