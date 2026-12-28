using DevExpress.Utils;
using DevExpress.XtraCharts;
using Marsa.Arayuz.Kontroller;
using Marsa.IsMantigi.Servisler;

namespace Marsa.Arayuz.DxEkranlar;

/// <summary>
/// Günlük tahsilat çubuk grafiği (DevExpress ChartControl). Her gün tek çubuk:
/// gemi (rıhtım ücreti) ve araç ücreti üst üste, ayrı renkte. Renkler koyu temaya göre kodla verilir.
/// </summary>
public class TahsilatGrafigiKarti : YuvarlakPanel
{
    // Ana sayfadaki kartlarla aynı renkler: gemi mor, araç mavi
    private static readonly Color GemiRengi = Tema.KartMorVurgu;
    private static readonly Color AracRengi = Tema.KartMaviVurgu;

    private readonly ChartControl _grafik = new();
    private readonly Series _gemiSerisi = new("Gemi (rıhtım)", ViewType.StackedBar);
    private readonly Series _aracSerisi = new("Araç", ViewType.StackedBar);
    private readonly Font _baslikFontu = new("Segoe UI", 12f, FontStyle.Bold);
    private readonly Font _yaziFontu = new("Segoe UI", 9.5f);

    private string _aralikYazisi = "";
    private bool _tahsilatVar;

    public TahsilatGrafigiKarti()
    {
        DolguRengi = Tema.PanelZemini;
        KenarRengi = Tema.Kenarlik;
        Padding = new Padding(S(10), S(50), S(14), S(10));

        SeriHazirla(_gemiSerisi, GemiRengi);
        SeriHazirla(_aracSerisi, AracRengi);
        // Diyagram, seri eklenince oluşur; bu yüzden ayarlar serilerden sonra yapılır
        _grafik.Series.AddRange([_gemiSerisi, _aracSerisi]);
        GrafigiBoya();

        _grafik.Dock = DockStyle.Fill;
        Controls.Add(_grafik);
    }

    /// <summary>Raporun günlük tahsilatlarını çizer.</summary>
    public void Goster(TahsilatRaporu rapor)
    {
        _aralikYazisi = UcretGorunumu.Aralik(rapor.Baslangic, rapor.Bitis);

        _grafik.BeginInit();
        _gemiSerisi.Points.Clear();
        _aracSerisi.Points.Clear();
        foreach (GunlukTahsilat gun in rapor.Gunler)
        {
            _gemiSerisi.Points.Add(new SeriesPoint(gun.Gun, (double)gun.GemiUsd));
            _aracSerisi.Points.Add(new SeriesPoint(gun.Gun, (double)gun.AracUsd));
        }
        _grafik.EndInit();

        // Hiç tahsilat yoksa boş eksenler yerine kartın ortasında "Bu aralıkta tahsilat yok" yazar
        _tahsilatVar = rapor.ToplamUsd > 0;
        _grafik.Visible = _tahsilatVar;
        Invalidate();
    }

    // Ekran ölçeğine (DPI) göre piksel değeri
    private int S(int deger) => (int)Math.Round(deger * DeviceDpi / 96f);

    private static void SeriHazirla(Series seri, Color renk)
    {
        seri.ArgumentScaleType = ScaleType.DateTime;
        seri.ValueScaleType = ScaleType.Numerical;
        seri.LabelsVisibility = DefaultBoolean.False;

        var gorunum = (StackedBarSeriesView)seri.View;
        gorunum.Color = renk;
        gorunum.FillStyle.FillMode = FillMode.Solid;
        gorunum.Border.Visibility = DefaultBoolean.False;
        gorunum.BarWidth = 0.6;
    }

    // Grafiğin bütün yüzeyleri kartın rengine, yazılar temanın yazı renklerine boyanır
    private void GrafigiBoya()
    {
        _grafik.BackColor = Tema.PanelZemini;
        _grafik.BorderOptions.Visibility = DefaultBoolean.False;

        // Gösterge (lejant) sağ üstte, yan yana
        _grafik.Legend.Visibility = DefaultBoolean.True;
        _grafik.Legend.BackColor = Tema.PanelZemini;
        _grafik.Legend.TextColor = Tema.YaziSoluk;
        _grafik.Legend.Border.Visibility = DefaultBoolean.False;
        _grafik.Legend.AlignmentHorizontal = LegendAlignmentHorizontal.Right;
        _grafik.Legend.AlignmentVertical = LegendAlignmentVertical.TopOutside;
        _grafik.Legend.Direction = LegendDirection.LeftToRight;

        var diyagram = (XYDiagram)_grafik.Diagram;
        diyagram.DefaultPane.BackColor = Tema.PanelZemini;
        diyagram.DefaultPane.FillStyle.FillMode = FillMode.Solid;
        diyagram.DefaultPane.BorderVisible = false;

        // X ekseni: her gün bir çubuk, etiket "gün.ay"
        AxisX x = diyagram.AxisX;
        x.DateTimeScaleOptions.MeasureUnit = DateTimeMeasureUnit.Day;
        x.DateTimeScaleOptions.GridAlignment = DateTimeGridAlignment.Day;
        x.Label.TextPattern = "{A:dd.MM}";
        x.Label.TextColor = Tema.YaziSoluk;
        // Etiketler eğik yazılmaz; sığmayanlar atlanır (her gün bir çubuk durur)
        x.Label.ResolveOverlappingOptions.AllowRotate = false;
        x.Label.ResolveOverlappingOptions.AllowStagger = false;
        x.Label.ResolveOverlappingOptions.AllowHide = true;
        x.Color = Tema.Kenarlik;
        x.Tickmarks.Visible = false;
        x.Tickmarks.MinorVisible = false;

        // Y ekseni: USD, yatay çizgiler kenarlık renginde
        AxisY y = diyagram.AxisY;
        y.Label.TextPattern = "{V:N0}";
        y.Label.TextColor = Tema.YaziSoluk;
        y.Color = Tema.PanelZemini;
        y.GridLines.Visible = true;
        // Izgara çizgileri ince ve soluk: veriyi değil, sadece hizayı gösterir
        y.GridLines.Color = Color.FromArgb(150, Tema.Kenarlik);
        y.Tickmarks.Visible = false;
        y.Tickmarks.MinorVisible = false;
        y.WholeRange.AlwaysShowZeroLevel = true;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        var bicim = TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis;
        TextRenderer.DrawText(e.Graphics, "Günlük tahsilat (USD)", _baslikFontu, new Rectangle(S(18), S(13), S(260), S(28)),
            Tema.YaziAna, bicim | TextFormatFlags.Left);
        int sag = Math.Max(0, Width - S(18) - S(280));
        TextRenderer.DrawText(e.Graphics, _aralikYazisi, _yaziFontu, new Rectangle(sag, S(13), Width - S(18) - sag, S(28)),
            Tema.YaziSoluk, bicim | TextFormatFlags.Right);

        if (!_tahsilatVar)
        {
            TextRenderer.DrawText(e.Graphics, "Bu aralıkta tahsilat yok", _yaziFontu, ClientRectangle, Tema.YaziSoluk,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _baslikFontu.Dispose();
            _yaziFontu.Dispose();
        }
        base.Dispose(disposing);
    }
}
