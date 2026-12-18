using Marsa.IsMantigi;

namespace Marsa.Arayuz;

internal static class Program
{
    [STAThread]
    static void Main()
    {
        ApplicationConfiguration.Initialize();

        ServisKurulumu servisler;

        try
        {
            servisler = new ServisKurulumu();

            // Hiç kullanıcı yoksa ilk müdür hesabını oluştur (şifre Windows ortam değişkeninden)
            string? ilkSifre = Environment.GetEnvironmentVariable("MARSA_ILK_SIFRE");
            if (!string.IsNullOrWhiteSpace(ilkSifre))
            {
                servisler.GirisServisi.IlkMuduruOlustur(ilkSifre);
            }
        }
        catch (Exception ex)
        {
            MessageBox.Show("Uygulama başlatılamadı:\n" + ex.Message, "Marsa",
                MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }

        Application.Run(new GirisFormu(servisler));
    }
}