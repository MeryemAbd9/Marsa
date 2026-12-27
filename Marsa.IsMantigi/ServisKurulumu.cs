using Marsa.IsMantigi.Servisler;
using Marsa.VeriErisim;
using Marsa.VeriErisim.Depolar;
using Marsa.VeriErisim.Varliklar;
using Microsoft.EntityFrameworkCore;
using System.Formats.Tar;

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
    public OzetServisi OzetServisi { get; }
    public TahsilatServisi TahsilatServisi { get; }
    public RaporServisi RaporServisi { get; }

    public ServisKurulumu()
    {
        string baglanti = Environment.GetEnvironmentVariable("MARSA_BAGLANTI")
            ?? throw new InvalidOperationException("MARSA_BAGLANTI ortam değişkeni bulunamadı.");

        var secenekler = new DbContextOptionsBuilder<MarsaDbContext>()
            .UseSqlServer(baglanti)
            .Options;

        var db = new MarsaDbContext(secenekler);

        var araclar = new AracRepository(db);
        var talepler = new OdemeTalebiRepository(db);
        var gemiler = new Repository<Gemi>(db);
        var kullanicilar = new Repository<Kullanici>(db);
        var makbuzlar = new Repository<Makbuz>(db);
        var rihtimlar = new Repository<Rihtim>(db);
        var acenteler = new Repository<Acente>(db);

        AyarServisi = new AyarServisi(new Repository<Ayar>(db));
        UcretServisi = new UcretServisi(araclar, gemiler, new Repository<Tarife>(db), AyarServisi);
        OdemeTalebiServisi = new OdemeTalebiServisi(talepler, araclar, gemiler, UcretServisi);
        var tuccarlar = new Repository<Tuccar>(db);

        MakbuzServisi = new MakbuzServisi(makbuzlar, talepler, araclar, UcretServisi);
        AracServisi = new AracServisi(araclar, gemiler, tuccarlar, UcretServisi, OdemeTalebiServisi);
        GemiServisi = new GemiServisi(gemiler, rihtimlar, acenteler, OdemeTalebiServisi);
        TanimServisi = new TanimServisi(tuccarlar, acenteler);
        KullaniciServisi = new KullaniciServisi(kullanicilar);
        GirisServisi = new GirisServisi(kullanicilar);
        OzetServisi = new OzetServisi(gemiler, araclar, talepler, makbuzlar,
            rihtimlar, new Repository<OdemeTalebiKalemi>(db));
        TahsilatServisi = new TahsilatServisi(talepler, makbuzlar, araclar, gemiler, tuccarlar, acenteler,
            kullanicilar, rihtimlar, MakbuzServisi);
        RaporServisi = new RaporServisi(TahsilatServisi);
    }
}