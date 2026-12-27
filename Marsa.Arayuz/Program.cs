using Marsa.IsMantigi;

namespace Marsa.Arayuz;

internal static class Program
{
    /// <summary>
    /// Açılış sırası: servisler → veritabanı hazırlanır (yoksa oluşturulur) → hiç kullanıcı yoksa
    /// ilk kurulum penceresi (müdür şifresi) → giriş ekranı.
    /// </summary>
    [STAThread]
    static void Main()
    {
        ApplicationConfiguration.Initialize();

        ServisKurulumu servisler;
        try
        {
            // Bağlantı: MARSA_BAGLANTI varsa o, yoksa bu bilgisayardaki LocalDB
            servisler = new ServisKurulumu();
        }
        catch (Exception ex)
        {
            HataGoster("Uygulama başlatılamadı:\n" + ex.Message);
            return;
        }

        // Veritabanı yoksa oluşturulur, eksik migration'lar uygulanır; bu sırada küçük bir pencere görünür
        using (var acilis = new AcilisFormu(servisler.VeritabaniniHazirla))
        {
            acilis.ShowDialog();
            if (acilis.Hata != null)
            {
                HataGoster(acilis.Hata.Message);
                return;
            }
        }

        try
        {
            // Geliştirme bilgisayarında ilk müdür şifresi ortam değişkeninden de verilebilir
            string? ilkSifre = Environment.GetEnvironmentVariable("MARSA_ILK_SIFRE");
            if (!string.IsNullOrWhiteSpace(ilkSifre))
            {
                servisler.GirisServisi.IlkMuduruOlustur(ilkSifre);
            }

            // Hiç kullanıcı yoksa müdür şifresi ilk kurulum penceresinde belirlenir; kapatılırsa uygulama açılmaz
            if (servisler.GirisServisi.IlkKurulumGerekliMi())
            {
                using var ilkKurulum = new IlkKurulumFormu(servisler.GirisServisi);
                if (ilkKurulum.ShowDialog() != DialogResult.OK)
                {
                    return;
                }
            }
        }
        catch (Exception ex)
        {
            HataGoster("Uygulama başlatılamadı:\n" + ex.Message);
            return;
        }

        Application.Run(new GirisFormu(servisler));
    }

    private static void HataGoster(string mesaj)
    {
        MessageBox.Show(mesaj, "Marsa", MessageBoxButtons.OK, MessageBoxIcon.Error);
    }
}
