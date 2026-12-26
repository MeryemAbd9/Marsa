using DevExpress.Drawing;
using DevExpress.Drawing.Printing;
using DevExpress.XtraPrinting;
using DevExpress.XtraPrinting.Drawing;
using DevExpress.XtraReports.UI;
using Marsa.IsMantigi.Servisler;

namespace Marsa.Arayuz.DxEkranlar;

/// <summary>
/// Tahsilat makbuzu (DevExpress XtraReports). Kodla kurulur, veriyi sadece MakbuzBelgesi'nden alır.
/// A4 dikey; birimler inçin yüzde biridir (727 = kenar boşlukları çıkınca kalan genişlik).
/// </summary>
public class MakbuzRaporu : XtraReport
{
    private const float Genislik = 727f;
    private const float SatirYuksekligi = 18f;

    // Kağıt beyaz olduğu için açık tema renkleri
    private static readonly Color Lacivert = ColorTranslator.FromHtml("#0C3B66");
    private static readonly Color Yazi = ColorTranslator.FromHtml("#1F2A37");
    private static readonly Color Soluk = ColorTranslator.FromHtml("#5B6B7C");
    private static readonly Color NotRengi = ColorTranslator.FromHtml("#3A4756");
    private static readonly Color Cizgi = ColorTranslator.FromHtml("#C9D3DD");
    private static readonly Color BaslikZemini = ColorTranslator.FromHtml("#EAF1F7");

    private readonly DetailBand _detay = new();

    public MakbuzRaporu(MakbuzBelgesi belge, Image logo)
    {
        // DisplayName, önizlemeden PDF kaydederken önerilen dosya adıdır
        DisplayName = belge.MakbuzNo;
        PaperKind = DXPaperKind.A4;
        // Üstte geniş boşluk: DevExpress deneme sürümü filigranını sayfanın en üstüne yazar,
        // makbuz başlığı bu boşluğun altında kalır ve filigranla çakışmaz (1,4 inç)
        Margins = new DXMargins(50, 50, 140, 50);
        Bands.Add(_detay);

        float y = BaslikEkle(belge, logo);
        y = TarafBilgileriEkle(belge, y + 14);
        y = KonuEkle(belge, y + 14);
        y = KalemTablosuEkle(belge, y + 14);
        y = AltBilgiEkle(belge, y + 26);

        _detay.HeightF = y;
    }

    // Logo, sistem adı, "TAHSİLAT MAKBUZU", makbuz no ve ödeme tarihi
    private float BaslikEkle(MakbuzBelgesi belge, Image logo)
    {
        _detay.Controls.Add(new XRPictureBox
        {
            BoundsF = new RectangleF(0, 0, 58, 58),
            ImageSource = new ImageSource(logo),
            Sizing = ImageSizeMode.ZoomImage
        });

        Etiket("Marsa", 68, 4, 330, 30, 18f, DXFontStyle.Bold, Lacivert);
        Etiket("Liman Araç Ücret Takip Sistemi", 68, 34, 330, 18, 9f, DXFontStyle.Regular, Soluk);

        Etiket("TAHSİLAT MAKBUZU", Genislik - 330, 2, 330, 26, 15f, DXFontStyle.Bold, Lacivert, TextAlignment.MiddleRight);
        Etiket("Makbuz no: " + belge.MakbuzNo, Genislik - 330, 30, 330, SatirYuksekligi, 10f, DXFontStyle.Bold, Yazi,
            TextAlignment.MiddleRight);
        Etiket("Ödeme tarihi: " + UcretGorunumu.Tarih(belge.OdemeTarihi), Genislik - 330, 48, 330, SatirYuksekligi, 9f,
            DXFontStyle.Regular, Yazi, TextAlignment.MiddleRight);

        return CizgiEkle(72, Lacivert, 2);
    }

    // Solda ödeyen, sağda talep bilgileri
    private float TarafBilgileriEkle(MakbuzBelgesi belge, float y)
    {
        const float yarim = Genislik / 2 - 10;

        float sol = AraBaslik("ÖDEYEN", 0, y, yarim);
        sol = BilgiSatiri(0, sol, yarim, belge.Tur == TalepTuru.Arac ? "Tüccar" : "Acente", belge.Odeyen);
        if (!string.IsNullOrWhiteSpace(belge.OdeyenTelefon))
        {
            sol = BilgiSatiri(0, sol, yarim, "Telefon", belge.OdeyenTelefon);
        }
        sol = BilgiSatiri(0, sol, yarim, "Ücret", belge.Tur == TalepTuru.Arac ? "Araç ücreti" : "Rıhtım ücreti");

        float sagX = Genislik - yarim;
        float sag = AraBaslik("ÖDEME TALEBİ", sagX, y, yarim);
        sag = BilgiSatiri(sagX, sag, yarim, "Talep no", belge.TalepNo);
        sag = BilgiSatiri(sagX, sag, yarim, "Talep tarihi", UcretGorunumu.Tarih(belge.TalepTarihi));
        sag = BilgiSatiri(sagX, sag, yarim, "Düzenleyen", belge.DuzenleyenAdi);

        return Math.Max(sol, sag);
    }

    private float KonuEkle(MakbuzBelgesi belge, float y)
    {
        y = AraBaslik(belge.Tur == TalepTuru.Arac ? "ARAÇ" : "GEMİ", 0, y, Genislik);
        foreach (BelgeBilgisi bilgi in belge.KonuBilgileri)
        {
            y = BilgiSatiri(0, y, Genislik, bilgi.Baslik, bilgi.Deger);
        }
        return y;
    }

    // Açıklama | Ücret türü | Gün | Birim fiyat | Tutar, en altta toplam
    private float KalemTablosuEkle(MakbuzBelgesi belge, float y)
    {
        y = AraBaslik("ÜCRET KALEMLERİ", 0, y, Genislik);
        float[] genislikler = [330, 110, 60, 110, 117];

        var tablo = new XRTable { BoundsF = new RectangleF(0, y, Genislik, 22 * (belge.Kalemler.Count + 2)) };
        tablo.BeginInit();

        tablo.Rows.Add(TabloSatiri(genislikler, true, BaslikZemini,
            "Açıklama", "Ücret türü", "Gün", "Birim fiyat", "Tutar (USD)"));

        foreach (KalemSatiri kalem in belge.Kalemler)
        {
            tablo.Rows.Add(TabloSatiri(genislikler, false, Color.White,
                kalem.Aciklama,
                UcretGorunumu.UcretTuruAdi(kalem.UcretTuru),
                kalem.Miktar.ToString(UcretGorunumu.Turkce),
                kalem.BirimFiyatUsd.ToString("N2", UcretGorunumu.Turkce),
                kalem.TutarUsd.ToString("N2", UcretGorunumu.Turkce)));
        }

        tablo.Rows.Add(TabloSatiri(genislikler, true, BaslikZemini,
            "TOPLAM", "", "", "", belge.ToplamUsd.ToString("N2", UcretGorunumu.Turkce)));

        tablo.EndInit();
        _detay.Controls.Add(tablo);
        return y + tablo.HeightF;
    }

    private static XRTableRow TabloSatiri(float[] genislikler, bool kalin, Color zemin, params string[] metinler)
    {
        var satir = new XRTableRow { HeightF = 22 };
        for (int i = 0; i < metinler.Length; i++)
        {
            // Sayılar sağa, yazılar sola yaslanır
            bool sayi = i >= 2;
            satir.Cells.Add(new XRTableCell
            {
                Text = metinler[i],
                WidthF = genislikler[i],
                Font = new DXFont("Segoe UI", 9f, kalin ? DXFontStyle.Bold : DXFontStyle.Regular),
                ForeColor = Yazi,
                BackColor = zemin,
                Borders = BorderSide.Bottom,
                BorderColor = Cizgi,
                Padding = new PaddingInfo(6, 6, 0, 0),
                TextAlignment = sayi ? TextAlignment.MiddleRight : TextAlignment.MiddleLeft,
                WordWrap = true
            });
        }
        return satir;
    }

    // Tahsil eden, imza yeri ve notlar
    private float AltBilgiEkle(MakbuzBelgesi belge, float y)
    {
        Etiket("Tahsil eden: " + belge.TahsilEdenAdi, 0, y, 360, SatirYuksekligi, 10f, DXFontStyle.Regular, Yazi);
        Etiket("İmza", Genislik - 220, y, 220, SatirYuksekligi, 9f, DXFontStyle.Regular, Soluk, TextAlignment.MiddleCenter);
        _detay.Controls.Add(new XRLine
        {
            BoundsF = new RectangleF(Genislik - 220, y + 46, 220, 2),
            ForeColor = Soluk,
            LineWidth = 1
        });
        y += 70;

        y = CizgiEkle(y, Cizgi, 1) + 6;
        string[] notlar =
        [
            "Tutarlar ABD doları (USD) cinsindendir.",
            "Fiyatlar örnektir; gerçek bir liman tarifesi değildir.",
            "Bu belge Marsa sistemiyle oluşturulmuştur."
        ];
        // Satır yüksekliği yazı boyuna göre bol verilir, satırlar birbirine değmez
        foreach (string not in notlar)
        {
            Etiket(not, 0, y, Genislik, 20, 9f, DXFontStyle.Regular, NotRengi);
            y += 22;
        }
        return y;
    }

    private float AraBaslik(string metin, float x, float y, float genislik)
    {
        Etiket(metin, x, y, genislik, 20, 9.5f, DXFontStyle.Bold, Lacivert);
        _detay.Controls.Add(new XRLine
        {
            BoundsF = new RectangleF(x, y + 20, genislik, 2),
            ForeColor = Cizgi,
            LineWidth = 1
        });
        return y + 26;
    }

    // Etiket solda (soluk), değer yanında
    private float BilgiSatiri(float x, float y, float genislik, string etiket, string deger)
    {
        const float etiketGenisligi = 110;
        Etiket(etiket, x, y, etiketGenisligi, SatirYuksekligi, 9f, DXFontStyle.Regular, Soluk);
        Etiket(deger, x + etiketGenisligi, y, genislik - etiketGenisligi, SatirYuksekligi, 9f, DXFontStyle.Bold, Yazi);
        return y + SatirYuksekligi;
    }

    private float CizgiEkle(float y, Color renk, int kalinlik)
    {
        _detay.Controls.Add(new XRLine
        {
            BoundsF = new RectangleF(0, y, Genislik, kalinlik + 2),
            ForeColor = renk,
            LineWidth = kalinlik
        });
        return y + kalinlik + 2;
    }

    private void Etiket(string metin, float x, float y, float genislik, float yukseklik, float boyut, DXFontStyle stil,
        Color renk, TextAlignment hiza = TextAlignment.MiddleLeft)
    {
        _detay.Controls.Add(new XRLabel
        {
            Text = metin,
            BoundsF = new RectangleF(x, y, genislik, yukseklik),
            Font = new DXFont("Segoe UI", boyut, stil),
            ForeColor = renk,
            TextAlignment = hiza,
            Padding = new PaddingInfo(0, 0, 0, 0),
            WordWrap = false
        });
    }
}
