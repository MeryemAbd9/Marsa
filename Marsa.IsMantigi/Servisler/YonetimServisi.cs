using Marsa.IsMantigi.Guvenlik;
using Marsa.VeriErisim.Depolar;
using Marsa.VeriErisim.Enumlar;
using Marsa.VeriErisim.Varliklar;

namespace Marsa.IsMantigi.Servisler;

/// <summary>Ayarlar > Kullanıcılar listesindeki bir satır.</summary>
public record KullaniciSatiri(int Id, string AdSoyad, string KullaniciAdi, KullaniciRolu Rol, HesapDurumu Durum,
    bool SifreDegistirmeli, DateTime? SifreTalebiZamani, int? TuccarId, string? TuccarAdi, string? VergiKimlikNo,
    int TuccarAracSayisi, int TuccarinDigerHesapSayisi)
{
    /// <summary>Müdürün bakması gereken bir iş var mı (kayıt başvurusu veya şifre talebi)?</summary>
    public bool OnayBekliyorMu => Durum == HesapDurumu.OnayBekliyor || SifreTalebiZamani != null;
}

/// <summary>Ayarlar > Tüccarlar listesindeki bir satır.</summary>
public record TuccarSatiri(int Id, string AdSoyad, string? Telefon, string? VergiKimlikNo, int AracSayisi, int HesapSayisi);

/// <summary>Ayarlar > Acenteler listesindeki bir satır.</summary>
public record AcenteSatiri(int Id, string Ad, string? Telefon, int GemiSayisi);

/// <summary>Ayarlar > Tarifeler listesindeki bir satır (sadece okunur).</summary>
public record TarifeSatiri(int Id, UcretTuru UcretTuru, decimal? MinAgirlikTon, decimal? MaxAgirlikTon,
    int? BaslangicGunu, int? BitisGunu, decimal BirimFiyatUsd, DateTime GecerlilikBaslangici);

/// <summary>
/// Ayarlar ekranının listeleri (sadece Müdür). Sadece okur; ekleme, onaylama ve düzenleme
/// KullaniciServisi ile TanimServisi'ndedir.
/// </summary>
public class YonetimServisi
{
    private readonly IRepository<Kullanici> _kullanicilar;
    private readonly IRepository<Tuccar> _tuccarlar;
    private readonly IRepository<Acente> _acenteler;
    private readonly IRepository<Arac> _araclar;
    private readonly IRepository<Gemi> _gemiler;
    private readonly IRepository<Tarife> _tarifeler;

    public YonetimServisi(IRepository<Kullanici> kullanicilar, IRepository<Tuccar> tuccarlar, IRepository<Acente> acenteler,
        IRepository<Arac> araclar, IRepository<Gemi> gemiler, IRepository<Tarife> tarifeler)
    {
        _kullanicilar = kullanicilar;
        _tuccarlar = tuccarlar;
        _acenteler = acenteler;
        _araclar = araclar;
        _gemiler = gemiler;
        _tarifeler = tarifeler;
    }

    /// <summary>
    /// Bütün kullanıcılar. Müdürün bakması gerekenler (kayıt başvurusu, şifre talebi) en üstte, en eskisi önce.
    /// Tüccar hesaplarında bağlı tüccarın araç sayısı ve o tüccarın başka kaç hesabı olduğu da verilir:
    /// başkasının Vergi / Kimlik No'suyla yapılan başvuru böylece fark edilebilir.
    /// </summary>
    public List<KullaniciSatiri> KullanicilariGetir(Kullanici yapan)
    {
        Yetki(yapan);
        List<Kullanici> kullanicilar = _kullanicilar.TumunuGetir();
        Dictionary<int, Tuccar> tuccarlar = _tuccarlar.TumunuGetir().ToDictionary(t => t.Id);
        Dictionary<int, int> aracSayilari = AracSayilari();

        return kullanicilar
            .Select(k =>
            {
                Tuccar? tuccar = k.TuccarId != null && tuccarlar.TryGetValue(k.TuccarId.Value, out Tuccar? t) ? t : null;
                int digerHesap = tuccar == null ? 0 : kullanicilar.Count(d => d.TuccarId == tuccar.Id && d.Id != k.Id);
                return new KullaniciSatiri(k.Id, k.AdSoyad, k.KullaniciAdi, k.Rol, k.Durum, k.SifreDegistirmeli,
                    k.SifreTalebiZamani, k.TuccarId, tuccar?.AdSoyad, tuccar?.VergiKimlikNo,
                    tuccar == null ? 0 : aracSayilari.GetValueOrDefault(tuccar.Id), digerHesap);
            })
            .OrderByDescending(s => s.OnayBekliyorMu)
            .ThenBy(s => s.OnayBekliyorMu ? s.SifreTalebiZamani ?? DateTime.MinValue : DateTime.MinValue)
            .ThenBy(s => s.AdSoyad)
            .ToList();
    }

    public List<TuccarSatiri> TuccarlariGetir(Kullanici yapan)
    {
        Yetki(yapan);
        Dictionary<int, int> aracSayilari = AracSayilari();
        List<Kullanici> kullanicilar = _kullanicilar.TumunuGetir();

        return _tuccarlar.TumunuGetir()
            .Select(t => new TuccarSatiri(t.Id, t.AdSoyad, t.Telefon, t.VergiKimlikNo,
                aracSayilari.GetValueOrDefault(t.Id), kullanicilar.Count(k => k.TuccarId == t.Id)))
            .OrderBy(t => t.AdSoyad)
            .ToList();
    }

    public List<AcenteSatiri> AcenteleriGetir(Kullanici yapan)
    {
        Yetki(yapan);
        List<Gemi> gemiler = _gemiler.TumunuGetir();

        return _acenteler.TumunuGetir()
            .Select(a => new AcenteSatiri(a.Id, a.Ad, a.Telefon, gemiler.Count(g => g.AcenteId == a.Id)))
            .OrderBy(a => a.Ad)
            .ToList();
    }

    /// <summary>Tarifeler: ücret türü, sonra geçerlilik tarihi (yeni önce), sonra ağırlık ve gün sırasıyla.</summary>
    public List<TarifeSatiri> TarifeleriGetir(Kullanici yapan)
    {
        Yetki(yapan);
        return _tarifeler.TumunuGetir()
            .OrderBy(t => t.UcretTuru)
            .ThenByDescending(t => t.GecerlilikBaslangici)
            .ThenBy(t => t.MinAgirlikTon ?? 0)
            .ThenBy(t => t.BaslangicGunu ?? 0)
            .Select(t => new TarifeSatiri(t.Id, t.UcretTuru, t.MinAgirlikTon, t.MaxAgirlikTon, t.BaslangicGunu,
                t.BitisGunu, t.BirimFiyatUsd, t.GecerlilikBaslangici))
            .ToList();
    }

    private Dictionary<int, int> AracSayilari() =>
        _araclar.TumunuGetir().GroupBy(a => a.TuccarId).ToDictionary(g => g.Key, g => g.Count());

    private static void Yetki(Kullanici yapan) =>
        YetkiKontrolu.Dogrula(YetkiKontrolu.AyarlariYonetebilir(yapan.Rol));
}
