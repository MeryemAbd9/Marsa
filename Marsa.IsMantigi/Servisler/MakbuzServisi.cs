using Marsa.IsMantigi.Guvenlik;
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
    private readonly IAracRepository _araclar;
    private readonly UcretServisi _ucretServisi;

    public MakbuzServisi(IRepository<Makbuz> makbuzlar, IOdemeTalebiRepository talepler, IAracRepository araclar,
        UcretServisi ucretServisi)
    {
        _makbuzlar = makbuzlar;
        _talepler = talepler;
        _araclar = araclar;
        _ucretServisi = ucretServisi;
    }

    /// <summary>
    /// Talebin tamamını tahsil eder ve makbuz keser. Kısmi ödeme yoktur.
    /// </summary>
    public Makbuz OdemeAl(Kullanici yapan, int talepId)
    {
        YetkiKontrolu.Dogrula(YetkiKontrolu.OdemeAlabilir(yapan.Rol));

        OdemeTalebi talep = _talepler.DetayliGetir(talepId)
            ?? throw new InvalidOperationException("Ödeme talebi bulunamadı.");

        switch (talep.Durum)
        {
            case OdemeTalebiDurumu.IptalEdildi:
                throw new InvalidOperationException("İptal edilmiş talep ödenemez.");
            case OdemeTalebiDurumu.Odendi:
                throw new InvalidOperationException("Bu talep zaten ödendi.");
        }

        DateTime simdi = DateTime.Now;
        List<Arac> araclar = TalebinAraclari(talep);

        if (talep.TuccarId != null)
        {
            AracTalebiniKontrolEt(talep, araclar, simdi);
        }

        var makbuz = new Makbuz
        {
            MakbuzNo = YeniMakbuzNo(simdi.Year),
            OdemeTarihi = simdi,
            TutarUsd = talep.ToplamUsd,
            OdemeTalebiId = talep.Id,
            TahsilEdenKullaniciId = yapan.Id
        };

        talep.Durum = OdemeTalebiDurumu.Odendi;

        foreach (Arac arac in araclar)
        {
            arac.Durum = AracDurumu.Odendi;
            _araclar.Guncelle(arac);
        }

        _makbuzlar.Ekle(makbuz);
        _talepler.Guncelle(talep);

        return makbuz;
    }

    // Araç talebi: sadece düzenlendiği gün, araç talep durumunda ve 180 günü geçmemiş olmalı
    private void AracTalebiniKontrolEt(OdemeTalebi talep, List<Arac> araclar, DateTime simdi)
    {
        if (talep.DuzenlemeTarihi.Date != simdi.Date)
        {
            throw new InvalidOperationException("Talebin süresi doldu (araç talebi sadece çıkarıldığı gün geçerlidir). Lütfen iptal edip yeni talep çıkarın.");
        }

        foreach (Arac arac in araclar)
        {
            if (arac.Durum != AracDurumu.OdemeTalebiCikarildi)
            {
                throw new InvalidOperationException($"{arac.SasiNo} şasi numaralı araç ödeme beklemiyor; bu talep ödenemez.");
            }
            if (_ucretServisi.AzamiSureGectiMi(arac, simdi))
            {
                throw new InvalidOperationException($"{arac.SasiNo} şasi numaralı araç azami saha süresini geçti; ödeme alınamaz, limana devredilmelidir.");
            }
        }
    }

    private List<Arac> TalebinAraclari(OdemeTalebi talep)
    {
        return OdemeTalebiServisi.TalepAraclari(talep)
            .Select(id => _araclar.IdIleGetir(id)
                ?? throw new InvalidOperationException("Talepteki araç bulunamadı."))
            .ToList();
    }

    // Yıl içindeki sıra: MK-2026-00001, MK-2026-00002 ... Yeni yılda yeniden 00001'den başlar.
    private string YeniMakbuzNo(int yil)
    {
        int sira = _makbuzlar.TumunuGetir().Count(m => m.OdemeTarihi.Year == yil) + 1;
        return $"MK-{yil}-{sira:D5}";
    }
}
