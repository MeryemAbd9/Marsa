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
    private readonly IAracRepository _araclar;
    private readonly IRepository<Gemi> _gemiler;
    private readonly UcretServisi _ucretServisi;
    private readonly ISaat _saat;

    public OdemeTalebiServisi(IOdemeTalebiRepository talepler, IAracRepository araclar, IRepository<Gemi> gemiler, UcretServisi ucretServisi,
        ISaat? saat = null)
    {
        _talepler = talepler;
        _araclar = araclar;
        _gemiler = gemiler;
        _ucretServisi = ucretServisi;
        _saat = saat ?? SistemSaati.Ornek;
    }

    /// <summary>
    /// Aracın ücreti için talep çıkarır. Araç daha önce ödendiyse (çıkışı gecikti) sadece fark istenir.
    /// </summary>
    public OdemeTalebi AracIcinOlustur(Kullanici yapan, string sasiNo)
    {
        YetkiKontrolu.Dogrula(YetkiKontrolu.TalepCikarabilir(yapan.Rol));

        Arac arac = _araclar.SasiNoIleBul(sasiNo)
            ?? throw new InvalidOperationException($"'{sasiNo}' şasi numaralı araç bulunamadı.");

        DateTime simdi = _saat.Simdi;

        string? engel = AracTalepEngeli(arac, simdi);
        if (engel != null)
        {
            throw new InvalidOperationException(engel);
        }

        AracBorcu borc = AracBorcuHesapla(arac.Id, simdi);
        AracUcretiSonucu sonuc = borc.Ucret;

        var talep = new OdemeTalebi
        {
            TalepNo = YeniTalepNo(simdi.Year),
            DuzenlemeTarihi = simdi,
            TuccarId = arac.TuccarId,
            DuzenleyenKullaniciId = yapan.Id,
            ToplamUsd = borc.Odenen > 0 ? borc.Kalan : sonuc.Toplam
        };

        if (borc.Odenen > 0)
        {
            // Ödemeden sonra geçen günlerin ardiyesi
            talep.Kalemler.Add(Kalem(arac.Id, UcretTuru.Ardiye, $"{arac.SasiNo} - Ödemeden sonraki ardiye (ücret farkı)", 1, borc.Kalan));
        }
        else
        {
            AracKalemleriniEkle(talep, arac, sonuc);
        }

        _talepler.Ekle(talep);

        arac.Durum = AracDurumu.OdemeTalebiCikarildi;
        _araclar.Guncelle(arac);

        return talep;
    }

    /// <summary>
    /// Araç için şu an talep çıkarılabiliyorsa null, çıkarılamıyorsa nedenini verir.
    /// AracIcinOlustur ve ekrandaki "Ödeme talebi çıkar" düğmesi aynı kuralı kullanır.
    /// </summary>
    internal string? AracTalepEngeli(Arac arac, DateTime simdi)
    {
        switch (arac.Durum)
        {
            case AracDurumu.OdemeTalebiCikarildi:
                return "Bu araç için bekleyen bir ödeme talebi var. Süresi geçtiyse önce iptal edin.";
            case AracDurumu.Cikti:
                return "Çıkış yapmış araç için talep çıkarılamaz.";
            case AracDurumu.LimanaDevredildi:
                return "Limana devredilmiş araç için talep çıkarılamaz.";
        }

        if (_ucretServisi.AzamiSureGectiMi(arac, simdi))
        {
            return "Araç azami saha süresini geçti. Talep çıkarılamaz; araç limana devredilmelidir.";
        }

        AracBorcu borc = AracBorcuHesapla(arac.Id, simdi);
        if (borc.Odenen > 0 && borc.Kalan == 0)
        {
            return "Bu aracın ödenecek ücret farkı yok.";
        }

        return null;
    }

    /// <summary>Aracın verilen andaki ücretini, ödediğini ve bekleyen talebini bulur.</summary>
    public AracBorcu AracBorcuHesapla(int aracId, DateTime zaman)
    {
        Arac arac = _araclar.IdIleGetir(aracId)
            ?? throw new InvalidOperationException("Araç bulunamadı.");

        List<OdemeTalebi> talepler = _talepler.AracinTalepleri(aracId);

        return new AracBorcu(
            _ucretServisi.AracUcretiHesapla(arac.SasiNo, zaman),
            OdenenTutar(aracId, talepler),
            talepler.FirstOrDefault(t => t.Durum == OdemeTalebiDurumu.Bekliyor));
    }

    /// <summary>İptal edilen talepler geçerli sayılmaz.</summary>
    public bool AracinGecerliTalebiVarMi(int aracId)
    {
        return _talepler.AracinTalepleri(aracId).Any(t => t.Durum != OdemeTalebiDurumu.IptalEdildi);
    }

    /// <summary>Aracın ödenmiş en son talebinin düzenlenme zamanı (ödenmiş talep yoksa en küçük tarih).</summary>
    public DateTime AracinSonOdenenTalepZamani(int aracId)
    {
        return _talepler.AracinTalepleri(aracId)
            .Where(t => t.Durum == OdemeTalebiDurumu.Odendi)
            .Select(t => t.DuzenlemeTarihi)
            .DefaultIfEmpty(DateTime.MinValue)
            .Max();
    }

    // Ödenmiş taleplerde bu araca ait kalemlerin toplamı (tavan indirimi eksi olarak dahil)
    private static decimal OdenenTutar(int aracId, List<OdemeTalebi> talepler)
    {
        return talepler
            .Where(t => t.Durum == OdemeTalebiDurumu.Odendi)
            .SelectMany(t => t.Kalemler)
            .Where(k => k.AracId == aracId)
            .Sum(k => k.TutarUsd);
    }

    private static void AracKalemleriniEkle(OdemeTalebi talep, Arac arac, AracUcretiSonucu sonuc)
    {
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

        DateTime simdi = _saat.Simdi;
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
        _talepler.Guncelle(talep);

        // Araç talepten önceki durumuna döner: hiç ödemesi yoksa Sahada, daha önce ödendiyse (fark talebi) Ödendi.
        // Başka duruma geçmiş araca (çıkmış, devredilmiş) dokunulmaz.
        foreach (int aracId in TalepAraclari(talep))
        {
            Arac? arac = _araclar.IdIleGetir(aracId);

            if (arac?.Durum == AracDurumu.OdemeTalebiCikarildi)
            {
                arac.Durum = OdenenTutar(aracId, _talepler.AracinTalepleri(aracId)) > 0
                    ? AracDurumu.Odendi
                    : AracDurumu.Sahada;
                _araclar.Guncelle(arac);
            }
        }
    }

    /// <summary>Talebin kalemlerinde geçen araçların Id'leri (her araç bir kez).</summary>
    public static List<int> TalepAraclari(OdemeTalebi talep)
    {
        return talep.Kalemler
            .Where(k => k.AracId != null)
            .Select(k => k.AracId!.Value)
            .Distinct()
            .ToList();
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