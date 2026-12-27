using DevExpress.LookAndFeel;
using DevExpress.Utils;
using DevExpress.XtraEditors;
using DevExpress.XtraEditors.Controls;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Columns;
using DevExpress.XtraGrid.Views.Base;
using DevExpress.XtraGrid.Views.Grid;
using Marsa.Arayuz.Kontroller;

namespace Marsa.Arayuz.DxEkranlar;

/// <summary>
/// DevExpress GridControl'lerini uygulamanın koyu temasıyla boyar.
/// Genel skin KULLANILMAZ: renkler sadece verilen kontrole uygulanır, diğer ekranlar etkilenmez.
/// </summary>
public static class DxTema
{
    /// <summary>
    /// Salt okunur, tek satır seçilen, koyu temalı bir grid hazırlar.
    /// Filtre satırı, gruplama, sütun menüsü ve arama paneli kapalıdır (filtreler sayfanın üstündedir).
    /// </summary>
    public static (GridControl Grid, GridView Gorunum) YeniGrid(int dpi, float yaziBoyutu = 9.5f)
    {
        int S(int deger) => (int)Math.Round(deger * dpi / 96f);

        var grid = new GridControl { Dock = DockStyle.Fill };
        var gorunum = new GridView(grid);
        grid.MainView = gorunum;
        grid.ViewCollection.Add(gorunum);

        // Sadece bu kontrol için düz (skinsiz) görünüm: verdiğimiz renkler aynen uygulanır
        grid.LookAndFeel.UseDefaultLookAndFeel = false;
        grid.LookAndFeel.UseWindowsXPTheme = false;
        grid.LookAndFeel.Style = LookAndFeelStyle.Flat;

        // Davranış: salt okunur, tek satır
        gorunum.OptionsBehavior.Editable = false;
        gorunum.OptionsBehavior.ReadOnly = true;
        gorunum.OptionsSelection.MultiSelect = false;
        gorunum.OptionsSelection.EnableAppearanceFocusedCell = false;
        gorunum.OptionsSelection.EnableAppearanceHideSelection = false;
        gorunum.FocusRectStyle = DrawFocusRectStyle.None;

        // Kullanıcının değiştiremeyeceği sade tablo
        gorunum.OptionsView.ShowGroupPanel = false;
        gorunum.OptionsView.ShowIndicator = false;
        gorunum.OptionsView.ShowAutoFilterRow = false;
        gorunum.OptionsView.ShowVerticalLines = DefaultBoolean.False;
        gorunum.OptionsView.ShowHorizontalLines = DefaultBoolean.True;
        gorunum.OptionsView.EnableAppearanceEvenRow = false;
        gorunum.OptionsView.EnableAppearanceOddRow = false;
        gorunum.OptionsView.ColumnAutoWidth = true;
        gorunum.OptionsCustomization.AllowFilter = false;
        gorunum.OptionsCustomization.AllowGroup = false;
        gorunum.OptionsCustomization.AllowSort = false;
        gorunum.OptionsCustomization.AllowColumnMoving = false;
        gorunum.OptionsCustomization.AllowQuickHideColumns = false;
        gorunum.OptionsMenu.EnableColumnMenu = false;
        gorunum.OptionsFind.AllowFindPanel = false;
        gorunum.BorderStyle = BorderStyles.NoBorder;

        gorunum.RowHeight = S(36);
        gorunum.ColumnPanelRowHeight = S(32);

        // Düz görünümde hücre yazısı kenara yapışır; sağa yaslı bir sütun (Tutar) ile
        // yanındaki sola yaslı sütun bitişik görünmesin diye iki yana boşluk verilir
        int bosluk = S(10);
        gorunum.UserCellPadding = new Padding(bosluk, 0, bosluk, 0);
        gorunum.CustomDrawColumnHeader += (s, e) =>
        {
            if (e.Column != null)
            {
                e.Info.CaptionRect = new Rectangle(e.Bounds.X + bosluk, e.Info.CaptionRect.Y,
                    e.Bounds.Width - 2 * bosluk, e.Info.CaptionRect.Height);
            }
        };

        // Renkler (Tema'dan)
        var satirFontu = new Font("Segoe UI", yaziBoyutu);
        var baslikFontu = new Font("Segoe UI Semibold", yaziBoyutu);

        Boya(gorunum.Appearance.Empty, Tema.PanelZemini, Tema.YaziSoluk);
        Boya(gorunum.Appearance.Row, Tema.PanelZemini, Tema.YaziAna, satirFontu);
        Boya(gorunum.Appearance.FocusedRow, Tema.AktifMavi, Tema.YaziAna, satirFontu);
        Boya(gorunum.Appearance.SelectedRow, Tema.AktifMavi, Tema.YaziAna, satirFontu);
        Boya(gorunum.Appearance.HideSelectionRow, Tema.AktifMavi, Tema.YaziAna, satirFontu);
        Boya(gorunum.Appearance.HeaderPanel, Tema.Zemin, Tema.YaziSoluk, baslikFontu);
        gorunum.Appearance.HeaderPanel.BorderColor = Tema.Zemin;
        gorunum.Appearance.HeaderPanel.Options.UseBorderColor = true;
        Boya(gorunum.Appearance.HorzLine, Tema.Kenarlik, Tema.Kenarlik);
        Boya(gorunum.Appearance.VertLine, Tema.PanelZemini, Tema.PanelZemini);

        // Düz görünümün gri kaydırma çubuğu koyu kartta göze batar: koyu zemin üstüne yuvarlak tutamaç çizilir
        gorunum.CustomDrawScroll += (s, e) => KaydirmaCubugunuCiz(e, S(4));

        // Yatay kaydırma hiç çıkmaz: dar tabloda sütunlar SutunlariSigdir ile gizlenir.
        // (İki çubuk birlikte çıkınca köşede açık renkli bir kare de kalıyordu.)
        gorunum.HorzScrollVisibility = ScrollVisibility.Never;

        return (grid, gorunum);
    }

    /// <summary>Koyu temalı kaydırma çubuğu: kart renginde zemin, ortasında ince yuvarlak tutamaç.</summary>
    private static void KaydirmaCubugunuCiz(ScrollBarCustomDrawEventArgs e, int kenarPayi)
    {
        Graphics g = e.Cache.Graphics;
        using (var zemin = new SolidBrush(Tema.PanelZemini))
        {
            g.FillRectangle(zemin, e.Bounds);
        }

        Rectangle tutamac = e.Horizontal
            ? Rectangle.Inflate(e.ThumbBounds, 0, -kenarPayi)
            : Rectangle.Inflate(e.ThumbBounds, -kenarPayi, 0);
        if (tutamac.Width > 0 && tutamac.Height > 0)
        {
            var eskiYumusatma = g.SmoothingMode;
            g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            int yaricap = Math.Min(tutamac.Width, tutamac.Height) / 2;
            using var yol = Sekiller.YuvarlakDikdortgen(tutamac, Math.Max(1, yaricap));
            using var firca = new SolidBrush(TutamacRengi);
            g.FillPath(firca, yol);
            g.SmoothingMode = eskiYumusatma;
        }
        e.Handled = true;
    }

    // Kaydırma tutamacının rengi: kenarlık renginin biraz açığı (koyu zeminde görünür ama göze batmaz)
    private static readonly Color TutamacRengi = Color.FromArgb(0x3A, 0x5F, 0x80);

    /// <summary>
    /// Görünür bir sütun ekler. Genişlik, sütunlar arasındaki oran olarak kullanılır.
    /// Örnek metin verilirse (örn. "MK-2026-00000") sütun, bu metin ve başlık kesilmeden sığacak kadar daralabilir, daha fazla değil.
    /// </summary>
    public static GridColumn SutunEkle(GridView gorunum, string alanAdi, string baslik, int genislik, bool sagaYasli = false,
        string? ornekMetin = null, int enAz = 0)
    {
        GridColumn sutun = gorunum.Columns.AddVisible(alanAdi, baslik);
        sutun.Width = genislik;
        sutun.OptionsColumn.AllowEdit = false;

        // En küçük genişlik: başlık her zaman sığar; örnek metin verilirse o da sığar; enAz verilirse en az o kadar
        Font satirFontu = gorunum.Appearance.Row.Font;
        int yazi = ornekMetin == null ? 0 : TextRenderer.MeasureText(ornekMetin, satirFontu).Width;
        int baslikYazisi = TextRenderer.MeasureText(baslik, gorunum.Appearance.HeaderPanel.Font).Width;
        int olcekli = (int)Math.Round(enAz * gorunum.GridControl.DeviceDpi / 96f);
        sutun.MinWidth = Math.Max(Math.Max(yazi, baslikYazisi) + gorunum.UserCellPadding.Horizontal + 8, olcekli);

        HorzAlignment hiza = sagaYasli ? HorzAlignment.Far : HorzAlignment.Near;
        sutun.AppearanceCell.TextOptions.HAlignment = hiza;
        sutun.AppearanceHeader.TextOptions.HAlignment = hiza;
        sutun.AppearanceCell.TextOptions.Trimming = Trimming.EllipsisCharacter;
        return sutun;
    }

    /// <summary>
    /// Tablo daralınca sütunların en küçük genişlikleri toplamı sığmıyorsa, verilen sırayla sütun gizler
    /// (önce en önemsizi). Böylece kalan sütunlar ezilmez, kesilmez. Genişleyince gizlenenler geri gelir.
    /// </summary>
    public static void SutunlariSigdir(GridView gorunum, params GridColumn[] gizlenmeSirasi)
    {
        GridControl grid = gorunum.GridControl;
        // Dikey kaydırma çubuğu çıkabilir; onun yeri de düşülür
        int genislik = grid.ClientSize.Width - SystemInformation.VerticalScrollBarWidth - 4;
        if (genislik <= 0)
        {
            return;
        }

        var gizlenecek = new HashSet<GridColumn>();
        List<GridColumn> sutunlar = gorunum.Columns.Cast<GridColumn>().OrderBy(s => s.AbsoluteIndex).ToList();
        int toplam = sutunlar.Sum(s => s.MinWidth);
        foreach (GridColumn sutun in gizlenmeSirasi)
        {
            if (toplam <= genislik)
            {
                break;
            }
            gizlenecek.Add(sutun);
            toplam -= sutun.MinWidth;
        }

        // Bir sütunun sırası değişince DevExpress diğerlerini kaydırır; karışmasın diye önce hepsi gizlenir,
        // sonra görünecekler eklendikleri sırayla 0, 1, 2... diye yeniden dizilir (gizlenen geri gelince yeri kaymaz)
        gorunum.BeginUpdate();
        foreach (GridColumn sutun in sutunlar)
        {
            sutun.VisibleIndex = -1;
        }
        int sira = 0;
        foreach (GridColumn sutun in sutunlar.Where(s => !gizlenecek.Contains(s)))
        {
            sutun.VisibleIndex = sira++;
        }
        gorunum.EndUpdate();
    }

    private static void Boya(AppearanceObject gorunus, Color zemin, Color yazi, Font? font = null)
    {
        gorunus.BackColor = zemin;
        gorunus.ForeColor = yazi;
        gorunus.Options.UseBackColor = true;
        gorunus.Options.UseForeColor = true;
        if (font != null)
        {
            gorunus.Font = font;
            gorunus.Options.UseFont = true;
        }
    }
}
