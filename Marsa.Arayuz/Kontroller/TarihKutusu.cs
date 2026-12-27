using System.ComponentModel;
using System.Globalization;

namespace Marsa.Arayuz.Kontroller;

/// <summary>
/// Sadece tarih yazılan kutu (gün.ay.yıl). Saatli olanı ZamanKutusu'dur.
/// </summary>
public class TarihKutusu : MaskedTextBox
{
    private const string Bicim = "dd.MM.yyyy";

    public TarihKutusu() : base("00/00/0000")
    {
        // Maskedeki "/" işareti Türkçe kültürde nokta olarak görünür
        Culture = CultureInfo.GetCultureInfo("tr-TR");
        Tarih = DateTime.Today;
    }

    /// <summary>Kutudaki tarih. Yazılan tarih geçersizse anlaşılır bir hata verir.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public DateTime Tarih
    {
        get => DateTime.TryParseExact(Text, Bicim, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime tarih)
            ? tarih
            : throw new ArgumentException("Tarihi gün.ay.yıl olarak yazın (örn. 01.12.2026).");
        set => Text = value.ToString(Bicim, CultureInfo.InvariantCulture);
    }
}
