using System.ComponentModel;
using System.Drawing.Drawing2D;

namespace Marsa.Arayuz.Kontroller;

/// <summary>
/// Kodla çizilen, dönen radar. Ekranda görünmediği zaman animasyon kendiliğinden durur.
/// </summary>
public class RadarKontrolu : Control
{
    private const int KareSuresiMs = 50;   // saniyede 20 kare
    private const int TurSuresiMs = 4000;  // bir tam tur
    private const float DisHalkaOrani = 1.1f;  // ince dış halka / ana halka
    private const int IzAcisi = 70;        // kolun arkasında bıraktığı iz (derece)

    private readonly System.Windows.Forms.Timer _zamanlayici = new() { Interval = KareSuresiMs };
    private Bitmap? _sabitResim;
    private Form? _form;

    /// <summary>Radardaki parlak nokta sayısı. Noktaların yeri süstür, gerçek konum göstermez.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public int NoktaSayisi { get; set; }

    /// <summary>Animasyon şu an çalışıyor mu?</summary>
    public bool Donuyor => _zamanlayici.Enabled;

    public RadarKontrolu()
    {
        SetStyle(ControlStyles.OptimizedDoubleBuffer
               | ControlStyles.AllPaintingInWmPaint
               | ControlStyles.UserPaint
               | ControlStyles.Opaque, true);
        BackColor = Tema.PanelZemini;
        _zamanlayici.Tick += Zamanlayici_Tick;
    }

    // Üst panel gizlenince WinForms bu kontrole VisibleChanged göndermez (sadece geri görününce gönderir).
    // Bu yüzden her vuruşta kontrol edilir; görünmüyorsa zamanlayıcı kendini durdurur.
    private void Zamanlayici_Tick(object? sender, EventArgs e)
    {
        AnimasyonuAyarla();
        Invalidate();
    }

    // Başka sayfa açılınca veya pencere küçültülünce zamanlayıcı durur, geri dönünce çalışır
    private void AnimasyonuAyarla()
    {
        _zamanlayici.Enabled = Visible && _form != null && _form.WindowState != FormWindowState.Minimized;
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        _form = FindForm();
        if (_form != null)
        {
            _form.Resize += Form_Resize;
        }
        AnimasyonuAyarla();
    }

    protected override void OnHandleDestroyed(EventArgs e)
    {
        _zamanlayici.Stop();
        if (_form != null)
        {
            _form.Resize -= Form_Resize;
            _form = null;
        }
        base.OnHandleDestroyed(e);
    }

    private void Form_Resize(object? sender, EventArgs e) => AnimasyonuAyarla();

    protected override void OnVisibleChanged(EventArgs e)
    {
        base.OnVisibleChanged(e);
        AnimasyonuAyarla();
    }

    protected override void OnSizeChanged(EventArgs e)
    {
        base.OnSizeChanged(e);
        _sabitResim?.Dispose();
        _sabitResim = null;
        Invalidate();
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        Graphics g = e.Graphics;
        // Ana halkanın dışında ince ikinci halka ve parlama için yer bırakılır
        float yaricap = (Math.Min(Width, Height) / 2f - 2) / DisHalkaOrani;
        if (yaricap < 10)
        {
            g.Clear(BackColor);
            return;
        }

        // Halkalar her karede yeniden çizilmez; bir kez resme çizilip saklanır
        _sabitResim ??= SabitResmiCiz(yaricap);
        g.DrawImageUnscaled(_sabitResim, 0, 0);

        g.SmoothingMode = SmoothingMode.AntiAlias;
        var merkez = new PointF(Width / 2f, Height / 2f);
        float aci = Environment.TickCount64 % TurSuresiMs * 360f / TurSuresiMs;

        KoluCiz(g, merkez, yaricap, aci);
        NoktalariCiz(g, merkez, yaricap, aci);
        base.OnPaint(e);
    }

    private Bitmap SabitResmiCiz(float yaricap)
    {
        var resim = new Bitmap(Width, Height);
        using Graphics g = Graphics.FromImage(resim);
        g.Clear(BackColor);
        g.SmoothingMode = SmoothingMode.AntiAlias;

        float x = Width / 2f;
        float y = Height / 2f;

        using var zemin = new SolidBrush(Color.FromArgb(25, Tema.Radar));
        using var kalem = new Pen(Color.FromArgb(90, Tema.Radar));
        using var anaKalem = new Pen(Tema.Radar, Math.Max(2f, yaricap / 45));

        ParlamayiCiz(g, x, y, yaricap);
        KoseCizgileriniCiz(g);
        g.FillEllipse(zemin, x - yaricap, y - yaricap, 2 * yaricap, 2 * yaricap);
        for (int i = 1; i <= 3; i++)
        {
            float r = yaricap * i / 4;
            g.DrawEllipse(kalem, x - r, y - r, 2 * r, 2 * r);
        }
        g.DrawLine(kalem, x - yaricap, y, x + yaricap, y);
        g.DrawLine(kalem, x, y - yaricap, x, y + yaricap);
        g.DrawEllipse(anaKalem, x - yaricap, y - yaricap, 2 * yaricap, 2 * yaricap);

        float dis = yaricap * DisHalkaOrani;
        g.DrawEllipse(kalem, x - dis, y - dis, 2 * dis, 2 * dis);

        return resim;
    }

    // Üst üste çizilen saydam ve kalın halkalar ana halkanın etrafında hafif parlama yapar
    private static void ParlamayiCiz(Graphics g, float x, float y, float yaricap)
    {
        for (int i = 1; i <= 5; i++)
        {
            using var kalem = new Pen(Color.FromArgb(14, Tema.Radar), yaricap * 0.035f * i);
            g.DrawEllipse(kalem, x - yaricap, y - yaricap, 2 * yaricap, 2 * yaricap);
        }
    }

    // Sol üst ve sol alt köşedeki küçük köşe çizgileri
    private void KoseCizgileriniCiz(Graphics g)
    {
        float uzunluk = Math.Min(Width, Height) * 0.1f;
        float alt = Height - 2;
        using var kalem = new Pen(Color.FromArgb(130, Tema.Radar), 1.5f);

        g.DrawLines(kalem, [new PointF(1, 1 + uzunluk), new PointF(1, 1), new PointF(1 + uzunluk, 1)]);
        g.DrawLines(kalem, [new PointF(1, alt - uzunluk), new PointF(1, alt), new PointF(1 + uzunluk, alt)]);
    }

    // Kolun arkasındaki iz, gittikçe saydamlaşan ince dilimlerden oluşur
    private static void KoluCiz(Graphics g, PointF merkez, float yaricap, float aci)
    {
        const int dilimSayisi = 14;
        const float dilimAcisi = (float)IzAcisi / dilimSayisi;

        // Dilimlerin arasında çizgi görünmesin diye kenar yumuşatma kapatılır
        g.SmoothingMode = SmoothingMode.None;
        for (int i = 0; i < dilimSayisi; i++)
        {
            int saydamlik = 110 * (dilimSayisi - i) / dilimSayisi;
            using var firca = new SolidBrush(Color.FromArgb(saydamlik, Tema.Radar));
            g.FillPie(firca, merkez.X - yaricap, merkez.Y - yaricap, 2 * yaricap, 2 * yaricap,
                aci - (i + 1) * dilimAcisi, dilimAcisi);
        }
        g.SmoothingMode = SmoothingMode.AntiAlias;

        using var kalem = new Pen(Tema.Radar, 2f);
        g.DrawLine(kalem, merkez, KonumBul(merkez, yaricap, aci));
    }

    private void NoktalariCiz(Graphics g, PointF merkez, float yaricap, float aci)
    {
        for (int i = 0; i < NoktaSayisi; i++)
        {
            float noktaAcisi = (40 + i * 137) % 360;
            float uzaklik = yaricap * (0.45f + i % 3 * 0.15f);

            // Kol üzerinden geçince nokta parlar, sonra yavaşça söner
            float gecenAci = (aci - noktaAcisi + 360) % 360;
            int saydamlik = 255 - (int)(gecenAci / 360 * 165);

            PointF konum = KonumBul(merkez, uzaklik, noktaAcisi);
            float r = Math.Max(3f, yaricap / 18);
            using var firca = new SolidBrush(Color.FromArgb(saydamlik, Tema.YaziAna));
            g.FillEllipse(firca, konum.X - r, konum.Y - r, 2 * r, 2 * r);
        }
    }

    private static PointF KonumBul(PointF merkez, float uzaklik, float aci)
    {
        double radyan = aci * Math.PI / 180;
        return new PointF(
            merkez.X + uzaklik * (float)Math.Cos(radyan),
            merkez.Y + uzaklik * (float)Math.Sin(radyan));
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _zamanlayici.Dispose();
            _sabitResim?.Dispose();
            _sabitResim = null;
        }
        base.Dispose(disposing);
    }
}
