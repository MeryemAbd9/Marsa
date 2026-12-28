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
    private readonly ISaat _saat;

    public MakbuzServisi(IRepository<Makbuz> makbuzlar, IOdemeTalebiRepository talepler, IAracRepository araclar,
        UcretServisi ucretServisi, ISaat? saat = null)
    {
        _makbuzlar = makbuzlar;
        _talepler = talepler;
        _araclar = araclar;
        _ucretServisi = ucretServisi;
        _saat = saat ?? SistemSaati.Ornek;
    }

    /// <summary>
    /// Talebin tamamını tahsil eder ve makbuz keser. Kısmi ödeme yoktur.
    /// </summary>
    public Makbuz OdemeAl(Kullanici yapan, int talepId)
    {
        YetkiKontrolu.Dogrula(YetkiKontrolu.OdemeAlabilir(yapan.Rol));

        OdemeTalebi talep = _talepler.DetayliGetir(talepId)
            ?? throw new InvalidOperationException("Ödeme talebi bulunamadı.");

        DateTime simdi = _saat.Simdi;
        string? engel = OdemeEngeli(talep, simdi);
        if (engel != null)
        {
            throw new InvalidOperationException(engel);
        }

        List<Arac> araclar = TalebinAraclari(talep);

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

    /// <summary>
    /// Talep şu an ödenebiliyorsa null, ödenemiyorsa nedenini verir. OdemeAl ve ekrandaki "Ödeme al" düğmesi aynı kuralı kullanır.
    /// Araç talebi: sadece düzenlendiği gün geçerli, araç talep durumunda ve 180 günü geçmemiş olmalı.
    /// </summary>
    internal string? OdemeEngeli(OdemeTalebi talep, DateTime simdi)
    {
        switch (talep.Durum)
        {
            case OdemeTalebiDurumu.IptalEdildi:
                return "İptal edilmiş talep ödenemez.";
            case OdemeTalebiDurumu.Odendi:
                return "Bu talep zaten ödendi.";
        }

        if (talep.TuccarId == null)
        {
            return null;
        }

        if (talep.DuzenlemeTarihi.Date != simdi.Date)
        {
            return "Talebin süresi doldu (araç talebi sadece çıkarıldığı gün geçerlidir). Lütfen iptal edip yeni talep çıkarın.";
        }

        foreach (Arac arac in TalebinAraclari(talep))
        {
            if (arac.Durum != AracDurumu.OdemeTalebiCikarildi)
            {
                return $"{arac.SasiNo} şasi numaralı araç ödeme beklemiyor; bu talep ödenemez.";
            }
            if (_ucretServisi.AzamiSureGectiMi(arac, simdi))
            {
                return $"{arac.SasiNo} şasi numaralı araç azami saha süresini geçti; ödeme alınamaz, limana devredilmelidir.";
            }
        }

        return null;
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
