namespace Marsa.Arayuz;

public partial class GirisFormu : Form
{
    private readonly Image _arkaplan;

    public GirisFormu()
    {
        InitializeComponent();

        Text = "Marsa — Giriş";
        WindowState = FormWindowState.Maximized;
        MinimumSize = new Size(1024, 600);
        DoubleBuffered = true;

        string yol = Path.Combine(AppContext.BaseDirectory, "Gorseller", "giris_arkaplan.png");
        _arkaplan = Image.FromFile(yol);
    }

    // Arka planı ekranı kaplayacak şekilde, oranı bozmadan çizer (sol taraf sabit)
    protected override void OnPaintBackground(PaintEventArgs e)
    {
        float olcek = Math.Max(
            (float)ClientSize.Width / _arkaplan.Width,
            (float)ClientSize.Height / _arkaplan.Height);

        int genislik = (int)(_arkaplan.Width * olcek);
        int yukseklik = (int)(_arkaplan.Height * olcek);

        e.Graphics.DrawImage(_arkaplan, 0, (ClientSize.Height - yukseklik) / 2, genislik, yukseklik);
    }

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        Invalidate();
    }

    private void Form1_Load(object sender, EventArgs e)
    {
    }
}