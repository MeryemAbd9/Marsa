using Marsa.Arayuz.Kontroller;
using Marsa.IsMantigi.Servisler;

namespace Marsa.Arayuz.DxEkranlar;

/// <summary>
/// Makbuzlar sekmesinde seçilen makbuzun özeti ve "Önizle / Yazdır" düğmesi.
/// PDF ve yazdırma, açılan önizleme penceresindeki düğmelerle yapılır.
/// </summary>
public class MakbuzOzetKarti : YuvarlakPanel
{
    private const TextFormatFlags Sol = TextFormatFlags.Left | TextFormatFlags.VerticalCenter
                                      | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis;
    private const TextFormatFlags Sag = TextFormatFlags.Right | TextFormatFlags.VerticalCenter
                                      | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding | TextFormatFlags.EndEllipsis;

    private readonly Font _baslikFontu = new("Segoe UI", 13f, FontStyle.Bold);
    private readonly Font _yaziFontu = new("Segoe UI", 9.5f);
    private readonly Font _tutarFontu = new("Segoe UI Semibold", 16f);
    private readonly YuvarlakButon _btnOnizle = new();
    private readonly Label _lblBilgi = new();

    private MakbuzSatiri? _makbuz;

    /// <summary>"Önizle / Yazdır" düğmesine basıldı (makbuzun numarası).</summary>
    public event Action<int>? OnizlemeIstendi;

    public MakbuzOzetKarti()
    {
        DolguRengi = Tema.PanelZemini;
        KenarRengi = Tema.Kenarlik;

        _btnOnizle.Text = "Önizle / Yazdır";
        _btnOnizle.Renk1 = Tema.AktifMavi;
        _btnOnizle.Renk2 = Tema.AktifTurkuaz;
        _btnOnizle.KoseYaricapi = S(10);
        _btnOnizle.Font = new Font("Segoe UI Semibold", 10.5f);
        _btnOnizle.Click += (s, e) => OnizlemeIstendi?.Invoke(_makbuz!.Id);
        Controls.Add(_btnOnizle);

        _lblBilgi.Text = "Önizleme penceresinden yazdırabilir veya PDF olarak kaydedebilirsiniz.";
        _lblBilgi.Font = new Font("Segoe UI", 9f);
        _lblBilgi.ForeColor = Tema.YaziSoluk;
        _lblBilgi.BackColor = Color.Transparent;
        _lblBilgi.UseMnemonic = false;
        Controls.Add(_lblBilgi);

        Goster(null);
    }

    /// <summary>Seçilen makbuzu gösterir; seçim yoksa null verilir.</summary>
    public void Goster(MakbuzSatiri? makbuz)
    {
        _makbuz = makbuz;
        _btnOnizle.Visible = makbuz != null;
        _lblBilgi.Visible = makbuz != null;
        PerformLayout();
        Invalidate();
    }

    // Ekran ölçeğine (DPI) göre piksel değeri
    private int S(int deger) => (int)Math.Round(deger * DeviceDpi / 96f);

    protected override void OnLayout(LayoutEventArgs e)
    {
        base.OnLayout(e);
        _btnOnizle.SetBounds(S(16), Height - S(14) - S(40), Width - S(32), S(40));
        _lblBilgi.SetBounds(S(16), _btnOnizle.Top - S(8) - S(40), Width - S(32), S(40));
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        Graphics g = e.Graphics;
        if (_makbuz == null)
        {
            TextRenderer.DrawText(g, "Listeden bir makbuz seçin", _yaziFontu, ClientRectangle, Tema.YaziSoluk,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            return;
        }

        int y = S(12);
        TextRenderer.DrawText(g, _makbuz.MakbuzNo, _baslikFontu, Satir(y, 28), Tema.YaziAna, Sol);
        y += S(34);
        TextRenderer.DrawText(g, UcretGorunumu.Para(_makbuz.TutarUsd), _tutarFontu, Satir(y, 32), Tema.Radar, Sol);
        y += S(42);

        (string, string)[] satirlar =
        [
            ("Ödeme tarihi", UcretGorunumu.Tarih(_makbuz.OdemeTarihi)),
            ("Talep no", _makbuz.TalepNo),
            ("Tür", _makbuz.Tur == TalepTuru.Arac ? "Araç ücreti" : "Rıhtım ücreti"),
            ("Ödeyen", _makbuz.Odeyen),
            (_makbuz.Tur == TalepTuru.Arac ? "Şasi no" : "Gemi", _makbuz.Konu),
            ("Tahsil eden", _makbuz.TahsilEdenAdi)
        ];

        foreach (var (etiket, deger) in satirlar)
        {
            Rectangle satir = Satir(y, 22);
            int etiketGenisligi = Sekiller.YaziGenisligi(g, etiket, _yaziFontu) + S(12);
            TextRenderer.DrawText(g, etiket, _yaziFontu, satir, Tema.YaziSoluk, Sol);
            TextRenderer.DrawText(g, deger, _yaziFontu,
                new Rectangle(satir.X + etiketGenisligi, satir.Y, satir.Width - etiketGenisligi, satir.Height),
                Tema.YaziAna, Sag);
            y += S(22);
        }
    }

    private Rectangle Satir(int y, int yukseklik) => new(S(16), y, Width - S(32), S(yukseklik));

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _baslikFontu.Dispose();
            _yaziFontu.Dispose();
            _tutarFontu.Dispose();
        }
        base.Dispose(disposing);
    }
}
