namespace Marsa.Arayuz.Kontroller;

/// <summary>
/// Program'ın ürettiği geçici şifreyi müdüre BİR KEZ gösteren koyu pencere. Şifre hiçbir yerde saklanmaz;
/// pencere kapanınca bir daha görülemez. Kullanıcı ilk girişte kendi şifresini belirler.
/// </summary>
public class GeciciSifrePenceresi : Form
{
    public GeciciSifrePenceresi(string kullaniciBilgisi, string geciciSifre)
    {
        Text = "Marsa — Geçici şifre";
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        AutoScaleMode = AutoScaleMode.None;
        BackColor = Tema.Zemin;

        int x = S(28);
        int genislik = S(420);

        Controls.Add(Etiket("Geçici şifre", new Font("Segoe UI", 15f, FontStyle.Bold), Tema.YaziAna,
            new Rectangle(x, S(20), genislik, S(32))));
        Controls.Add(Etiket(kullaniciBilgisi, new Font("Segoe UI", 10f), Tema.YaziSoluk,
            new Rectangle(x, S(54), genislik, S(22))));

        // Şifre seçilebilir kutuda (elle de kopyalanabilsin); karışan karakterler programda zaten yok
        var kutu = new TextBox
        {
            Text = geciciSifre,
            ReadOnly = true,
            TextAlign = HorizontalAlignment.Center,
            ShortcutsEnabled = true
        };
        var cerceve = new GirisCercevesi(kutu) { KoseYaricapi = S(10), Bounds = new Rectangle(x, S(90), genislik - S(120), S(52)) };
        kutu.Font = new Font("Consolas", 17f, FontStyle.Bold);
        kutu.ForeColor = Tema.KartTuruncuVurgu;
        Controls.Add(cerceve);

        var btnKopyala = Dugme("Kopyala", Tema.Kenarlik, Tema.Kenarlik,
            new Rectangle(x + genislik - S(110), S(90), S(110), S(52)));
        btnKopyala.Click += (s, e) =>
        {
            Clipboard.SetText(geciciSifre);
            btnKopyala.Text = "Kopyalandı";
            btnKopyala.Invalidate();
        };
        Controls.Add(btnKopyala);

        const string uyari = "Bu şifre bir daha gösterilmeyecek. Kullanıcıya kendiniz iletin. " +
                             "Kullanıcı bu şifreyle ilk girişte kendi şifresini belirleyecek.";
        var mesaj = new MesajKutusu { Tur = MesajTuru.Uyari, BackColor = Tema.Zemin, Text = uyari };
        int mesajYuksekligi = mesaj.GerekenYukseklik(genislik);
        mesaj.Bounds = new Rectangle(x, S(158), genislik, mesajYuksekligi);
        Controls.Add(mesaj);

        int y = mesaj.Bottom + S(18);
        var btnTamam = Dugme("Tamam, ilettim", Tema.AktifMavi, Tema.AktifTurkuaz, new Rectangle(x, y, genislik, S(42)));
        btnTamam.Click += (s, e) => Close();
        Controls.Add(btnTamam);

        ClientSize = new Size(genislik + 2 * x, y + S(42) + S(24));
        KeyPreview = true;
        KeyDown += (s, e) =>
        {
            if (e.KeyCode == Keys.Escape)
            {
                Close();
            }
        };
        Shown += (s, e) => kutu.SelectAll();
    }

    // Ekran ölçeğine (DPI) göre piksel değeri
    private int S(int deger) => (int)Math.Round(deger * DeviceDpi / 96f);

    private YuvarlakButon Dugme(string metin, Color renk1, Color renk2, Rectangle alan) => new()
    {
        Text = metin,
        Font = new Font("Segoe UI Semibold", 10f),
        Renk1 = renk1,
        Renk2 = renk2,
        KoseYaricapi = S(10),
        Bounds = alan
    };

    private static Label Etiket(string metin, Font font, Color renk, Rectangle alan) => new()
    {
        Text = metin,
        Font = font,
        ForeColor = renk,
        BackColor = Color.Transparent,
        AutoEllipsis = true,
        UseMnemonic = false,
        Bounds = alan
    };
}
