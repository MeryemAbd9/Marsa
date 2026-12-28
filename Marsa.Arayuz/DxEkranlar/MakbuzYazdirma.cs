using DevExpress.XtraReports.UI;
using Marsa.Arayuz.Kontroller;
using Marsa.IsMantigi.Servisler;

namespace Marsa.Arayuz.DxEkranlar;

/// <summary>
/// Makbuzun ve tahsilat raporunun baskı önizleme penceresini açar. Yazdırma ve PDF, pencerenin kendi düğmeleriyle yapılır.
/// </summary>
public static class MakbuzYazdirma
{
    public static void Onizle(MakbuzBelgesi belge)
    {
        using Bitmap logo = LogoCiz();
        using var rapor = new MakbuzRaporu(belge, logo);
        // Belge pencere açılmadan önce baştan sona üretilir (tek sayfa, kısa sürer).
        // Böylece önizleme, belgeyi uygulama boştayken (Application.Idle) parça parça üretmeye çalışmaz;
        // başka bir zamanlayıcı arayüzü meşgul etse bile "Please Wait" ekranında takılma olmaz.
        rapor.CreateDocument();

        using var arac = new ReportPrintTool(rapor);

        arac.PreviewForm.Text = $"Makbuz {belge.MakbuzNo} — Marsa";
        arac.ShowPreviewDialog();
    }

    /// <summary>
    /// Tahsilat raporunun önizleme penceresini açar. PDF, pencerenin "Dışa aktar" düğmesiyle kaydedilir.
    /// </summary>
    public static void RaporuOnizle(TahsilatRaporu rapor, string hazirlayan)
    {
        using Bitmap logo = LogoCiz();
        using var belge = new TahsilatRaporuBelgesi(rapor, hazirlayan, logo);
        // Makbuzdaki gibi belge pencere açılmadan önce baştan sona üretilir
        belge.CreateDocument();

        using var arac = new ReportPrintTool(belge);
        arac.PreviewForm.Text = $"Tahsilat raporu {UcretGorunumu.Aralik(rapor.Baslangic, rapor.Bitis)} — Marsa";
        arac.ShowPreviewDialog();
    }

    // Marsa çapa logosu kodla çizildiği için rapora resim olarak verilir
    private static Bitmap LogoCiz()
    {
        const int boyut = 240;
        var resim = new Bitmap(boyut, boyut);
        using var logo = new CapaLogo
        {
            Size = new Size(boyut, boyut),
            BackColor = Color.White,
            // Beyaz kâğıt için eski koyu mavi (ekran teması değişse de PDF belgeleri aynı kalır)
            CizgiRengi = ColorTranslator.FromHtml("#0C5283")
        };
        logo.DrawToBitmap(resim, new Rectangle(0, 0, boyut, boyut));
        return resim;
    }
}
