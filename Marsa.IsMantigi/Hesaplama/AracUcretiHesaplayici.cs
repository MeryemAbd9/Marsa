using Marsa.VeriErisim.Enumlar;
using Marsa.VeriErisim.Varliklar;

namespace Marsa.IsMantigi.Hesaplama;

/// <summary>
/// Araç için boşaltma, garaj ve ardiye ücretini hesaplar.
/// </summary>
public class AracUcretiHesaplayici
{
    private readonly AracUcretiAyarlari _ayarlar;
    private readonly List<Tarife> _tarifeler;

    public AracUcretiHesaplayici(AracUcretiAyarlari ayarlar, IEnumerable<Tarife> tarifeler)
    {
        _ayarlar = ayarlar;
        _tarifeler = tarifeler.ToList();
    }

    public AracUcretiSonucu Hesapla(decimal agirlikTon, BosaltmaYontemi yontem, decimal degerUsd, DateTime girisZamani, DateTime cikisZamani)
    {
        // Kontroller
        if (agirlikTon <= 0)
        {
            throw new ArgumentException("Araç ağırlığı sıfırdan büyük olmalıdır.");
        }
        if (degerUsd <= 0)
        {
            throw new ArgumentException("Araç değeri sıfırdan büyük olmalıdır.");
        }
        if (cikisZamani < girisZamani)
        {
            throw new ArgumentException("Çıkış, girişten önce olamaz.");
        }

        var sonuc = new AracUcretiSonucu();

        // 1) Boşaltma: sadece mekanizmayla indirildiyse
        if (yontem == BosaltmaYontemi.Mekanizmayla)
        {
            sonuc.BosaltmaUcreti = AgirligaGoreFiyat(UcretTuru.Bosaltma, agirlikTon);
        }

        // 2) Garaj: her araç öder
        sonuc.GarajUcreti = AgirligaGoreFiyat(UcretTuru.Garaj, agirlikTon);

        // 3) Ardiye: sadece muafiyet süresi geçildiyse
        sonuc.SahadaKalinanGun = GunHesabi.TamGunSayisi(girisZamani, cikisZamani);

        if (sonuc.SahadaKalinanGun > _ayarlar.MuafiyetGunu)
        {
            int ilkUcretliGun = _ayarlar.CezaliMuafiyetGunu + 1;

            for (int gun = ilkUcretliGun; gun <= sonuc.SahadaKalinanGun; gun++)
            {
                sonuc.ArdiyeUcreti += GunlukArdiyeFiyati(gun);
                sonuc.ArdiyeGunu++;
            }
        }

        // 4) Tavan: araç değerinin yarısı
        sonuc.Tavan = degerUsd * _ayarlar.DegerTavanOrani;

        return sonuc;
    }

    private decimal AgirligaGoreFiyat(UcretTuru tur, decimal agirlikTon)
    {
        Tarife? tarife = _tarifeler.FirstOrDefault(t =>
            t.UcretTuru == tur &&
            agirlikTon > (t.MinAgirlikTon ?? 0) &&
            (t.MaxAgirlikTon == null || agirlikTon <= t.MaxAgirlikTon));

        if (tarife == null)
        {
            throw new InvalidOperationException($"{tur} için {agirlikTon} ton ağırlığa uygun tarife bulunamadı.");
        }

        return tarife.BirimFiyatUsd;
    }

    private decimal GunlukArdiyeFiyati(int gun)
    {
        Tarife? tarife = _tarifeler.FirstOrDefault(t =>
            t.UcretTuru == UcretTuru.Ardiye &&
            gun >= (t.BaslangicGunu ?? 1) &&
            (t.BitisGunu == null || gun <= t.BitisGunu));

        if (tarife == null)
        {
            throw new InvalidOperationException($"{gun}. gün için ardiye tarifesi bulunamadı.");
        }

        return tarife.BirimFiyatUsd;
    }
}