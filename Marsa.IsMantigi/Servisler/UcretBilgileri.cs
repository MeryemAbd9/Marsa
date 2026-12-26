using Marsa.VeriErisim.Enumlar;

namespace Marsa.IsMantigi.Servisler;

/// <summary>
/// Ödeme talebinin kimin için çıktığı: araç ücreti (tüccar öder) veya rıhtım ücreti (acente öder).
/// </summary>
public enum TalepTuru
{
    Arac = 1,
    Gemi = 2
}

/// <summary>
/// Ödeme talepleri listesindeki bir satır. Konu: araç talebinde şasi numarası, gemi talebinde gemi adı ve sefer no.
/// </summary>
public record TalepSatiri(int Id, string TalepNo, DateTime DuzenlemeTarihi, TalepTuru Tur, string Odeyen, string Konu,
    decimal ToplamUsd, OdemeTalebiDurumu Durum, bool SuresiDolduMu);

/// <summary>
/// Talebin veya makbuzun tek bir kalemi.
/// </summary>
public record KalemSatiri(string Aciklama, UcretTuru UcretTuru, int Miktar, decimal BirimFiyatUsd, decimal TutarUsd);

/// <summary>
/// Seçilen talebin bütün bilgileri ve bu kullanıcının hangi düğmeleri kullanabileceği.
/// OdemeEngeli: kullanıcı ödeme alabilir ama talep şu an ödenemiyorsa nedeni (yoksa null).
/// MakbuzId: talep ödendiyse ve kullanıcı makbuzları görebiliyorsa makbuzun numarası.
/// </summary>
public record TalepDetayi(TalepSatiri Satir, List<KalemSatiri> Kalemler, string DuzenleyenAdi,
    bool OdenebilirMi, string? OdemeEngeli, bool IptalEdilebilirMi, int? MakbuzId, string? MakbuzNo);

/// <summary>
/// Makbuzlar listesindeki bir satır.
/// </summary>
public record MakbuzSatiri(int Id, string MakbuzNo, DateTime OdemeTarihi, string TalepNo, TalepTuru Tur,
    string Odeyen, string Konu, decimal TutarUsd, string TahsilEdenAdi);

/// <summary>
/// Makbuz belgesindeki "başlık: değer" satırı (örneğin "Şasi no: ...").
/// </summary>
public record BelgeBilgisi(string Baslik, string Deger);

/// <summary>
/// Yazdırılacak makbuzun bütün bilgileri. Rapor sadece bunu kullanır, veritabanına erişmez.
/// </summary>
public record MakbuzBelgesi(string MakbuzNo, DateTime OdemeTarihi, string TalepNo, DateTime TalepTarihi,
    TalepTuru Tur, string Odeyen, string? OdeyenTelefon, List<BelgeBilgisi> KonuBilgileri,
    List<KalemSatiri> Kalemler, decimal ToplamUsd, string DuzenleyenAdi, string TahsilEdenAdi);
