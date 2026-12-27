using DevExpress.Drawing;
using DevExpress.Drawing.Printing;
using DevExpress.XtraPrinting;
using DevExpress.XtraPrinting.Drawing;
using DevExpress.XtraReports.UI;
using Marsa.IsMantigi.Servisler;

namespace Marsa.Arayuz.DxEkranlar;

/// <summary>
/// Tahsilat raporu (DevExpress XtraReports): aralık, özet sayılar ve makbuz listesi. Kodla kurulur,
/// veriyi sadece TahsilatRaporu'ndan alır. Makbuz listesi birkaç sayfa sürebilir; sütun başlıkları her sayfada tekrar edilir.
/// A4 dikey; birimler inçin yüzde biridir (727 = kenar boşlukları çıkınca kalan genişlik).
/// </summary>
public class TahsilatRaporuBelgesi : XtraReport
{
    private const float Genislik = 727f;

    // Kağıt beyaz olduğu için makbuzdaki açık renkler
    private static readonly Color Lacivert = ColorTranslator.FromHtml("#0C3B66");
    private static readonly Color Yazi = ColorTranslator.FromHtml("#1F2A37");
    private static readonly Color Soluk = ColorTranslator.FromHtml("#5B6B7C");
    private static readonly Color Cizgi = ColorTranslator.FromHtml("#C9D3DD");
    private static readonly Color BaslikZemini = ColorTranslator.FromHtml("#EAF1F7");

    // Makbuz tablosunun sütunları: başlık, genişlik, sağa yaslı mı
    private static readonly (string Baslik, float Genislik, bool Sag)[] Sutunlar =
    [
        ("Makbuz no", 100, false),
        ("Ödeme tarihi", 105, false),
        ("Tür", 50, false),
        ("Ödeyen", 150, false),
        ("Araç / Gemi", 207, false),
        ("Tutar (USD)", 115, true)
    ];

    /// <summary>Rapordaki bir makbuz satırı; yazılar burada biçimlenir, rapor sadece gösterir.</summary>
    public sealed record Satir(string MakbuzNo, string Tarih, string Tur, string Odeyen, string Konu, string Tutar);

    public TahsilatRaporuBelgesi(TahsilatRaporu rapor, string hazirlayan, Image logo)
    {
        // DisplayName, önizlemeden PDF kaydederken önerilen dosya adıdır
        DisplayName = $"Tahsilat raporu {rapor.Baslangic:yyyy-MM-dd} - {rapor.Bitis:yyyy-MM-dd}";
        PaperKind = DXPaperKind.A4;
        // Üstte geniş boşluk: deneme sürümü filigranı sayfanın en üstüne yazılır, başlıkla çakışmasın
        Margins = new DXMargins(50, 50, 140, 60);

        var ustBilgi = new ReportHeaderBand();
        var sutunBasliklari = new GroupHeaderBand { RepeatEveryPage = true };
        var detay = new DetailBand();
        var altBilgi = new ReportFooterBand();
        var sayfaAlti = new PageFooterBand();
        Bands.AddRange([ustBilgi, sutunBasliklari, detay, altBilgi, sayfaAlti]);

        ustBilgi.HeightF = UstBilgiEkle(ustBilgi, rapor, hazirlayan, logo);
        sutunBasliklari.HeightF = SutunBasliklariEkle(sutunBasliklari);
        detay.HeightF = DetaySatiriEkle(detay);
        altBilgi.HeightF = AltBilgiEkle(altBilgi, rapor);
        sayfaAlti.HeightF = SayfaAltiEkle(sayfaAlti);

        DataSource = rapor.Makbuzlar
            .Select(m => new Satir(m.MakbuzNo, UcretGorunumu.Tarih(m.OdemeTarihi), UcretGorunumu.TurAdi(m.Tur),
                m.Odeyen, m.Konu, m.TutarUsd.ToString("N2", UcretGorunumu.Turkce)))
            .ToList();
    }

    // Logo, başlık, aralık, özet kutuları
    private static float UstBilgiEkle(Band bant, TahsilatRaporu rapor, string hazirlayan, Image logo)
    {
        bant.Controls.Add(new XRPictureBox
        {
            BoundsF = new RectangleF(0, 0, 58, 58),
            ImageSource = new ImageSource(logo),
            Sizing = ImageSizeMode.ZoomImage
        });
        Etiket(bant, "Marsa", 68, 4, 330, 30, 18f, DXFontStyle.Bold, Lacivert);
        Etiket(bant, "Liman Araç Ücret Takip Sistemi", 68, 34, 330, 18, 9f, DXFontStyle.Regular, Soluk);

        Etiket(bant, "TAHSİLAT RAPORU", Genislik - 360, 2, 360, 26, 15f, DXFontStyle.Bold, Lacivert, TextAlignment.MiddleRight);
        Etiket(bant, "Aralık: " + UcretGorunumu.Aralik(rapor.Baslangic, rapor.Bitis), Genislik - 360, 30, 360, 18, 10f,
            DXFontStyle.Bold, Yazi, TextAlignment.MiddleRight);
        Etiket(bant, $"Hazırlayan: {hazirlayan} · {UcretGorunumu.Tarih(DateTime.Now)}", Genislik - 360, 48, 360, 18, 9f,
            DXFontStyle.Regular, Soluk, TextAlignment.MiddleRight);
        CizgiEkle(bant, 72, Lacivert, 2);

        // Dört özet kutusu yan yana: başlık üstte soluk, değer altta kalın
        float y = 90;
        string[] basliklar = ["Toplam tahsilat", "Gemi tahsilatı", "Araç tahsilatı", "Makbuz sayısı"];
        string[] degerler =
        [
            UcretGorunumu.Para(rapor.ToplamUsd), UcretGorunumu.Para(rapor.GemiUsd), UcretGorunumu.Para(rapor.AracUsd),
            rapor.MakbuzSayisi.ToString("N0", UcretGorunumu.Turkce)
        ];
        const float bosluk = 12;
        float kutu = (Genislik - 3 * bosluk) / 4;
        for (int i = 0; i < 4; i++)
        {
            // Yazılar kutunun içinde (kutuya göre konumlanır)
            var panel = new XRPanel
            {
                BoundsF = new RectangleF(i * (kutu + bosluk), y, kutu, 54),
                BackColor = BaslikZemini,
                Borders = BorderSide.None
            };
            bant.Controls.Add(panel);
            Etiket(panel, basliklar[i], 10, 6, kutu - 20, 18, 8.5f, DXFontStyle.Regular, Soluk);
            Etiket(panel, degerler[i], 10, 24, kutu - 20, 24, 12f, DXFontStyle.Bold, Lacivert);
        }
        y += 54 + 22;

        Etiket(bant, "MAKBUZLAR", 0, y, Genislik, 20, 9.5f, DXFontStyle.Bold, Lacivert);
        return y + 24;
    }

    private static float SutunBasliklariEkle(Band bant)
    {
        XRTable tablo = Tablo(0);
        tablo.Rows.Add(TabloSatiri(true, BaslikZemini, Sutunlar.Select(s => s.Baslik).ToArray()));
        tablo.EndInit();
        bant.Controls.Add(tablo);
        return tablo.HeightF;
    }

    // Tek satır; her hücre makbuzun bir alanına bağlıdır, satır her makbuz için tekrarlanır
    private static float DetaySatiriEkle(Band bant)
    {
        XRTable tablo = Tablo(0);
        XRTableRow satir = TabloSatiri(false, Color.White, new string[Sutunlar.Length]);
        string[] alanlar = [nameof(Satir.MakbuzNo), nameof(Satir.Tarih), nameof(Satir.Tur), nameof(Satir.Odeyen),
            nameof(Satir.Konu), nameof(Satir.Tutar)];
        for (int i = 0; i < alanlar.Length; i++)
        {
            satir.Cells[i].ExpressionBindings.Add(new ExpressionBinding("BeforePrint", "Text", $"[{alanlar[i]}]"));
        }
        tablo.Rows.Add(satir);
        tablo.EndInit();
        bant.Controls.Add(tablo);
        return tablo.HeightF;
    }

    // Toplam satırı ve notlar
    private static float AltBilgiEkle(Band bant, TahsilatRaporu rapor)
    {
        float y = 0;
        if (rapor.MakbuzSayisi == 0)
        {
            Etiket(bant, "Bu aralıkta makbuz yok.", 0, 6, Genislik, 20, 9f, DXFontStyle.Italic, Soluk);
            y = 30;
        }
        else
        {
            XRTable tablo = Tablo(0);
            tablo.Rows.Add(TabloSatiri(true, BaslikZemini,
                "TOPLAM", "", "", "", $"{rapor.MakbuzSayisi} makbuz", rapor.ToplamUsd.ToString("N2", UcretGorunumu.Turkce)));
            tablo.EndInit();
            bant.Controls.Add(tablo);
            y = tablo.HeightF;
        }

        y += 20;
        string[] notlar =
        [
            "Tutarlar ABD doları (USD) cinsindendir. Gemi tahsilatı rıhtım ücretidir.",
            "Fiyatlar örnektir; gerçek bir liman tarifesi değildir.",
            "Bu rapor Marsa sistemiyle oluşturulmuştur."
        ];
        foreach (string not in notlar)
        {
            Etiket(bant, not, 0, y, Genislik, 20, 9f, DXFontStyle.Regular, Soluk);
            y += 22;
        }
        return y;
    }

    // Sayfa numarası: "Sayfa 1 / 3"
    private static float SayfaAltiEkle(Band bant)
    {
        bant.Controls.Add(new XRPageInfo
        {
            BoundsF = new RectangleF(Genislik - 200, 10, 200, 20),
            PageInfo = PageInfo.NumberOfTotal,
            TextFormatString = "Sayfa {0} / {1}",
            Font = new DXFont("Segoe UI", 8.5f),
            ForeColor = Soluk,
            TextAlignment = TextAlignment.MiddleRight
        });
        return 34;
    }

    private static XRTable Tablo(float y)
    {
        var tablo = new XRTable { BoundsF = new RectangleF(0, y, Genislik, 22) };
        tablo.BeginInit();
        return tablo;
    }

    private static XRTableRow TabloSatiri(bool kalin, Color zemin, params string?[] metinler)
    {
        var satir = new XRTableRow { HeightF = 22 };
        for (int i = 0; i < metinler.Length; i++)
        {
            satir.Cells.Add(new XRTableCell
            {
                Text = metinler[i] ?? "",
                WidthF = Sutunlar[i].Genislik,
                Font = new DXFont("Segoe UI", 8.5f, kalin ? DXFontStyle.Bold : DXFontStyle.Regular),
                ForeColor = Yazi,
                BackColor = zemin,
                Borders = BorderSide.Bottom,
                BorderColor = Cizgi,
                Padding = new PaddingInfo(5, 5, 0, 0),
                TextAlignment = Sutunlar[i].Sag ? TextAlignment.MiddleRight : TextAlignment.MiddleLeft,
                // Uzun ödeyen / gemi adı kesilmesin, satır uzasın
                WordWrap = true
            });
        }
        return satir;
    }

    private static void CizgiEkle(Band bant, float y, Color renk, int kalinlik)
    {
        bant.Controls.Add(new XRLine
        {
            BoundsF = new RectangleF(0, y, Genislik, kalinlik + 2),
            ForeColor = renk,
            LineWidth = kalinlik
        });
    }

    // Bant veya panel içine yazı ekler
    private static void Etiket(XRControl bant, string metin, float x, float y, float genislik, float yukseklik, float boyut,
        DXFontStyle stil, Color renk, TextAlignment hiza = TextAlignment.MiddleLeft)
    {
        bant.Controls.Add(new XRLabel
        {
            Text = metin,
            BoundsF = new RectangleF(x, y, genislik, yukseklik),
            Font = new DXFont("Segoe UI", boyut, stil),
            ForeColor = renk,
            BackColor = Color.Transparent,
            TextAlignment = hiza,
            Padding = new PaddingInfo(0, 0, 0, 0),
            WordWrap = false
        });
    }
}
