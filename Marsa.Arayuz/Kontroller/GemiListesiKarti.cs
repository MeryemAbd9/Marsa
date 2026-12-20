using System.Globalization;
using Marsa.IsMantigi.Servisler;

namespace Marsa.Arayuz.Kontroller;

/// <summary>
/// Gemi tablosu ve üstündeki süzgeç düğmeleri (Rıhtımda, Ayrılan, Tümü).
/// </summary>
public class GemiListesiKarti : YuvarlakPanel
{
    private const int AcenteSutunu = 3;
    private const int DurumSutunu = 5;
    private static readonly string[] Suzgecler = ["Rıhtımda", "Ayrılan", "Tümü"];

    private readonly DataGridView _tablo = new();
    private readonly Label _lblBos = new();
    private readonly List<YuvarlakButon> _suzgecDugmeleri = [];
    private readonly Font _baslikFontu = new("Segoe UI", 12f, FontStyle.Bold);
    private readonly Font _etiketFontu = new("Segoe UI Semibold", 8.5f);

    private List<GemiSatiri> _gemiler = [];
    private int _suzgec;
    private bool _dolduruluyor;

    /// <summary>Seçili geminin numarası; seçim yoksa null.</summary>
    public int? SeciliGemiId { get; private set; }

    /// <summary>Listedeki seçim değişince veya liste yenilenince çalışır.</summary>
    public event EventHandler? SecimDegisti;

    public GemiListesiKarti()
    {
        DolguRengi = Tema.PanelZemini;
        KenarRengi = Tema.Kenarlik;
        Padding = new Padding(S(14), S(54), S(14), S(14));

        TabloyuHazirla();

        _lblBos.Font = new Font("Segoe UI", 10f);
        _lblBos.ForeColor = Tema.YaziSoluk;
        _lblBos.BackColor = Tema.PanelZemini;
        _lblBos.TextAlign = ContentAlignment.MiddleCenter;
        _lblBos.Dock = DockStyle.Fill;
        Controls.Add(_lblBos);

        for (int i = 0; i < Suzgecler.Length; i++)
        {
            int sira = i;
            var dugme = new YuvarlakButon
            {
                Text = Suzgecler[i],
                Font = new Font("Segoe UI Semibold", 9f),
                KoseYaricapi = S(13),
                Size = new Size(S(78), S(26))
            };
            dugme.Click += (s, e) => SuzgecSec(sira);
            _suzgecDugmeleri.Add(dugme);
            Controls.Add(dugme);
        }
        SuzgecSec(0);
    }

    /// <summary>Listeyi yeniler. Verilen gemi süzgeçte görünmüyorsa süzgeç ona göre değişir.</summary>
    public void Goster(List<GemiSatiri> gemiler, int? secilecekId)
    {
        _gemiler = gemiler;
        SeciliGemiId = secilecekId;

        GemiSatiri? secilecek = gemiler.FirstOrDefault(g => g.Id == secilecekId);
        if (secilecek != null && !SuzgecteMi(secilecek))
        {
            _suzgec = secilecek.Asama == GemiAsamasi.Ayrildi ? 1 : 0;
        }
        SuzgecSec(_suzgec);
    }

    // Ekran ölçeğine (DPI) göre piksel değeri
    private int S(int deger) => (int)Math.Round(deger * DeviceDpi / 96f);

    private void TabloyuHazirla()
    {
        _tablo.Dock = DockStyle.Fill;
        _tablo.ReadOnly = true;
        _tablo.MultiSelect = false;
        _tablo.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        _tablo.AllowUserToAddRows = false;
        _tablo.AllowUserToDeleteRows = false;
        _tablo.AllowUserToResizeRows = false;
        _tablo.RowHeadersVisible = false;
        _tablo.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        _tablo.BorderStyle = BorderStyle.None;
        _tablo.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
        _tablo.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
        _tablo.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
        _tablo.ColumnHeadersHeight = S(32);
        _tablo.RowTemplate.Height = S(38);
        _tablo.EnableHeadersVisualStyles = false;
        _tablo.BackgroundColor = Tema.PanelZemini;
        _tablo.GridColor = Tema.Kenarlik;

        _tablo.DefaultCellStyle = new DataGridViewCellStyle
        {
            Alignment = DataGridViewContentAlignment.MiddleLeft,
            BackColor = Tema.PanelZemini,
            ForeColor = Tema.YaziAna,
            SelectionBackColor = Tema.AktifMavi,
            SelectionForeColor = Tema.YaziAna,
            Font = new Font("Segoe UI", 9.5f)
        };
        _tablo.ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle
        {
            Alignment = DataGridViewContentAlignment.MiddleLeft,
            BackColor = Tema.Zemin,
            ForeColor = Tema.YaziSoluk,
            SelectionBackColor = Tema.Zemin,
            SelectionForeColor = Tema.YaziSoluk,
            Font = new Font("Segoe UI Semibold", 9.5f),
            WrapMode = DataGridViewTriState.False
        };

        SutunEkle("Gemi", 120);
        SutunEkle("Sefer no", 85);
        SutunEkle("Rıhtım", 65);
        SutunEkle("Acente", 110);
        SutunEkle("Yanaşma", 125);
        SutunEkle("Durum", 125);

        foreach (ScrollBar cubuk in _tablo.Controls.OfType<ScrollBar>())
        {
            KoyuKaydirma.Uygula(cubuk);
        }

        // Dar pencerede diğer sütunlar kesilmesin diye acente gizlenir (detayda zaten yazar)
        Resize += (s, e) => _tablo.Columns[AcenteSutunu].Visible = Width >= S(560);

        _tablo.CellPainting += Tablo_CellPainting;
        _tablo.CurrentCellChanged += Tablo_CurrentCellChanged;
        Controls.Add(_tablo);
    }

    private void SutunEkle(string baslik, int agirlik)
    {
        _tablo.Columns.Add(new DataGridViewTextBoxColumn
        {
            HeaderText = baslik,
            FillWeight = agirlik,
            SortMode = DataGridViewColumnSortMode.NotSortable
        });
    }

    private bool SuzgecteMi(GemiSatiri gemi)
    {
        bool ayrildi = gemi.Asama == GemiAsamasi.Ayrildi;
        return _suzgec == 2 || ayrildi == (_suzgec == 1);
    }

    private void SuzgecSec(int suzgec)
    {
        _suzgec = suzgec;
        for (int i = 0; i < _suzgecDugmeleri.Count; i++)
        {
            bool secili = i == suzgec;
            _suzgecDugmeleri[i].Renk1 = secili ? Tema.AktifMavi : Tema.Zemin;
            _suzgecDugmeleri[i].Renk2 = secili ? Tema.AktifTurkuaz : Tema.Zemin;
            _suzgecDugmeleri[i].ForeColor = secili ? Tema.YaziAna : Tema.YaziSoluk;
            _suzgecDugmeleri[i].Invalidate();
        }
        SatirlariDoldur();
    }

    private void SatirlariDoldur()
    {
        List<GemiSatiri> gorunenler = _gemiler.Where(SuzgecteMi).ToList();

        // Doldururken her satır için seçim olayı çalışmasın
        _dolduruluyor = true;
        _tablo.Rows.Clear();
        foreach (GemiSatiri gemi in gorunenler)
        {
            int sira = _tablo.Rows.Add(gemi.Ad, gemi.SeferNo, gemi.RihtimNo, gemi.AcenteAdi,
                gemi.YanasmaZamani.ToString("dd.MM.yyyy HH:mm", CultureInfo.InvariantCulture), "");
            _tablo.Rows[sira].Tag = gemi;
        }

        // Önceki seçim görünmüyorsa ilk satır seçilir
        int secilecekSatir = Math.Max(0, gorunenler.FindIndex(g => g.Id == SeciliGemiId));
        if (gorunenler.Count > 0)
        {
            _tablo.CurrentCell = _tablo.Rows[secilecekSatir].Cells[0];
        }
        SeciliGemiId = gorunenler.Count > 0 ? gorunenler[secilecekSatir].Id : null;
        _dolduruluyor = false;

        _tablo.Visible = gorunenler.Count > 0;
        _lblBos.Text = _gemiler.Count == 0 ? "Henüz gemi yok" : "Bu listede gemi yok";
        _lblBos.Visible = gorunenler.Count == 0;

        SecimDegisti?.Invoke(this, EventArgs.Empty);
    }

    // SelectionChanged, CurrentRow değişmeden önce çalıştığı için bu olay kullanılır
    private void Tablo_CurrentCellChanged(object? sender, EventArgs e)
    {
        if (_dolduruluyor || _tablo.CurrentRow?.Tag is not GemiSatiri gemi || gemi.Id == SeciliGemiId)
        {
            return;
        }
        SeciliGemiId = gemi.Id;
        SecimDegisti?.Invoke(this, EventArgs.Empty);
    }

    // Durum sütunu yazı yerine renkli etiketle çizilir
    private void Tablo_CellPainting(object? sender, DataGridViewCellPaintingEventArgs e)
    {
        if (e.RowIndex < 0 || e.ColumnIndex != DurumSutunu || _tablo.Rows[e.RowIndex].Tag is not GemiSatiri gemi)
        {
            return;
        }

        e.PaintBackground(e.CellBounds, true);
        var (ad, renk) = GemiGorunumu.AsamaBilgisi(gemi.Asama);
        Sekiller.DurumEtiketiCiz(e.Graphics!, ad, _etiketFontu, renk, e.CellBounds, DeviceDpi / 96f);
        e.Handled = true;
    }

    protected override void OnLayout(LayoutEventArgs e)
    {
        base.OnLayout(e);
        int x = Width - S(14);
        foreach (YuvarlakButon dugme in _suzgecDugmeleri.AsEnumerable().Reverse())
        {
            x -= dugme.Width;
            dugme.Location = new Point(x, S(14));
            x -= S(6);
        }
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        TextRenderer.DrawText(e.Graphics, "Gemiler", _baslikFontu, new Rectangle(S(18), S(13), S(150), S(28)),
            Tema.YaziAna, TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _baslikFontu.Dispose();
            _etiketFontu.Dispose();
        }
        base.Dispose(disposing);
    }
}
