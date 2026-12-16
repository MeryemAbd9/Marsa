using Marsa.IsMantigi.Hesaplama;
using Marsa.VeriErisim.Depolar;
using Marsa.VeriErisim.Enumlar;
using Marsa.VeriErisim.Sabitler;
using Marsa.VeriErisim.Varliklar;

namespace Marsa.IsMantigi.Servisler;

/// <summary>
/// Araç kaydı, çıkışı ve 180 gün kontrolü.
/// </summary>
public class AracServisi
{
    private readonly AracRepository _araclar;
    private readonly AyarServisi _ayarServisi;

    public AracServisi(AracRepository araclar, AyarServisi ayarServisi)
    {
        _araclar = araclar;
        _ayarServisi = ayarServisi;
    }

    public Arac Kaydet(Arac arac)
    {
        if (string.IsNullOrWhiteSpace(arac.SasiNo))
        {
            throw new ArgumentException("Şasi numarası boş olamaz.");
        }
        if (arac.DegerUsd <= 0)
        {
            throw new ArgumentException("Araç değeri sıfırdan büyük olmalıdır.");
        }
        if (arac.BosaltmaYontemi == 0)
        {
            throw new ArgumentException("Boşaltma yöntemi seçilmelidir.");
        }
        if (arac.GemiId == 0 || arac.TuccarId == 0)
        {
            throw new ArgumentException("Gemi ve tüccar seçilmelidir.");
        }
        if (_araclar.SasiNoIleBul(arac.SasiNo) != null)
        {
            throw new InvalidOperationException("Bu şasi numarasıyla kayıtlı bir araç zaten var.");
        }

        arac.Durum = AracDurumu.Sahada;
        if (arac.SahaGirisZamani == default)
        {
            arac.SahaGirisZamani = DateTime.Now;
        }

        _araclar.Ekle(arac);
        return arac;
    }

    public void CikisYap(string sasiNo)
    {
        Arac arac = _araclar.SasiNoIleBul(sasiNo)
            ?? throw new InvalidOperationException($"'{sasiNo}' şasi numaralı araç bulunamadı.");

        if (arac.Durum != AracDurumu.Odendi)
        {
            throw new InvalidOperationException("Ödeme yapılmadan araç çıkış yapamaz.");
        }

        arac.SahaCikisZamani = DateTime.Now;
        arac.Durum = AracDurumu.Cikti;
        _araclar.Guncelle(arac);
    }

    public List<Arac> SuresiDolanAraclar()
    {
        int azamiGun = (int)_ayarServisi.Getir(AyarAnahtarlari.AzamiSahaGunu);

        return _araclar.SahadakiAraclar()
            .Where(a => a.Durum == AracDurumu.Sahada
                     && GunHesabi.TamGunSayisi(a.SahaGirisZamani, DateTime.Now) > azamiGun)
            .ToList();
    }

    public void LimanaDevret(string sasiNo)
    {
        Arac arac = _araclar.SasiNoIleBul(sasiNo)
            ?? throw new InvalidOperationException($"'{sasiNo}' şasi numaralı araç bulunamadı.");

        int azamiGun = (int)_ayarServisi.Getir(AyarAnahtarlari.AzamiSahaGunu);

        if (GunHesabi.TamGunSayisi(arac.SahaGirisZamani, DateTime.Now) <= azamiGun)
        {
            throw new InvalidOperationException($"Araç henüz {azamiGun} günü doldurmadı.");
        }

        arac.Durum = AracDurumu.LimanaDevredildi;
        _araclar.Guncelle(arac);
    }
}