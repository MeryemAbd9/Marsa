using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Columns;
using DevExpress.XtraGrid.Views.Base;
using DevExpress.XtraGrid.Views.Grid;
using Marsa.Arayuz.Kontroller;
using Marsa.IsMantigi.Servisler;

namespace Marsa.Arayuz.DxEkranlar;

/// <summary>
/// Ödeme talepleri tablosu (DevExpress GridControl). Süzgeçleri sayfa uygular; kart sadece gösterir.
/// </summary>
public class TalepListesiKarti : YuvarlakPanel
{
    private readonly GridControl _grid;
    private readonly GridView _gorunum;
    private readonly GridColumn _odeyenSutunu;
    private readonly GridColumn _turSutunu;
    private readonly GridColumn _tarihSutunu;
    private readonly GridColumn _konuSutunu;
    private readonly GridColumn _durumSutunu;
    private readonly Font _baslikFontu = new("Segoe UI", 12f, FontStyle.Bold);
    private readonly Font _sayiFontu = new("Segoe UI", 9.5f);
    private readonly Font _etiketFontu = new("Segoe UI Semibold", 8.5f);

    private List<TalepSatiri> _talepler = [];
    private string _bosYazi = "";
    private bool _dolduruluyor;

    /// <summary>Seçili talebin numarası; seçim yoksa null.</summary>
    public int? SeciliTalepId { get; private set; }

    /// <summary>Seçim değişince veya liste yenilenince çalışır.</summary>
    public event EventHandler? SecimDegisti;

    /// <summary>Grid'e verilen satır: ekranda görünen yazılar hazır.</summary>
    public sealed record Satir(TalepSatiri Talep)
    {
        public string TalepNo => Talep.TalepNo;
        public string Tarih => UcretGorunumu.Tarih(Talep.DuzenlemeTarihi);
        public string Tur => UcretGorunumu.TurAdi(Talep.Tur);
        public string Odeyen => Talep.Odeyen;
        public string Konu => Talep.Konu;
        public string Tutar => UcretGorunumu.Para(Talep.ToplamUsd);
        public string Durum => UcretGorunumu.DurumBilgisi(Talep.Durum, Talep.SuresiDolduMu).Ad;
    }

    public TalepListesiKarti()
    {
        DolguRengi = Tema.PanelZemini;
        KenarRengi = Tema.Kenarlik;
        Padding = new Padding(S(14), S(54), S(14), S(14));

        (_grid, _gorunum) = DxTema.YeniGrid(DeviceDpi);
        // Numara, tarih ve tutar örnek metinle ölçülür ki dar pencerede kesilmesin
        DxTema.SutunEkle(_gorunum, nameof(Satir.TalepNo), "Talep no", 110, ornekMetin: "OT-0000-00000");
        _tarihSutunu = DxTema.SutunEkle(_gorunum, nameof(Satir.Tarih), "Tarih", 115, ornekMetin: "00.00.0000 00:00");
        _turSutunu = DxTema.SutunEkle(_gorunum, nameof(Satir.Tur), "Tür", 55, ornekMetin: "Gemi");
        _odeyenSutunu = DxTema.SutunEkle(_gorunum, nameof(Satir.Odeyen), "Ödeyen", 120, enAz: 110);
        _konuSutunu = DxTema.SutunEkle(_gorunum, nameof(Satir.Konu), "Araç / Gemi", 140, enAz: 130);
        DxTema.SutunEkle(_gorunum, nameof(Satir.Tutar), "Tutar", 100, sagaYasli: true, ornekMetin: "00.000,00 USD");
        // Durum renkli etiketle çizilir; etiketin iç boşluğu için biraz daha yer
        _durumSutunu = DxTema.SutunEkle(_gorunum, nameof(Satir.Durum), "Durum", 110, ornekMetin: "Süresi doldu");
        _durumSutunu.MinWidth += S(20);

        _gorunum.FocusedRowChanged += Gorunum_FocusedRowChanged;
        _gorunum.CustomDrawCell += Gorunum_CustomDrawCell;
        _gorunum.CustomDrawEmptyForeground += (s, e) =>
            TextRenderer.DrawText(e.Graphics, _bosYazi, _sayiFontu, e.Bounds, Tema.YaziSoluk,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);

        // Dar pencerede diğer sütunlar kesilmesin diye sırayla ödeyen, tür, tarih ve araç / gemi gizlenir (detayda zaten yazar)
        _grid.SizeChanged += (s, e) =>
            DxTema.SutunlariSigdir(_gorunum, _odeyenSutunu, _turSutunu, _tarihSutunu, _konuSutunu);

        Controls.Add(_grid);
    }

    /// <summary>Listeyi gösterir. Verilen talep listede varsa o seçilir, yoksa ilk satır.</summary>
    public void Goster(List<TalepSatiri> talepler, int? secilecekId, bool hicTalepYok)
    {
        _talepler = talepler;
        _bosYazi = hicTalepYok ? "Henüz ödeme talebi yok" : "Bu süzgeçlere uyan talep yok";

        _dolduruluyor = true;
        _grid.DataSource = talepler.Select(t => new Satir(t)).ToList();
        int sira = Math.Max(0, talepler.FindIndex(t => t.Id == secilecekId));
        if (talepler.Count > 0)
        {
            _gorunum.FocusedRowHandle = _gorunum.GetRowHandle(sira);
        }
        SeciliTalepId = talepler.Count > 0 ? talepler[sira].Id : null;
        _dolduruluyor = false;

        Invalidate();
        SecimDegisti?.Invoke(this, EventArgs.Empty);
    }

    // Ekran ölçeğine (DPI) göre piksel değeri
    private int S(int deger) => (int)Math.Round(deger * DeviceDpi / 96f);

    private void Gorunum_FocusedRowChanged(object? sender, FocusedRowChangedEventArgs e)
    {
        if (_dolduruluyor || _gorunum.GetRow(e.FocusedRowHandle) is not Satir satir || satir.Talep.Id == SeciliTalepId)
        {
            return;
        }
        SeciliTalepId = satir.Talep.Id;
        SecimDegisti?.Invoke(this, EventArgs.Empty);
    }

    // Durum sütunu yazı yerine renkli etiketle çizilir
    private void Gorunum_CustomDrawCell(object? sender, RowCellCustomDrawEventArgs e)
    {
        if (e.Column != _durumSutunu || _gorunum.GetRow(e.RowHandle) is not Satir satir)
        {
            return;
        }

        e.DisplayText = "";
        e.DefaultDraw();
        var (ad, renk) = UcretGorunumu.DurumBilgisi(satir.Talep.Durum, satir.Talep.SuresiDolduMu);
        Rectangle alan = Rectangle.Inflate(e.Bounds, -S(4), 0);
        Sekiller.DurumEtiketiCiz(e.Graphics, ad, _etiketFontu, renk, alan, DeviceDpi / 96f);
        e.Handled = true;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        const TextFormatFlags bicim = TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding;

        TextRenderer.DrawText(e.Graphics, "Ödeme talepleri", _baslikFontu, new Rectangle(S(18), S(13), S(220), S(28)),
            Tema.YaziAna, bicim);
        TextRenderer.DrawText(e.Graphics, $"{_talepler.Count} talep", _sayiFontu,
            new Rectangle(Width - S(160), S(13), S(142), S(28)), Tema.YaziSoluk,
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
