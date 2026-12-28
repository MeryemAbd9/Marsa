using Marsa.IsMantigi.Guvenlik;
using Marsa.VeriErisim.Depolar;
using Marsa.VeriErisim.Enumlar;
using Marsa.VeriErisim.Varliklar;

namespace Marsa.IsMantigi.Servisler;

/// <summary>Giriş ekranındaki "Kayıt ol" formunun bilgileri.</summary>
public record TuccarKayitBilgisi(string AdSoyad, string? Telefon, string VergiKimlikNo, string KullaniciAdi,
    string Sifre, string SifreTekrar);

/// <summary>
/// Giriş yapmadan kullanılan işlemler: tüccarın kendi kendine kayıt olması ve "Şifremi unuttum" talebi.
/// Bu yoldan SADECE Tüccar hesabı açılır; çalışanları sadece müdür ekler.
/// Hesap "Onay bekliyor" durumunda açılır; müdür onaylamadan giriş yapamaz.
/// </summary>
public class KayitServisi
{
    private readonly IRepository<Kullanici> _kullanicilar;
    private readonly IRepository<Tuccar> _tuccarlar;

    public KayitServisi(IRepository<Kullanici> kullanicilar, IRepository<Tuccar> tuccarlar)
    {
        _kullanicilar = kullanicilar;
        _tuccarlar = tuccarlar;
    }

    /// <summary>
    /// Tüccar kaydı. Aynı Vergi / Kimlik No ile tüccar kaydı varsa yeni tüccar açılmaz, hesap o kayda bağlanır
    /// (mevcut kaydın adı ve telefonu değişmez); müdür onaylarken bunu görür.
    /// </summary>
    public Kullanici TuccarKayitOl(TuccarKayitBilgisi bilgi)
    {
        // Önce bütün kurallar kontrol edilir; hiçbir şey yazılmadan hata verilsin (yarım kayıt kalmasın)
        if (string.IsNullOrWhiteSpace(bilgi.AdSoyad))
        {
            throw new ArgumentException("Ad soyad / firma adı boş olamaz.");
        }
        string vergiNo = HesapKurallari.VergiNoDuzenle(bilgi.VergiKimlikNo)
                         ?? throw new ArgumentException("Vergi / Kimlik No boş olamaz.");
        string kullaniciAdi = HesapKurallari.KullaniciAdiDuzenle(bilgi.KullaniciAdi);
        HesapKurallari.SifreKontrol(bilgi.Sifre, bilgi.SifreTekrar);
        if (_kullanicilar.TumunuGetir().Any(k => k.KullaniciAdi == kullaniciAdi))
        {
            throw new InvalidOperationException("Bu kullanıcı adı zaten kullanılıyor. Başka bir ad seçin.");
        }

        Tuccar? tuccar = _tuccarlar.TumunuGetir().FirstOrDefault(t => t.VergiKimlikNo == vergiNo);
        if (tuccar == null)
        {
            tuccar = new Tuccar
            {
                AdSoyad = bilgi.AdSoyad.Trim(),
                Telefon = string.IsNullOrWhiteSpace(bilgi.Telefon) ? null : bilgi.Telefon.Trim(),
                VergiKimlikNo = vergiNo
            };
            _tuccarlar.Ekle(tuccar);
        }

        var kullanici = new Kullanici
        {
            AdSoyad = bilgi.AdSoyad.Trim(),
            KullaniciAdi = kullaniciAdi,
            SifreHash = SifreHasher.Hashle(bilgi.Sifre),
            Rol = KullaniciRolu.Tuccar,
            Durum = HesapDurumu.OnayBekliyor,
            TuccarId = tuccar.Id
        };
        _kullanicilar.Ekle(kullanici);
        return kullanici;
    }

    /// <summary>
    /// "Şifremi unuttum": kullanıcı adı ve tüccarın Vergi / Kimlik No'su eşleşen aktif hesap için şifre talebi açar.
    /// Bilgiler yanlış da olsa doğru da olsa aynı şekilde sessizce biter; böylece hesabın var olup olmadığı belli olmaz.
    /// Zaten açık talep varsa yenisi açılmaz. Talebi müdür onaylar ve geçici şifreyi kullanıcıya kendisi iletir.
    /// </summary>
    public void SifreTalebiAc(string kullaniciAdi, string vergiKimlikNo)
    {
        if (string.IsNullOrWhiteSpace(kullaniciAdi) || string.IsNullOrWhiteSpace(vergiKimlikNo))
        {
            throw new ArgumentException("Kullanıcı adı ve Vergi / Kimlik No boş olamaz.");
        }

        string ad = kullaniciAdi.Trim().ToLowerInvariant();
        string vergiNo = vergiKimlikNo.Replace(" ", "").Trim();

        Kullanici? kullanici = _kullanicilar.TumunuGetir().FirstOrDefault(k => k.KullaniciAdi == ad);
        if (kullanici is not { Durum: HesapDurumu.Aktif, Rol: KullaniciRolu.Tuccar, TuccarId: not null }
            || kullanici.SifreTalebiZamani != null)
        {
            return;
        }

        Tuccar? tuccar = _tuccarlar.IdIleGetir(kullanici.TuccarId.Value);
        if (tuccar?.VergiKimlikNo == null || tuccar.VergiKimlikNo != vergiNo)
        {
            return;
        }

        kullanici.SifreTalebiZamani = DateTime.Now;
        _kullanicilar.Guncelle(kullanici);
    }
}
