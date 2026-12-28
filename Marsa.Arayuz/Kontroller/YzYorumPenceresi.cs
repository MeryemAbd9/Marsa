namespace Marsa.Arayuz.Kontroller;

/// <summary>
/// Raporlar ekranındaki "YZ ile yorumla" sonucunu gösteren koyu temalı pencere.
/// Altta hangi yapay zekânın yazdığı ve sayıların programdan geldiği belirtilir.
/// </summary>
public class YzYorumPenceresi : Form
{
    private const TextFormatFlags YaziBicimi = TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix
                                             | TextFormatFlags.TextBoxControl | TextFormatFlags.NoPadding;

    private readonly Font _yaziFontu = new("Segoe UI", 10.5f);

    public YzYorumPenceresi(string altBaslik, string yorum, string istemciAdi)
    {
        string metin = YapayZekaMetni.Temizle(yorum);

        Text = "Marsa — YZ değerlendirmesi";
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        AutoScaleMode = AutoScaleMode.None;
        BackColor = Tema.Zemin;
        ClientSize = new Size(S(600), S(460));
        KeyPreview = true;
        KeyDown += (s, e) =>
        {
            if (e.KeyCode == Keys.Escape)
            {
                Close();
            }
        };

        int bosluk = S(24);
        int genislik = ClientSize.Width - 2 * bosluk;

        Controls.Add(Etiket("\uE99A", GirisFormu.IkonFontu(16f), Tema.Vurgu, new Rectangle(bosluk, S(18), S(32), S(32))));
        Controls.Add(Etiket("YZ değerlendirmesi", new Font("Segoe UI", 14f, FontStyle.Bold), Tema.YaziAna,
            new Rectangle(bosluk + S(40), S(14), genislik - S(40), S(28))));
        Controls.Add(Etiket(altBaslik, new Font("Segoe UI", 9.5f), Tema.YaziSoluk,
            new Rectangle(bosluk + S(40), S(42), genislik - S(40), S(20))));

        // Yorum metni: kart içinde, uzunsa kendi içinde dikey kayar
        int kartY = S(76);
        int altY = ClientSize.Height - S(64);
        var kart = new YuvarlakPanel
        {
            DolguRengi = Tema.PanelZemini,
            KenarRengi = Tema.Kenarlik,
            KoseYaricapi = S(14),
            Padding = new Padding(S(16)),
            Bounds = new Rectangle(bosluk, kartY, genislik, altY - kartY - S(12))
        };
        Controls.Add(kart);

        var kaydirma = new KaydirmaAlani { Dock = DockStyle.Fill, BackColor = Tema.PanelZemini };
        kaydirma.Icerik.BackColor = Tema.PanelZemini;
        kaydirma.YukseklikHesabi = g =>
            TextRenderer.MeasureText(metin, _yaziFontu, new Size(Math.Max(1, g), int.MaxValue), YaziBicimi).Height + S(4);
        kaydirma.Icerik.Paint += (s, e) =>
            TextRenderer.DrawText(e.Graphics, metin, _yaziFontu, kaydirma.Icerik.ClientRectangle, Tema.YaziAna, YaziBicimi);
        kart.Controls.Add(kaydirma);

        // Altta not ve "Kapat"
        int kapatGenisligi = S(110);
        var lblNot = Etiket($"Yapay zekâ: {istemciAdi}. Sayılar Marsa'nın hesabıdır; değerlendirmeyi yapay zekâ yazdı, kontrol edin.",
            new Font("Segoe UI", 8.5f), Tema.YaziSoluk,
            new Rectangle(bosluk, altY, genislik - kapatGenisligi - S(12), S(40)));
        lblNot.TextAlign = ContentAlignment.MiddleLeft;
        Controls.Add(lblNot);

        var btnKapat = new YuvarlakButon
        {
            Text = "Kapat",
            Font = new Font("Segoe UI Semibold", 10f),
            Renk1 = Tema.AktifMavi,
            Renk2 = Tema.AktifTurkuaz,
            KoseYaricapi = S(10),
            Bounds = new Rectangle(bosluk + genislik - kapatGenisligi, altY + S(2), kapatGenisligi, S(36))
        };
        btnKapat.Click += (s, e) => Close();
        Controls.Add(btnKapat);
    }

    // Ekran ölçeğine (DPI) göre piksel değeri
    private int S(int deger) => (int)Math.Round(deger * DeviceDpi / 96f);

    private static Label Etiket(string metin, Font font, Color renk, Rectangle alan) => new()
    {
        Text = metin,
        Font = font,
        ForeColor = renk,
        BackColor = Color.Transparent,
        AutoSize = false,
        AutoEllipsis = true,
        UseMnemonic = false,
        Bounds = alan
    };

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _yaziFontu.Dispose();
        }
        base.Dispose(disposing);
    }
}
