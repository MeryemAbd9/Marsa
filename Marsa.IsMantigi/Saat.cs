namespace Marsa.IsMantigi;

/// <summary>
/// Servislerin "şu an"ı aldığı yer. Servisler DateTime.Now yerine bunu kullanır;
/// böylece testlerde ve örnek veri yüklerken zaman belirlenebilir.
/// </summary>
public interface ISaat
{
    /// <summary>Şu anki tarih ve saat.</summary>
    DateTime Simdi { get; }
}

/// <summary>Bilgisayarın gerçek saati. Servise saat verilmezse bu kullanılır.</summary>
public sealed class SistemSaati : ISaat
{
    /// <summary>Paylaşılan tek örnek (durumu yok).</summary>
    public static readonly SistemSaati Ornek = new();

    public DateTime Simdi => DateTime.Now;
}

/// <summary>
/// Programın saati: her zaman gerçek saati verir.
/// SADECE Debug derlemesinde, sunum için örnek veri yükleyici (OrnekVeriServisi) bu saati geçici olarak
/// geçmiş bir ana ayarlayabilir; iş bitince (hata olsa bile) gerçek saate geri döndürür.
/// Release derlemesinde (setup) ayarlama kodu hiç yoktur.
/// </summary>
public sealed class ProgramSaati : ISaat
{
#if DEBUG
    private DateTime? _ayarlanan;

    public DateTime Simdi => _ayarlanan ?? DateTime.Now;

    /// <summary>Saat ayarlanmış mı (örnek veri yüklenirken true).</summary>
    public bool AyarliMi => _ayarlanan != null;

    // Sadece bu proje (örnek veri yükleyici) çağırabilir; arayüz ve diğer projeler çağıramaz
    internal void Ayarla(DateTime zaman) => _ayarlanan = zaman;

    internal void GercekSaateDon() => _ayarlanan = null;
#else
    public DateTime Simdi => DateTime.Now;
#endif
}
