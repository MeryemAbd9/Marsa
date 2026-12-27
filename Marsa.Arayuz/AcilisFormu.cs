using Marsa.Arayuz.Kontroller;

namespace Marsa.Arayuz;

/// <summary>
/// Açılışta veritabanı hazırlanırken görünen küçük pencere. Verilen işlem arka planda çalışır
/// (pencere donmaz); bitince pencere kendiliğinden kapanır. Hata olursa Hata özelliğinde durur.
/// İlk açılışta LocalDB'nin başlaması ve veritabanının kurulması bir dakika kadar sürebilir.
/// </summary>
public class AcilisFormu : Form
{
    private readonly Action _islem;
    private bool _bitti;

    /// <summary>İşlem hata verdiyse o hata; başarılıysa null.</summary>
    public Exception? Hata { get; private set; }

    public AcilisFormu(Action islem)
    {
        _islem = islem;

        Text = "Marsa";
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.CenterScreen;
        AutoScaleMode = AutoScaleMode.None;
        BackColor = Tema.PanelZemini;
        ClientSize = new Size(S(420), S(150));
        DoubleBuffered = true;

        Controls.Add(new CapaLogo
        {
            Bounds = new Rectangle(S(28), S(40), S(64), S(64)),
            BackColor = Tema.PanelZemini,
            CizgiRengi = Tema.Vurgu
        });
        Controls.Add(Etiket("Marsa", 18f, FontStyle.Bold, Tema.YaziAna, S(34), S(32)));
        Controls.Add(Etiket("Veritabanı hazırlanıyor…", 10.5f, FontStyle.Regular, Tema.YaziMenu, S(70), S(24)));
        Controls.Add(Etiket("İlk açılışta bir dakika kadar sürebilir.", 9f, FontStyle.Regular, Tema.YaziSoluk, S(96), S(22)));
    }

    // Ekran ölçeğine (DPI) göre piksel değeri
    private int S(int deger) => (int)Math.Round(deger * DeviceDpi / 96f);

    private Label Etiket(string metin, float boyut, FontStyle stil, Color renk, int y, int yukseklik) => new()
    {
        Text = metin,
        Font = new Font("Segoe UI", boyut, stil),
        ForeColor = renk,
        BackColor = Color.Transparent,
        AutoSize = false,
        Bounds = new Rectangle(S(112), y, S(290), yukseklik),
        TextAlign = ContentAlignment.MiddleLeft
    };

    protected override async void OnShown(EventArgs e)
    {
        base.OnShown(e);
        try
        {
            await Task.Run(_islem);
        }
        catch (Exception ex)
        {
            Hata = ex;
        }
        _bitti = true;
        Close();
    }

    // Veritabanı hazırlanırken pencere kapatılamaz (yarım kalmasın)
    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        if (!_bitti)
        {
            e.Cancel = true;
        }
        base.OnFormClosing(e);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        using var kalem = new Pen(Tema.Kenarlik);
        e.Graphics.DrawRectangle(kalem, 0, 0, ClientSize.Width - 1, ClientSize.Height - 1);
    }
}
