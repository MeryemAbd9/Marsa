using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Columns;
using DevExpress.XtraGrid.Views.Base;
using DevExpress.XtraGrid.Views.Grid;
using Marsa.Arayuz.Kontroller;
using Marsa.IsMantigi.Servisler;

namespace Marsa.Arayuz.DxEkranlar;

/// <summary>
/// Makbuzlar tablosu (DevExpress GridControl). Satıra çift tıklanınca makbuz önizlemesi istenir.
/// </summary>
public class MakbuzListesiKarti : YuvarlakPanel
{
    private readonly GridControl _grid;
    private readonly GridView _gorunum;
    private readonly GridColumn _tahsilEdenSutunu;
    private readonly Font _baslikFontu = new("Segoe UI", 12f, FontStyle.Bold);
    private readonly Font _sayiFontu = new("Segoe UI", 9.5f);

    private List<MakbuzSatiri> _makbuzlar = [];
    private string _bosYazi = "";
    private bool _dolduruluyor;

    /// <summary>Seçili makbuz; seçim yoksa null.</summary>
    public MakbuzSatiri? SeciliMakbuz { get; private set; }

    /// <summary>Seçim değişince veya liste yenilenince çalışır.</summary>
    public event EventHandler? SecimDegisti;

    /// <summary>Satıra çift tıklandı (makbuzun numarası).</summary>
    public event Action<int>? OnizlemeIstendi;

    /// <summary>Grid'e verilen satır.</summary>
    public sealed record Satir(MakbuzSatiri Makbuz)
    {
        public string MakbuzNo => Makbuz.MakbuzNo;
        public string Tarih => UcretGorunumu.Tarih(Makbuz.OdemeTarihi);
        public string TalepNo => Makbuz.TalepNo;
        public string Odeyen => Makbuz.Odeyen;
        public string Konu => Makbuz.Konu;
        public string Tutar => UcretGorunumu.Para(Makbuz.TutarUsd);
        public string TahsilEden => Makbuz.TahsilEdenAdi;
    }

    public MakbuzListesiKarti()
    {
        DolguRengi = Tema.PanelZemini;
        KenarRengi = Tema.Kenarlik;
        Padding = new Padding(S(14), S(54), S(14), S(14));

        (_grid, _gorunum) = DxTema.YeniGrid(DeviceDpi);
        // Genişlikler oran olarak kullanılır; en uzun yazı (gemi adı + sefer, şasi no) Araç / Gemi sütununda
        DxTema.SutunEkle(_gorunum, nameof(Satir.MakbuzNo), "Makbuz no", 110, ornekMetin: "MK-0000-00000");
        GridColumn tarih = DxTema.SutunEkle(_gorunum, nameof(Satir.Tarih), "Ödeme tarihi", 120, ornekMetin: "00.00.0000 00:00");
        GridColumn talepNo = DxTema.SutunEkle(_gorunum, nameof(Satir.TalepNo), "Talep no", 110, ornekMetin: "OT-0000-00000");
        GridColumn odeyen = DxTema.SutunEkle(_gorunum, nameof(Satir.Odeyen), "Ödeyen", 120, enAz: 110);
        GridColumn konu = DxTema.SutunEkle(_gorunum, nameof(Satir.Konu), "Araç / Gemi", 190, enAz: 150);
        DxTema.SutunEkle(_gorunum, nameof(Satir.Tutar), "Tutar", 115, sagaYasli: true, ornekMetin: "00.000,00 USD");
        _tahsilEdenSutunu = DxTema.SutunEkle(_gorunum, nameof(Satir.TahsilEden), "Tahsil eden", 125, enAz: 110);

        _gorunum.FocusedRowChanged += Gorunum_FocusedRowChanged;
        _gorunum.DoubleClick += (s, e) =>
        {
            if (SeciliMakbuz != null)
            {
                OnizlemeIstendi?.Invoke(SeciliMakbuz.Id);
            }
        };
        _gorunum.CustomDrawEmptyForeground += (s, e) =>
            TextRenderer.DrawText(e.Graphics, _bosYazi, _sayiFontu, e.Bounds, Tema.YaziSoluk,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);

        // Dar pencerede diğer sütunlar kesilmesin diye sırayla gizlenir (hepsi sağ kartta yazar)
        _grid.SizeChanged += (s, e) => DxTema.SutunlariSigdir(_gorunum, _tahsilEdenSutunu, talepNo, odeyen, tarih, konu);

        Controls.Add(_grid);
    }

    /// <summary>
    /// Listeyi gösterir. Verilen makbuz listede varsa o seçilir, yoksa ilk satır.
    /// Boş liste yazısı verilmezse süzgeçlere göre yazılır (Raporlar kendi yazısını verir).
    /// </summary>
    public void Goster(List<MakbuzSatiri> makbuzlar, int? secilecekId, bool hicMakbuzYok, string? bosYazi = null)
    {
        _makbuzlar = makbuzlar;
        _bosYazi = bosYazi ?? (hicMakbuzYok ? "Henüz makbuz yok" : "Bu süzgeçlere uyan makbuz yok");

        _dolduruluyor = true;
        _grid.DataSource = makbuzlar.Select(m => new Satir(m)).ToList();
        int sira = Math.Max(0, makbuzlar.FindIndex(m => m.Id == secilecekId));
        if (makbuzlar.Count > 0)
        {
            _gorunum.FocusedRowHandle = _gorunum.GetRowHandle(sira);
        }
        SeciliMakbuz = makbuzlar.Count > 0 ? makbuzlar[sira] : null;
        _dolduruluyor = false;

        Invalidate();
        SecimDegisti?.Invoke(this, EventArgs.Empty);
    }

    // Ekran ölçeğine (DPI) göre piksel değeri
    private int S(int deger) => (int)Math.Round(deger * DeviceDpi / 96f);

    private void Gorunum_FocusedRowChanged(object? sender, FocusedRowChangedEventArgs e)
    {
        if (_dolduruluyor || _gorunum.GetRow(e.FocusedRowHandle) is not Satir satir || satir.Makbuz.Id == SeciliMakbuz?.Id)
        {
            return;
        }
        SeciliMakbuz = satir.Makbuz;
        SecimDegisti?.Invoke(this, EventArgs.Empty);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        TextRenderer.DrawText(e.Graphics, "Makbuzlar", _baslikFontu, new Rectangle(S(18), S(13), S(220), S(28)),
            Tema.YaziAna, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        TextRenderer.DrawText(e.Graphics, $"{_makbuzlar.Count} makbuz", _sayiFontu,
            new Rectangle(Width - S(160), S(13), S(142), S(28)), Tema.YaziSoluk,
            TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _baslikFontu.Dispose();
            _sayiFontu.Dispose();
        }
        base.Dispose(disposing);
    }
}
