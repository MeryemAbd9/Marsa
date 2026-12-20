using Marsa.IsMantigi.Guvenlik;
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
    private readonly IOdemeTalebiRepository _talepler;
    private readonly AracRepository _araclar;
    private readonly IRepository<Gemi> _gemiler;
    private readonly UcretServisi _ucretServisi;

    public OdemeTalebiServisi(IOdemeTalebiRepository talepler, AracRepository araclar, IRepository<Gemi> gemiler, UcretServisi ucretServisi)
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

    /// <summary>Geminin verilen andaki rıhtım ücretini, ödediğini ve bekleyen talebini bulur.</summary>
    public GemiBorcu GemiBorcuHesapla(int gemiId, DateTime zaman)
    {
        List<OdemeTalebi> talepler = _talepler.GemininTalepleri(gemiId);

        return new GemiBorcu(
            _ucretServisi.RihtimUcretiHesapla(gemiId, zaman),
            talepler.Where(t => t.Durum == OdemeTalebiDurumu.Odendi).Sum(t => t.ToplamUsd),
            talepler.FirstOrDefault(t => t.Durum == OdemeTalebiDurumu.Bekliyor));
    }

    /// <summary>İptal edilen talepler geçerli sayılmaz.</summary>
    public bool GemininGecerliTalebiVarMi(int gemiId)
    {
        return _talepler.GemininTalepleri(gemiId).Any(t => t.Durum != OdemeTalebiDurumu.IptalEdildi);
    }

    /// <summary>
    /// Geminin ödenmemiş rıhtım ücreti için talep çıkarır. Daha önce ödeme yapıldıysa sadece fark istenir.
    /// </summary>
    public OdemeTalebi GemiIcinOlustur(Kullanici yapan, int gemiId)
    {
        YetkiKontrolu.Dogrula(YetkiKontrolu.TalepCikarabilir(yapan.Rol));

        Gemi gemi = _gemiler.IdIleGetir(gemiId)
            ?? throw new InvalidOperationException("Gemi bulunamadı.");

        DateTime simdi = DateTime.Now;
        GemiBorcu borc = GemiBorcuHesapla(gemiId, gemi.AyrilisZamani ?? simdi);

        if (borc.BekleyenTalep != null)
        {
            throw new InvalidOperationException("Bu gemi için bekleyen bir ödeme talebi zaten var.");
        }
        if (borc.Kalan == 0)
        {
            throw new InvalidOperationException("Bu geminin ödenecek rıhtım ücreti yok.");
        }

        var talep = new OdemeTalebi
        {
            TalepNo = YeniTalepNo(simdi.Year),
            DuzenlemeTarihi = simdi,
            AcenteId = gemi.AcenteId,
            GemiId = gemi.Id,
            DuzenleyenKullaniciId = yapan.Id,
            ToplamUsd = borc.Odenen > 0 ? borc.Kalan : borc.Ucret.Toplam
        };

        if (borc.Odenen > 0)
        {
            talep.Kalemler.Add(Kalem(null, UcretTuru.Rihtim, $"{gemi.Ad} - Rıhtım, ücret farkı", 1, borc.Kalan));
        }
        else
        {
            RihtimKalemleriniEkle(talep, gemi.Ad, borc.Ucret);
        }

        _talepler.Ekle(talep);

        return talep;
    }

    private static void RihtimKalemleriniEkle(OdemeTalebi talep, string gemiAdi, RihtimUcretiSonucu ucret)
    {
        if (ucret.BosaltmaGunu > 0)
        {
            talep.Kalemler.Add(Kalem(null, UcretTuru.Rihtim, $"{gemiAdi} - Rıhtım, boşaltma ({ucret.BosaltmaGunu} gün)", ucret.BosaltmaGunu, ucret.BosaltmaUcreti));
        }
        if (ucret.GecikmeGunu > 0)
        {
            talep.Kalemler.Add(Kalem(null, UcretTuru.Rihtim, $"{gemiAdi} - Rıhtım, gecikme ({ucret.GecikmeGunu} gün x{ucret.Carpan:0.##})", ucret.GecikmeGunu, ucret.GecikmeUcreti));
        }
    }

    public void IptalEt(Kullanici yapan, int talepId)
    {
        YetkiKontrolu.Dogrula(YetkiKontrolu.TalepCikarabilir(yapan.Rol));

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