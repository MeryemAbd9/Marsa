using System.Globalization;
using Marsa.IsMantigi.Guvenlik;
using Marsa.VeriErisim.Depolar;
using Marsa.VeriErisim.Enumlar;
using Marsa.VeriErisim.Varliklar;

namespace Marsa.IsMantigi.Servisler;

/// <summary>
/// Ücretler ekranı için salt okunur sorgular: ödeme talepleri, talep detayı, makbuzlar ve yazdırılacak makbuz belgesi.
/// Ödeme alma ve iptal burada değil, MakbuzServisi ve OdemeTalebiServisi'ndedir.
/// </summary>
public class TahsilatServisi
{
    private static readonly CultureInfo Turkce = CultureInfo.GetCultureInfo("tr-TR");

    private readonly IOdemeTalebiRepository _talepler;
    private readonly IRepository<Makbuz> _makbuzlar;
    private readonly IAracRepository _araclar;
    private readonly IRepository<Gemi> _gemiler;
    private readonly IRepository<Tuccar> _tuccarlar;
    private readonly IRepository<Acente> _acenteler;
    private readonly IRepository<Kullanici> _kullanicilar;
    private readonly IRepository<Rihtim> _rihtimlar;
    private readonly MakbuzServisi _makbuzServisi;
    private readonly ISaat _saat;

    public TahsilatServisi(IOdemeTalebiRepository talepler, IRepository<Makbuz> makbuzlar, IAracRepository araclar,
        IRepository<Gemi> gemiler, IRepository<Tuccar> tuccarlar, IRepository<Acente> acenteler,
        IRepository<Kullanici> kullanicilar, IRepository<Rihtim> rihtimlar, MakbuzServisi makbuzServisi,
        ISaat? saat = null)
    {
        _saat = saat ?? SistemSaati.Ornek;
        _talepler = talepler;
        _makbuzlar = makbuzlar;
        _araclar = araclar;
        _gemiler = gemiler;
        _tuccarlar = tuccarlar;
        _acenteler = acenteler;
        _kullanicilar = kullanicilar;
        _rihtimlar = rihtimlar;
        _makbuzServisi = makbuzServisi;
    }

    /// <summary>Kullanıcının görebildiği talepler, en yenisi önce. Tüccar sadece kendi taleplerini alır.</summary>
    public List<TalepSatiri> TalepleriGetir(Kullanici kullanici)
    {
        YetkiKontrolu.Dogrula(YetkiKontrolu.UcretleriGorebilir(kullanici.Rol));
        int? tuccarId = TuccarFiltresi(kullanici);
        DateTime simdi = _saat.Simdi;

        return _talepler.KalemleriyleGetir()
            .Where(t => tuccarId == null || t.TuccarId == tuccarId)
            .OrderByDescending(t => t.DuzenlemeTarihi)
            .ThenByDescending(t => t.Id)
            .Select(t => SatirYap(t, simdi))
            .ToList();
    }

    /// <summary>Seçilen talebin kalemleri ve bu kullanıcının kullanabileceği düğmeler.</summary>
    public TalepDetayi TalepDetayiGetir(Kullanici kullanici, int talepId)
    {
        YetkiKontrolu.Dogrula(YetkiKontrolu.UcretleriGorebilir(kullanici.Rol));
        int? tuccarId = TuccarFiltresi(kullanici);

        OdemeTalebi talep = _talepler.DetayliGetir(talepId)
            ?? throw new InvalidOperationException("Ödeme talebi bulunamadı.");
        if (tuccarId != null && talep.TuccarId != tuccarId)
        {
            throw new UnauthorizedAccessException("Bu talebi görme yetkiniz yok.");
        }

        DateTime simdi = _saat.Simdi;
        bool bekliyor = talep.Durum == OdemeTalebiDurumu.Bekliyor;

        // "Ödeme al" kuralı OdemeAl ile aynı yerden gelir
        bool odemeYetkisi = YetkiKontrolu.OdemeAlabilir(kullanici.Rol);
        string? engel = odemeYetkisi && bekliyor ? _makbuzServisi.OdemeEngeli(talep, simdi) : null;
        bool odenebilir = odemeYetkisi && bekliyor && engel == null;
        bool iptalEdilebilir = YetkiKontrolu.TalepCikarabilir(kullanici.Rol) && bekliyor;

        Makbuz? makbuz = YetkiKontrolu.MakbuzlariGorebilir(kullanici.Rol)
            ? _makbuzlar.TumunuGetir().FirstOrDefault(m => m.OdemeTalebiId == talep.Id)
            : null;

        return new TalepDetayi(SatirYap(talep, simdi), Kalemler(talep), KullaniciAdi(talep.DuzenleyenKullaniciId),
            odenebilir, engel, iptalEdilebilir, makbuz?.Id, makbuz?.MakbuzNo);
    }

    /// <summary>Kullanıcının görebildiği makbuzlar, en yenisi önce. Tüccar sadece kendi makbuzlarını alır.</summary>
    public List<MakbuzSatiri> MakbuzlariGetir(Kullanici kullanici)
    {
        YetkiKontrolu.Dogrula(YetkiKontrolu.MakbuzlariGorebilir(kullanici.Rol));
        int? tuccarId = TuccarFiltresi(kullanici);

        Dictionary<int, OdemeTalebi> talepler = _talepler.KalemleriyleGetir().ToDictionary(t => t.Id);

        return _makbuzlar.TumunuGetir()
            .Where(m => talepler.ContainsKey(m.OdemeTalebiId))
            .Select(m => (Makbuz: m, Talep: talepler[m.OdemeTalebiId]))
            .Where(x => tuccarId == null || x.Talep.TuccarId == tuccarId)
            .OrderByDescending(x => x.Makbuz.OdemeTarihi)
            .ThenByDescending(x => x.Makbuz.Id)
            .Select(x => new MakbuzSatiri(x.Makbuz.Id, x.Makbuz.MakbuzNo, x.Makbuz.OdemeTarihi, x.Talep.TalepNo,
                Tur(x.Talep), Odeyen(x.Talep), Konu(x.Talep), x.Makbuz.TutarUsd,
                KullaniciAdi(x.Makbuz.TahsilEdenKullaniciId)))
            .ToList();
    }

    /// <summary>Yazdırılacak makbuzun bütün bilgileri.</summary>
    public MakbuzBelgesi MakbuzBelgesiGetir(Kullanici kullanici, int makbuzId)
    {
        YetkiKontrolu.Dogrula(YetkiKontrolu.MakbuzlariGorebilir(kullanici.Rol));
        int? tuccarId = TuccarFiltresi(kullanici);

        Makbuz makbuz = _makbuzlar.IdIleGetir(makbuzId)
            ?? throw new InvalidOperationException("Makbuz bulunamadı.");
        OdemeTalebi talep = _talepler.DetayliGetir(makbuz.OdemeTalebiId)
            ?? throw new InvalidOperationException("Makbuzun ödeme talebi bulunamadı.");
        if (tuccarId != null && talep.TuccarId != tuccarId)
        {
            throw new UnauthorizedAccessException("Bu makbuzu görme yetkiniz yok.");
        }

        return new MakbuzBelgesi(makbuz.MakbuzNo, makbuz.OdemeTarihi, talep.TalepNo, talep.DuzenlemeTarihi,
            Tur(talep), Odeyen(talep), OdeyenTelefonu(talep), KonuBilgileri(talep), Kalemler(talep),
            makbuz.TutarUsd, KullaniciAdi(talep.DuzenleyenKullaniciId), KullaniciAdi(makbuz.TahsilEdenKullaniciId));
    }

    // ---------- Yardımcılar ----------

    // Tüccar ise kendi tüccar numarası, diğer roller için null (filtre yok)
    private static int? TuccarFiltresi(Kullanici kullanici)
    {
        if (kullanici.Rol != KullaniciRolu.Tuccar)
        {
            return null;
        }
        return kullanici.TuccarId
            ?? throw new UnauthorizedAccessException("Hesabınız bir tüccara bağlı değil.");
    }

    private TalepSatiri SatirYap(OdemeTalebi talep, DateTime simdi) =>
        new(talep.Id, talep.TalepNo, talep.DuzenlemeTarihi, Tur(talep), Odeyen(talep), Konu(talep),
            talep.ToplamUsd, talep.Durum, SuresiDolduMu(talep, simdi));

    // Araç talebi sadece çıkarıldığı gün geçerlidir; gemi talebinin süresi dolmaz
    private static bool SuresiDolduMu(OdemeTalebi talep, DateTime simdi) =>
        talep.TuccarId != null
        && talep.Durum == OdemeTalebiDurumu.Bekliyor
        && talep.DuzenlemeTarihi.Date != simdi.Date;

    private static TalepTuru Tur(OdemeTalebi talep) => talep.TuccarId != null ? TalepTuru.Arac : TalepTuru.Gemi;

    private string Odeyen(OdemeTalebi talep) => Tur(talep) == TalepTuru.Arac
        ? _tuccarlar.IdIleGetir(talep.TuccarId!.Value)?.AdSoyad ?? string.Empty
        : _acenteler.IdIleGetir(talep.AcenteId ?? 0)?.Ad ?? string.Empty;

    private string? OdeyenTelefonu(OdemeTalebi talep) => Tur(talep) == TalepTuru.Arac
        ? _tuccarlar.IdIleGetir(talep.TuccarId!.Value)?.Telefon
        : _acenteler.IdIleGetir(talep.AcenteId ?? 0)?.Telefon;

    private string Konu(OdemeTalebi talep)
    {
        if (Tur(talep) == TalepTuru.Arac)
        {
            return string.Join(", ", TalebinAraclari(talep).Select(a => a.SasiNo));
        }

        Gemi? gemi = TalebinGemisi(talep);
        return gemi == null ? string.Empty : $"{gemi.Ad} (sefer {gemi.SeferNo})";
    }

    private List<BelgeBilgisi> KonuBilgileri(OdemeTalebi talep)
    {
        var bilgiler = new List<BelgeBilgisi>();

        if (Tur(talep) == TalepTuru.Arac)
        {
            foreach (Arac arac in TalebinAraclari(talep))
            {
                Gemi? geldigiGemi = _gemiler.IdIleGetir(arac.GemiId);
                string turVeRenk = string.Join(" / ", new[] { arac.Tur, arac.Renk }.Where(m => !string.IsNullOrWhiteSpace(m)));

                bilgiler.Add(new BelgeBilgisi("Şasi no", arac.SasiNo));
                bilgiler.Add(new BelgeBilgisi("Araç", turVeRenk.Length == 0 ? "-" : turVeRenk));
                bilgiler.Add(new BelgeBilgisi("Ağırlık", arac.AgirlikTon.ToString("0.###", Turkce) + " ton"));
                bilgiler.Add(new BelgeBilgisi("Geldiği gemi",
                    geldigiGemi == null ? "-" : $"{geldigiGemi.Ad} (sefer {geldigiGemi.SeferNo})"));
                bilgiler.Add(new BelgeBilgisi("Saha girişi", Tarih(arac.SahaGirisZamani)));
            }
            return bilgiler;
        }

        Gemi? gemi = TalebinGemisi(talep);
        if (gemi == null)
        {
            return bilgiler;
        }

        bilgiler.Add(new BelgeBilgisi("Gemi", gemi.Ad));
        bilgiler.Add(new BelgeBilgisi("Sefer no", gemi.SeferNo));
        bilgiler.Add(new BelgeBilgisi("Rıhtım", _rihtimlar.IdIleGetir(gemi.RihtimId)?.Numara.ToString(Turkce) ?? "-"));
        bilgiler.Add(new BelgeBilgisi("Yanaşma", Tarih(gemi.YanasmaZamani)));
        if (gemi.BosaltmaBitisZamani != null)
        {
            bilgiler.Add(new BelgeBilgisi("Boşaltma bitişi", Tarih(gemi.BosaltmaBitisZamani.Value)));
        }
        if (gemi.AyrilisZamani != null)
        {
            bilgiler.Add(new BelgeBilgisi("Ayrılış", Tarih(gemi.AyrilisZamani.Value)));
        }
        return bilgiler;
    }

    private static List<KalemSatiri> Kalemler(OdemeTalebi talep) =>
        talep.Kalemler
            .Select(k => new KalemSatiri(k.Aciklama, k.UcretTuru, k.Miktar, k.BirimFiyatUsd, k.TutarUsd))
            .ToList();

    private List<Arac> TalebinAraclari(OdemeTalebi talep) =>
        OdemeTalebiServisi.TalepAraclari(talep)
            .Select(id => _araclar.IdIleGetir(id))
            .OfType<Arac>()
            .ToList();

    private Gemi? TalebinGemisi(OdemeTalebi talep) =>
        talep.GemiId == null ? null : _gemiler.IdIleGetir(talep.GemiId.Value);

    private string KullaniciAdi(int kullaniciId) =>
        _kullanicilar.IdIleGetir(kullaniciId)?.AdSoyad ?? string.Empty;

    private static string Tarih(DateTime zaman) => zaman.ToString("dd.MM.yyyy HH:mm", Turkce);
}
