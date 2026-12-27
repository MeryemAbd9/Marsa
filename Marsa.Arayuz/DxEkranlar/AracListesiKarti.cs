using DevExpress.XtraGrid;
using DevExpress.XtraGrid.Columns;
using DevExpress.XtraGrid.Views.Base;
using DevExpress.XtraGrid.Views.Grid;
using Marsa.Arayuz.Kontroller;
using Marsa.IsMantigi.Servisler;

namespace Marsa.Arayuz.DxEkranlar;

/// <summary>
/// Araçlar tablosu (DevExpress GridControl). Süzgeçleri ve aramayı sayfa uygular; kart sadece gösterir.
/// </summary>
public class AracListesiKarti : YuvarlakPanel
{
    private readonly GridControl _grid;
    private readonly GridView _gorunum;
    private readonly GridColumn _aracSutunu;
    private readonly GridColumn _tonSutunu;
    private readonly GridColumn _gemiSutunu;
    private readonly GridColumn _tuccarSutunu;
    private readonly GridColumn _girisSutunu;
    private readonly GridColumn _gunSutunu;
    private readonly GridColumn _durumSutunu;
    private readonly Font _baslikFontu = new("Segoe UI", 12f, FontStyle.Bold);
    private readonly Font _sayiFontu = new("Segoe UI", 9.5f);
    private readonly Font _etiketFontu = new("Segoe UI Semibold", 8.5f);

    private List<AracSatiri> _araclar = [];
    private string _bosYazi = "";
    private MesajTuru? _bosTuru;
    private bool _dolduruluyor;

    /// <summary>Seçili aracın numarası; seçim yoksa null.</summary>
    public int? SeciliAracId { get; private set; }

    /// <summary>Seçim değişince veya liste yenilenince çalışır.</summary>
    public event EventHandler? SecimDegisti;

    /// <summary>Grid'e verilen satır: ekranda görünen yazılar hazır.</summary>
    public sealed record Satir(AracSatiri Arac)
    {
        public string SasiNo => Arac.SasiNo;
        public string AracAdi => AracGorunumu.AracAdi(Arac.Tur, Arac.Renk);
        public string Agirlik => Arac.AgirlikTon.ToString("0.###", UcretGorunumu.Turkce);
        public string Gemi => Arac.GemiAdi;
        public string Tuccar => Arac.TuccarAdi;
        public string Giris => UcretGorunumu.Tarih(Arac.SahaGirisZamani);
        public string Gun => Arac.Gun.ToString(UcretGorunumu.Turkce);
        public string Durum => AracGorunumu.DurumBilgisi(Arac.Durum, Arac.SuresiDolduMu).Ad;
    }

    public AracListesiKarti()
    {
        DolguRengi = Tema.PanelZemini;
        KenarRengi = Tema.Kenarlik;
        Padding = new Padding(S(14), S(54), S(14), S(14));

        (_grid, _gorunum) = DxTema.YeniGrid(DeviceDpi);
        // Şasi no (17 hane), tarih ve durum örnek metinle ölçülür ki kesilmesin
        DxTema.SutunEkle(_gorunum, nameof(Satir.SasiNo), "Şasi no", 160, ornekMetin: "WWWWW00000WWW0000");
        _aracSutunu = DxTema.SutunEkle(_gorunum, nameof(Satir.AracAdi), "Araç", 120, enAz: 100);
        _tonSutunu = DxTema.SutunEkle(_gorunum, nameof(Satir.Agirlik), "Ton", 50, sagaYasli: true, ornekMetin: "00,000");
        _gemiSutunu = DxTema.SutunEkle(_gorunum, nameof(Satir.Gemi), "Gemi", 110, enAz: 100);
        _tuccarSutunu = DxTema.SutunEkle(_gorunum, nameof(Satir.Tuccar), "Tüccar", 120, enAz: 110);
        _girisSutunu = DxTema.SutunEkle(_gorunum, nameof(Satir.Giris), "Saha girişi", 115, ornekMetin: "00.00.0000 00:00");
        _gunSutunu = DxTema.SutunEkle(_gorunum, nameof(Satir.Gun), "Gün", 45, sagaYasli: true, ornekMetin: "000");
        _durumSutunu = DxTema.SutunEkle(_gorunum, nameof(Satir.Durum), "Durum", 130, ornekMetin: "Limana devredildi");
        _durumSutunu.MinWidth += S(20);

        _gorunum.FocusedRowChanged += Gorunum_FocusedRowChanged;
        _gorunum.CustomDrawCell += Gorunum_CustomDrawCell;
        _gorunum.CustomDrawEmptyForeground += (s, e) => BosListeyiCiz(e.Graphics, e.Bounds);

        // Dar pencerede şasi no ve durum kesilmesin diye sütunlar sırayla gizlenir (hepsi detayda yazar)
        _grid.SizeChanged += (s, e) => DxTema.SutunlariSigdir(_gorunum,
            _girisSutunu, _tuccarSutunu, _tonSutunu, _aracSutunu, _gemiSutunu, _gunSutunu);

        Controls.Add(_grid);
    }

    /// <summary>
    /// Listeyi gösterir. Verilen araç listede varsa o seçilir, yoksa ilk satır.
    /// Liste boşsa bosYazi görünür: tür verilirse renkli mesaj kutusunda, verilmezse sade yazı olarak.
    /// </summary>
    public void Goster(List<AracSatiri> araclar, int? secilecekId, string bosYazi, MesajTuru? bosTuru = null)
    {
        _araclar = araclar;
        _bosYazi = bosYazi;
        _bosTuru = bosTuru;

        _dolduruluyor = true;
        _grid.DataSource = araclar.Select(a => new Satir(a)).ToList();
        int sira = Math.Max(0, araclar.FindIndex(a => a.Id == secilecekId));
        if (araclar.Count > 0)
        {
            _gorunum.FocusedRowHandle = _gorunum.GetRowHandle(sira);
        }
        SeciliAracId = araclar.Count > 0 ? araclar[sira].Id : null;
        _dolduruluyor = false;

        Invalidate();
        SecimDegisti?.Invoke(this, EventArgs.Empty);
    }

    // Ekran ölçeğine (DPI) göre piksel değeri
    private int S(int deger) => (int)Math.Round(deger * DeviceDpi / 96f);

    private void Gorunum_FocusedRowChanged(object? sender, FocusedRowChangedEventArgs e)
    {
        if (_dolduruluyor || _gorunum.GetRow(e.FocusedRowHandle) is not Satir satir || satir.Arac.Id == SeciliAracId)
        {
            return;
        }
        SeciliAracId = satir.Arac.Id;
        SecimDegisti?.Invoke(this, EventArgs.Empty);
    }

    // Boş liste: aramayla ilgili uyarı/bilgi üstte ortalanmış mesaj kutusunda, diğerleri sade yazıyla ortada
    private void BosListeyiCiz(Graphics g, Rectangle alan)
    {
        if (_bosTuru == null)
        {
            TextRenderer.DrawText(g, _bosYazi, _sayiFontu, alan, Tema.YaziSoluk,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.WordBreak);
            return;
        }

        float olcek = DeviceDpi / 96f;
        int genislik = Math.Min(S(480), alan.Width - S(32));
        int yukseklik = MesajKutusu.Yukseklik(genislik, _bosYazi, olcek);
        var kutu = new Rectangle(alan.X + (alan.Width - genislik) / 2, alan.Y + S(24), genislik, yukseklik);
        MesajKutusu.Ciz(g, kutu, _bosTuru.Value, _bosYazi, olcek);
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
        var (ad, renk) = AracGorunumu.DurumBilgisi(satir.Arac.Durum, satir.Arac.SuresiDolduMu);
        Rectangle alan = Rectangle.Inflate(e.Bounds, -S(4), 0);
        Sekiller.DurumEtiketiCiz(e.Graphics, ad, _etiketFontu, renk, alan, DeviceDpi / 96f);
        e.Handled = true;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        TextRenderer.DrawText(e.Graphics, "Araçlar", _baslikFontu, new Rectangle(S(18), S(13), S(220), S(28)),
            Tema.YaziAna, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
        TextRenderer.DrawText(e.Graphics, $"{_araclar.Count} araç", _sayiFontu,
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
