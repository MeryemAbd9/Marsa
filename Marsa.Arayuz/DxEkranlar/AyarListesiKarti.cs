using System.ComponentModel;
using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Columns;
using DevExpress.XtraGrid.Views.Base;
using DevExpress.XtraGrid.Views.Grid;
using Marsa.Arayuz.Kontroller;

namespace Marsa.Arayuz.DxEkranlar;

/// <summary>Ayarlar tablolarına verilen satırların ortak noktası: kaydın numarası.</summary>
public interface IAyarSatiri
{
    int Id { get; }
}

/// <summary>
/// Ayarlar ekranındaki tablo kartı (DevExpress GridControl): başlık, sağ üstte sayı, satır seçimi.
/// Kullanıcılar, tüccarlar, acenteler ve tarifeler için aynı kart kullanılır; sütunları sayfa ekler.
/// Bir sütun renkli durum etiketiyle çizilebilir (EtiketSutunu).
/// </summary>
public class AyarListesiKarti : YuvarlakPanel
{
    private readonly GridControl _grid;
    private readonly GridView _gorunum;
    private readonly Font _baslikFontu = new("Segoe UI", 12f, FontStyle.Bold);
    private readonly Font _sayiFontu = new("Segoe UI", 9.5f);
    private readonly Font _etiketFontu = new("Segoe UI Semibold", 8.5f);
    private readonly List<(int Sira, GridColumn Sutun)> _gizlenmeSirasi = [];

    private GridColumn? _etiketSutunu;
    private Func<object, (string Ad, Color Renk)>? _etiketBilgisi;
    private IReadOnlyList<IAyarSatiri> _satirlar = [];
    private string _bosYazi = "";
    private bool _dolduruluyor;

    /// <summary>Kartın başlığı (örn. "Kullanıcılar").</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string Baslik { get; set; } = "";

    /// <summary>Sağ üstteki sayı yazısı; örn. sayi => $"{sayi} kullanıcı".</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Func<int, string> SayiYazisi { get; set; } = sayi => sayi.ToString();

    /// <summary>Başlığın yanında küçük turuncu yazı (örn. "2 onay bekliyor"); boşsa görünmez.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string Vurgu { get; set; } = "";

    /// <summary>Seçili satırın numarası; seçim yoksa null.</summary>
    public int? SeciliId { get; private set; }

    /// <summary>Seçim değişince veya liste yenilenince çalışır.</summary>
    public event EventHandler? SecimDegisti;

    public AyarListesiKarti()
    {
        DolguRengi = Tema.PanelZemini;
        KenarRengi = Tema.Kenarlik;
        Padding = new Padding(S(14), S(54), S(14), S(14));

        (_grid, _gorunum) = DxTema.YeniGrid(DeviceDpi);
        _gorunum.FocusedRowChanged += Gorunum_FocusedRowChanged;
        _gorunum.CustomDrawCell += Gorunum_CustomDrawCell;
        _gorunum.CustomDrawEmptyForeground += (s, e) =>
            TextRenderer.DrawText(e.Graphics, _bosYazi, _sayiFontu, e.Bounds, Tema.YaziSoluk,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
        _grid.SizeChanged += (s, e) =>
            DxTema.SutunlariSigdir(_gorunum, _gizlenmeSirasi.OrderBy(g => g.Sira).Select(g => g.Sutun).ToArray());
        Controls.Add(_grid);
    }

    /// <summary>
    /// Sütun ekler (alan adı, satır kaydındaki özellik adıdır). gizlenmeSirasi verilirse tablo daralınca
    /// küçük sayıdan büyüğe doğru gizlenir; verilmezse sütun hep görünür.
    /// </summary>
    public GridColumn SutunEkle(string alanAdi, string baslik, int genislik, string? ornekMetin = null, int enAz = 0,
        bool sagaYasli = false, int? gizlenmeSirasi = null)
    {
        GridColumn sutun = DxTema.SutunEkle(_gorunum, alanAdi, baslik, genislik, sagaYasli, ornekMetin, enAz);
        if (gizlenmeSirasi != null)
        {
            _gizlenmeSirasi.Add((gizlenmeSirasi.Value, sutun));
        }
        return sutun;
    }

    /// <summary>Verilen sütun, yazı yerine renkli etiketle çizilir (Ücretler'deki durum etiketi gibi).</summary>
    public void EtiketSutunu(GridColumn sutun, Func<object, (string Ad, Color Renk)> bilgi)
    {
        _etiketSutunu = sutun;
        _etiketBilgisi = bilgi;
        sutun.MinWidth += S(20);
    }

    /// <summary>Satırları gösterir. Verilen numaralı satır listede varsa o seçilir, yoksa ilk satır.</summary>
    public void Goster<T>(IReadOnlyList<T> satirlar, int? secilecekId, string bosYazi) where T : class, IAyarSatiri
    {
        _satirlar = satirlar;
        _bosYazi = bosYazi;

        _dolduruluyor = true;
        // Liste gerçek satır türüyle (List<T>) verilir; List<IAyarSatiri> verilirse tablo sadece Id'yi görür
        _grid.DataSource = satirlar.ToList();
        int sira = Math.Max(0, satirlar.ToList().FindIndex(s => s.Id == secilecekId));
        if (satirlar.Count > 0)
        {
            _gorunum.FocusedRowHandle = _gorunum.GetRowHandle(sira);
        }
        SeciliId = satirlar.Count > 0 ? satirlar[sira].Id : null;
        _dolduruluyor = false;

        Invalidate();
        SecimDegisti?.Invoke(this, EventArgs.Empty);
    }

    // Ekran ölçeğine (DPI) göre piksel değeri
    private int S(int deger) => (int)Math.Round(deger * DeviceDpi / 96f);

    private void Gorunum_FocusedRowChanged(object? sender, FocusedRowChangedEventArgs e)
    {
        if (_dolduruluyor || _gorunum.GetRow(e.FocusedRowHandle) is not IAyarSatiri satir || satir.Id == SeciliId)
        {
            return;
        }
        SeciliId = satir.Id;
        SecimDegisti?.Invoke(this, EventArgs.Empty);
    }

    private void Gorunum_CustomDrawCell(object? sender, RowCellCustomDrawEventArgs e)
    {
        if (e.Column != _etiketSutunu || _etiketBilgisi == null || _gorunum.GetRow(e.RowHandle) is not { } satir)
        {
            return;
        }

        e.DisplayText = "";
        e.DefaultDraw();
        var (ad, renk) = _etiketBilgisi(satir);
        Sekiller.DurumEtiketiCiz(e.Graphics, ad, _etiketFontu, renk, Rectangle.Inflate(e.Bounds, -S(4), 0), DeviceDpi / 96f);
        e.Handled = true;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        const TextFormatFlags bicim = TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding;

        TextRenderer.DrawText(e.Graphics, Baslik, _baslikFontu, new Rectangle(S(18), S(13), S(300), S(28)), Tema.YaziAna, bicim);
        int baslikGenisligi = TextRenderer.MeasureText(Baslik, _baslikFontu, Size.Empty, TextFormatFlags.NoPadding).Width;
        if (Vurgu.Length > 0)
        {
            TextRenderer.DrawText(e.Graphics, Vurgu, _sayiFontu,
                new Rectangle(S(18) + baslikGenisligi + S(12), S(13), S(260), S(28)), Tema.KartTuruncuVurgu, bicim);
        }
        TextRenderer.DrawText(e.Graphics, SayiYazisi(_satirlar.Count), _sayiFontu,
            new Rectangle(Width - S(180), S(13), S(162), S(28)), Tema.YaziSoluk,
            TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _baslikFontu.Dispose();
            _sayiFontu.Dispose();
            _etiketFontu.Dispose();
        }
        base.Dispose(disposing);
    }
}
