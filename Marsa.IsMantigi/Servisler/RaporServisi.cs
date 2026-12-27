using Marsa.IsMantigi.Guvenlik;
using Marsa.VeriErisim.Enumlar;
using Marsa.VeriErisim.Varliklar;

namespace Marsa.IsMantigi.Servisler;

/// <summary>
/// Raporlar ekranı için salt okunur tahsilat raporu. Hiçbir kaydı değiştirmez.
/// Makbuzları TahsilatServisi'nden alır (ödeyen, konu, tahsil eden aynı yerden gelsin), tarihe göre süzer ve toplar.
/// </summary>
public class RaporServisi
{
    /// <summary>Özel aralık en fazla bu kadar gün olabilir (grafikte günlük çubuklar okunur kalsın).</summary>
    public const int EnFazlaGun = 366;

    private readonly TahsilatServisi _tahsilatServisi;

    public RaporServisi(TahsilatServisi tahsilatServisi)
    {
        _tahsilatServisi = tahsilatServisi;
    }

    /// <summary>
    /// Hazır aralığın başlangıç ve bitiş günü. Hafta pazartesi başlar. Hafta ve ay bugüne kadar sayılır
    /// (gelecek günlerde tahsilat olmaz). Özel aralıkta verilen günler kullanılır.
    /// </summary>
    public static (DateTime Baslangic, DateTime Bitis) AralikHesapla(RaporAraligi aralik, DateTime bugun,
        DateTime? ozelBaslangic = null, DateTime? ozelBitis = null)
    {
        DateTime gun = bugun.Date;
        return aralik switch
        {
            RaporAraligi.Bugun => (gun, gun),
            // DayOfWeek pazar = 0; pazartesiye kaç gün geri gidileceği: pazartesi 0, ..., pazar 6
            RaporAraligi.BuHafta => (gun.AddDays(-(((int)gun.DayOfWeek + 6) % 7)), gun),
            RaporAraligi.BuAy => (new DateTime(gun.Year, gun.Month, 1), gun),
            RaporAraligi.Ozel => (
                ozelBaslangic?.Date ?? throw new ArgumentException("Başlangıç tarihini yazın."),
                ozelBitis?.Date ?? throw new ArgumentException("Bitiş tarihini yazın.")),
            _ => throw new ArgumentException("Rapor aralığı tanımlı değil.")
        };
    }

    /// <summary>
    /// Verilen günler arasındaki (ikisi de dahil) tahsilat raporu. Sadece Maliye ve Müdür görebilir.
    /// </summary>
    public TahsilatRaporu TahsilatRaporuGetir(Kullanici kullanici, DateTime baslangic, DateTime bitis)
    {
        YetkiKontrolu.Dogrula(YetkiKontrolu.RaporlariGorebilir(kullanici.Rol));

        DateTime ilkGun = baslangic.Date;
        DateTime sonGun = bitis.Date;
        if (ilkGun > sonGun)
        {
            throw new ArgumentException("Başlangıç tarihi bitiş tarihinden sonra olamaz.");
        }
        if ((sonGun - ilkGun).TotalDays + 1 > EnFazlaGun)
        {
            throw new ArgumentException($"Rapor aralığı en fazla {EnFazlaGun} gün olabilir.");
        }

        // Liste en yenisi önce gelir; sıra korunur
        List<MakbuzSatiri> makbuzlar = _tahsilatServisi.MakbuzlariGetir(kullanici)
            .Where(m => m.OdemeTarihi.Date >= ilkGun && m.OdemeTarihi.Date <= sonGun)
            .ToList();

        decimal gemi = makbuzlar.Where(m => m.Tur == TalepTuru.Gemi).Sum(m => m.TutarUsd);
        decimal arac = makbuzlar.Where(m => m.Tur == TalepTuru.Arac).Sum(m => m.TutarUsd);

        // Tahsilat olmayan günler de 0 ile yer alır; grafikte günler boşluksuz sıralanır
        int gunSayisi = (int)(sonGun - ilkGun).TotalDays + 1;
        List<GunlukTahsilat> gunler = Enumerable.Range(0, gunSayisi)
            .Select(i => ilkGun.AddDays(i))
            .Select(g => new GunlukTahsilat(g,
                makbuzlar.Where(m => m.OdemeTarihi.Date == g && m.Tur == TalepTuru.Gemi).Sum(m => m.TutarUsd),
                makbuzlar.Where(m => m.OdemeTarihi.Date == g && m.Tur == TalepTuru.Arac).Sum(m => m.TutarUsd)))
            .ToList();

        return new TahsilatRaporu(ilkGun, sonGun, gemi + arac, gemi, arac, makbuzlar.Count, gunler, makbuzlar);
    }
}
