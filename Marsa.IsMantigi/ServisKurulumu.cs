using Marsa.IsMantigi.Servisler;
using Marsa.IsMantigi.YapayZeka;
using Marsa.VeriErisim;
using Marsa.VeriErisim.Depolar;
using Marsa.VeriErisim.Varliklar;
using Microsoft.EntityFrameworkCore;

namespace Marsa.IsMantigi;

/// <summary>
/// Uygulama açılırken veritabanı bağlantısını ve tüm servisleri bir kere hazırlar.
/// Arayüz sadece bu sınıfla konuşur; veritabanına doğrudan erişmez.
/// </summary>
public class ServisKurulumu
{
    public AyarServisi AyarServisi { get; }
    public UcretServisi UcretServisi { get; }
    public OdemeTalebiServisi OdemeTalebiServisi { get; }
    public MakbuzServisi MakbuzServisi { get; }
    public AracServisi AracServisi { get; }
    public GemiServisi GemiServisi { get; }
    public TanimServisi TanimServisi { get; }
    public KullaniciServisi KullaniciServisi { get; }
    public GirisServisi GirisServisi { get; }
    public KayitServisi KayitServisi { get; }
    public YonetimServisi YonetimServisi { get; }
    public YardimServisi YardimServisi { get; }
    public OzetServisi OzetServisi { get; }
    public TahsilatServisi TahsilatServisi { get; }
    public RaporServisi RaporServisi { get; }
    public AsistanServisi AsistanServisi { get; }

#if DEBUG
    /// <summary>Sunum için örnek veri yükleyici. SADECE Debug derlemesinde vardır; setup'a (Release) girmez.</summary>
    public OrnekVeriServisi OrnekVeriServisi { get; }
#endif

    private readonly MarsaDbContext _db;

    public ServisKurulumu()
    {
        // MARSA_BAGLANTI varsa o, yoksa bu bilgisayardaki LocalDB (setup ile kurulan bilgisayar)
        var secenekler = new DbContextOptionsBuilder<MarsaDbContext>()
            .UseSqlServer(Baglanti.Getir())
            .Options;

        var db = new MarsaDbContext(secenekler);
        _db = db;

        var araclar = new AracRepository(db);
        var talepler = new OdemeTalebiRepository(db);
        var gemiler = new Repository<Gemi>(db);
        var kullanicilar = new Repository<Kullanici>(db);
        var makbuzlar = new Repository<Makbuz>(db);
        var rihtimlar = new Repository<Rihtim>(db);
        var acenteler = new Repository<Acente>(db);

        // Bütün servisler aynı saati kullanır. Program çalışırken bu her zaman gerçek saattir
        // (sadece Debug'daki örnek veri yükleyici geçici olarak ayarlayabilir).
        var saat = new ProgramSaati();

        AyarServisi = new AyarServisi(new Repository<Ayar>(db));
        UcretServisi = new UcretServisi(araclar, gemiler, new Repository<Tarife>(db), AyarServisi, saat);
        OdemeTalebiServisi = new OdemeTalebiServisi(talepler, araclar, gemiler, UcretServisi, saat);
        var tuccarlar = new Repository<Tuccar>(db);

        MakbuzServisi = new MakbuzServisi(makbuzlar, talepler, araclar, UcretServisi, saat);
        AracServisi = new AracServisi(araclar, gemiler, tuccarlar, UcretServisi, OdemeTalebiServisi, saat);
        GemiServisi = new GemiServisi(gemiler, rihtimlar, acenteler, OdemeTalebiServisi, saat);
        TanimServisi = new TanimServisi(tuccarlar, acenteler, gemiler, araclar, kullanicilar, talepler);
        KullaniciServisi = new KullaniciServisi(kullanicilar, tuccarlar);
        GirisServisi = new GirisServisi(kullanicilar);
        KayitServisi = new KayitServisi(kullanicilar, tuccarlar);
        YonetimServisi = new YonetimServisi(kullanicilar, tuccarlar, acenteler, araclar, gemiler, new Repository<Tarife>(db));
        YardimServisi = new YardimServisi(AyarServisi);
        OzetServisi = new OzetServisi(gemiler, araclar, talepler, makbuzlar,
            rihtimlar, new Repository<OdemeTalebiKalemi>(db));
        TahsilatServisi = new TahsilatServisi(talepler, makbuzlar, araclar, gemiler, tuccarlar, acenteler,
            kullanicilar, rihtimlar, MakbuzServisi, saat);
        RaporServisi = new RaporServisi(TahsilatServisi);

#if DEBUG
        OrnekVeriServisi = new OrnekVeriServisi(saat, KullaniciServisi, KayitServisi, TanimServisi, GemiServisi,
            AracServisi, OdemeTalebiServisi, MakbuzServisi, TahsilatServisi);
#endif

        // Yapay zekâ: MARSA_YZ_ANAHTARI varsa Google Gemini, yoksa bu bilgisayardaki Ollama
        AsistanServisi = new AsistanServisi(YapayZekaSecici.Olustur(), AracServisi, OdemeTalebiServisi, UcretServisi,
            GemiServisi, TahsilatServisi, RaporServisi, AyarServisi, saat);
    }

    /// <summary>
    /// Veritabanı yoksa oluşturur, eksik migration'ları uygular (tablolar ve başlangıç verisi: rıhtımlar,
    /// ayarlar, örnek tarifeler). Veritabanı güncelse hiçbir şey yapmaz. Uygulama açılırken bir kere çağrılır.
    /// Bağlanılamazsa anlaşılır Türkçe mesajla InvalidOperationException fırlatır.
    /// </summary>
    public void VeritabaniniHazirla()
    {
        try
        {
            _db.Database.Migrate();
        }
        catch (Exception ex)
        {
            throw new InvalidOperationException(BaglantiHatasiniAcikla(ex), ex);
        }
    }

    /// <summary>
    /// Veritabanı hatasını kullanıcının anlayacağı mesaja çevirir. LocalDB hiç kurulu değilse
    /// veya başlatılamıyorsa SQL istemcisinin hata metninde "Local Database Runtime" geçer.
    /// </summary>
    public static string BaglantiHatasiniAcikla(Exception hata)
    {
        string metin = string.Join(" ", HataZinciri(hata).Select(h => h.Message));
        if (metin.Contains("Local Database Runtime", StringComparison.OrdinalIgnoreCase))
        {
            return "SQL Server LocalDB bulunamadı veya başlatılamadı. Marsa'yı kurulum dosyasıyla yeniden kurun.";
        }
        return "Veritabanına bağlanılamadı: " + hata.Message;
    }

    // Hata ve içindeki hatalar (asıl neden genellikle en içtedir)
    private static IEnumerable<Exception> HataZinciri(Exception hata)
    {
        for (Exception? h = hata; h != null; h = h.InnerException)
        {
            yield return h;
        }
    }
}