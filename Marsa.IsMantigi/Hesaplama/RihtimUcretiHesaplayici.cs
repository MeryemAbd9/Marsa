namespace Marsa.IsMantigi.Hesaplama;

/// <summary>
/// Gemi için rıhtım ücretini hesaplar.
/// </summary>
public class RihtimUcretiHesaplayici
{
    private readonly RihtimUcretiAyarlari _ayarlar;

    public RihtimUcretiHesaplayici(RihtimUcretiAyarlari ayarlar)
    {
        _ayarlar = ayarlar;
    }

    public RihtimUcretiSonucu Hesapla(decimal bosAgirlikTon, DateTime yanasmaZamani, DateTime bosaltmaBitisZamani, DateTime ayrilisZamani)
    {
        // Kontroller
        if (bosAgirlikTon <= 0)
        {
            throw new ArgumentException("Gemi ağırlığı sıfırdan büyük olmalıdır.");
        }
        if (bosaltmaBitisZamani < yanasmaZamani)
        {
            throw new ArgumentException("Boşaltma bitişi, yanaşmadan önce olamaz.");
        }
        if (ayrilisZamani < bosaltmaBitisZamani)
        {
            throw new ArgumentException("Ayrılış, boşaltma bitişinden önce olamaz.");
        }

        var sonuc = new RihtimUcretiSonucu();

        // 1) Boşaltma günleri: normal ücret
        sonuc.GunlukUcret = bosAgirlikTon * _ayarlar.TonBasinaGunlukUcret;
        sonuc.BosaltmaGunu = GunHesabi.TamGunSayisi(yanasmaZamani, bosaltmaBitisZamani);
        sonuc.BosaltmaUcreti = sonuc.GunlukUcret * sonuc.BosaltmaGunu;

        // 2) Gecikme: sadece mühlet geçildiyse
        TimeSpan bekleme = ayrilisZamani - bosaltmaBitisZamani;

        if (bekleme.TotalHours > _ayarlar.MuhletSaat)
        {
            sonuc.GecikmeGunu = GunHesabi.TamGunSayisi(bosaltmaBitisZamani, ayrilisZamani);

            if (sonuc.GecikmeGunu > _ayarlar.TripleGunEsigi)
            {
                sonuc.Carpan = _ayarlar.TripleCarpani;
            }
            else
            {
                sonuc.Carpan = _ayarlar.MuzaafCarpani;
            }

            sonuc.GecikmeUcreti = sonuc.GunlukUcret * sonuc.GecikmeGunu * sonuc.Carpan;
        }

        return sonuc;
    }
}