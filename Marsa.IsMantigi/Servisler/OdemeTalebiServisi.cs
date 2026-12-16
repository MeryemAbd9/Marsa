using Marsa.IsMantigi.Hesaplama;
using Marsa.VeriErisim.Depolar;
using Marsa.VeriErisim.Enumlar;
using Marsa.VeriErisim.Varliklar;

namespace Marsa.IsMantigi.Servisler;

/// <summary>
/// Ödeme taleplerini (المطلوب المالي) oluşturur ve iptal eder.
/// </summary>
public class OdemeTalebiServisi
{
    private readonly OdemeTalebiRepository _talepler;
    private readonly AracRepository _araclar;
    private readonly IRepository<Gemi> _gemiler;
    private readonly UcretServisi _ucretServisi;

    public OdemeTalebiServisi(OdemeTalebiRepository talepler, AracRepository araclar, IRepository<Gemi> gemiler, UcretServisi ucretServisi)
    {
        _talepler = talepler;
        _araclar = araclar;
        _gemiler = gemiler;
        _ucretServisi = ucretServisi;
    }

    public OdemeTalebi AracIcinOlustur(string sasiNo, int duzenleyenKullaniciId)
    {
        Arac arac = _araclar.SasiNoIleBul(sasiNo)
            ?? throw new InvalidOperationException($"'{sasiNo}' şasi numaralı araç bulunamadı.");

        if (arac.Durum != AracDurumu.Sahada)
        {
            throw new InvalidOperationException($"Bu araç için ödeme talebi çıkarılamaz. Durum: {arac.Durum}");
        }

        DateTime simdi = DateTime.Now;
        AracUcretiSonucu sonuc = _ucretServisi.AracUcretiHesapla(arac.SasiNo, simdi);

        var talep = new OdemeTalebi
        {
            TalepNo = YeniTalepNo(simdi.Year),
            DuzenlemeTarihi = simdi,
            TuccarId = arac.TuccarId,
            DuzenleyenKullaniciId = duzenleyenKullaniciId,
            ToplamUsd = sonuc.Toplam
        };

        if (sonuc.BosaltmaUcreti > 0)
        {
            talep.Kalemler.Add(Kalem(arac.Id, UcretTuru.Bosaltma, $"{arac.SasiNo} - Mekanizmayla boşaltma", 1, sonuc.BosaltmaUcreti));
        }

        talep.Kalemler.Add(Kalem(arac.Id, UcretTuru.Garaj, $"{arac.SasiNo} - Garaj ücreti", 1, sonuc.GarajUcreti));

        if (sonuc.ArdiyeGunu > 0)
        {
            talep.Kalemler.Add(Kalem(arac.Id, UcretTuru.Ardiye, $"{arac.SasiNo} - Ardiye ({sonuc.ArdiyeGunu} gün)", sonuc.ArdiyeGunu, sonuc.ArdiyeUcreti));
        }

        if (sonuc.TavanUygulandiMi)
        {
            talep.Kalemler.Add(Kalem(arac.Id, UcretTuru.TavanIndirimi, $"{arac.SasiNo} - Değer tavanı indirimi", 1, sonuc.Toplam - sonuc.HesaplananToplam));
        }

        _talepler.Ekle(talep);

        arac.Durum = AracDurumu.OdemeTalebiCikarildi;
        _araclar.Guncelle(arac);

        return talep;
    }

    public OdemeTalebi GemiIcinOlustur(int gemiId, int duzenleyenKullaniciId)
    {
        Gemi gemi = _gemiler.IdIleGetir(gemiId)
            ?? throw new InvalidOperationException("Gemi bulunamadı.");

        if (_talepler.GemininBekleyenTalebiVarMi(gemiId))
        {
            throw new InvalidOperationException("Bu gemi için bekleyen bir ödeme talebi zaten var.");
        }

        DateTime simdi = DateTime.Now;
        RihtimUcretiSonucu sonuc = _ucretServisi.RihtimUcretiHesapla(gemiId, gemi.AyrilisZamani ?? simdi);

        var talep = new OdemeTalebi
        {
            TalepNo = YeniTalepNo(simdi.Year),
            DuzenlemeTarihi = simdi,
            AcenteId = gemi.AcenteId,
            GemiId = gemi.Id,
            DuzenleyenKullaniciId = duzenleyenKullaniciId,
            ToplamUsd = sonuc.Toplam
        };

        talep.Kalemler.Add(Kalem(null, UcretTuru.Rihtim, $"{gemi.Ad} - Rıhtım, boşaltma ({sonuc.BosaltmaGunu} gün)", sonuc.BosaltmaGunu, sonuc.BosaltmaUcreti));

        if (sonuc.GecikmeGunu > 0)
        {
            talep.Kalemler.Add(Kalem(null, UcretTuru.Rihtim, $"{gemi.Ad} - Rıhtım, gecikme ({sonuc.GecikmeGunu} gün x{sonuc.Carpan:0.##})", sonuc.GecikmeGunu, sonuc.GecikmeUcreti));
        }

        _talepler.Ekle(talep);

        return talep;
    }

    public void IptalEt(int talepId)
    {
        OdemeTalebi talep = _talepler.DetayliGetir(talepId)
            ?? throw new InvalidOperationException("Ödeme talebi bulunamadı.");

        if (talep.Durum != OdemeTalebiDurumu.Bekliyor)
        {
            throw new InvalidOperationException("Sadece bekleyen talepler iptal edilebilir.");
        }

        talep.Durum = OdemeTalebiDurumu.IptalEdildi;

        foreach (OdemeTalebiKalemi kalem in talep.Kalemler)
        {
            if (kalem.Arac != null)
            {
                kalem.Arac.Durum = AracDurumu.Sahada;
            }
        }

        _talepler.Guncelle(talep);
    }

    private string YeniTalepNo(int yil)
    {
        int sira = _talepler.YilIcindekiSayi(yil) + 1;
        return $"OT-{yil}-{sira:D5}";
    }

    private static OdemeTalebiKalemi Kalem(int? aracId, UcretTuru tur, string aciklama, int miktar, decimal tutar)
    {
        return new OdemeTalebiKalemi
        {
            AracId = aracId,
            UcretTuru = tur,
            Aciklama = aciklama,
            Miktar = miktar,
            BirimFiyatUsd = tutar / miktar,
            TutarUsd = tutar
        };
    }
}