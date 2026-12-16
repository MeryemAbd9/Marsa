using Marsa.IsMantigi.Hesaplama;
using Marsa.VeriErisim.Depolar;
using Marsa.VeriErisim.Sabitler;
using Marsa.VeriErisim.Varliklar;

namespace Marsa.IsMantigi.Servisler;

/// <summary>
/// Ayar tablosundaki kuralları okur ve hesaplayıcılar için hazırlar.
/// </summary>
public class AyarServisi
{
    private readonly IRepository<Ayar> _ayarlar;

    public AyarServisi(IRepository<Ayar> ayarlar)
    {
        _ayarlar = ayarlar;
    }

    public decimal Getir(string anahtar)
    {
        Ayar? ayar = _ayarlar.TumunuGetir().FirstOrDefault(a => a.Anahtar == anahtar);

        if (ayar == null)
        {
            throw new InvalidOperationException($"'{anahtar}' ayarı bulunamadı.");
        }

        return ayar.Deger;
    }

    public RihtimUcretiAyarlari RihtimAyarlari()
    {
        return new RihtimUcretiAyarlari
        {
            TonBasinaGunlukUcret = Getir(AyarAnahtarlari.RihtimTonBasinaUcret),
            MuhletSaat = (int)Getir(AyarAnahtarlari.BosaltmaSonrasiMuhletSaat),
            MuzaafCarpani = Getir(AyarAnahtarlari.MuzaafCarpani),
            TripleCarpani = Getir(AyarAnahtarlari.TripleCarpani),
            TripleGunEsigi = (int)Getir(AyarAnahtarlari.TripleGunEsigi)
        };
    }

    public AracUcretiAyarlari AracAyarlari()
    {
        return new AracUcretiAyarlari
        {
            MuafiyetGunu = (int)Getir(AyarAnahtarlari.MuafiyetGunu),
            CezaliMuafiyetGunu = (int)Getir(AyarAnahtarlari.CezaliMuafiyetGunu),
            DegerTavanOrani = Getir(AyarAnahtarlari.DegerTavanOrani)
        };
    }
}