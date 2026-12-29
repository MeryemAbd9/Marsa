using Marsa.VeriErisim.Enumlar;

namespace Marsa.VeriErisim.Varliklar;

/// <summary>
/// Saha sorumlusunun çıkardığı ödeme talebi.
/// Araç ücretleri için tüccara, rıhtım ücreti için acenteye kesilir.
/// </summary>
public class OdemeTalebi
{
    public int Id { get; set; }

    public string TalepNo { get; set; } = string.Empty;

    public DateTime DuzenlemeTarihi { get; set; }

    public decimal ToplamUsd { get; set; }

    public OdemeTalebiDurumu Durum { get; set; } = OdemeTalebiDurumu.Bekliyor;

    // Araç ücretleri için
    public int? TuccarId { get; set; }
    public Tuccar? Tuccar { get; set; }

    // Rıhtım ücreti için
    public int? AcenteId { get; set; }
    public Acente? Acente { get; set; }

    public int? GemiId { get; set; }
    public Gemi? Gemi { get; set; }

    // Talebi kim çıkardı?
    public int DuzenleyenKullaniciId { get; set; }
    public Kullanici DuzenleyenKullanici { get; set; } = null!;

    public ICollection<OdemeTalebiKalemi> Kalemler { get; set; } = new List<OdemeTalebiKalemi>();

    public Makbuz? Makbuz { get; set; }
}