using Marsa.IsMantigi.Servisler;

namespace Marsa.Arayuz.Kontroller;

/// <summary>
/// Raporlar ekranındaki "YZ ile yorumla" sonucunu gösteren koyu temalı pencere.
/// Önce programın hesapladığı özet, altında yapay zekânın kısa yorumu, yapay zekâ tutar yazdıysa en altta uyarı.
/// Altta hangi yapay zekânın yazdığı belirtilir.
/// </summary>
public class YzYorumPenceresi : Form
{
    private const TextFormatFlags YaziBicimi = TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix
                                             | TextFormatFlags.TextBoxControl | TextFormatFlags.NoPadding;

    private readonly Font _yaziFontu = new("Segoe UI", 10.5f);
    private readonly Font _baslikFontu = new("Segoe UI Semibold", 10f);
    private readonly Font _kucukFont = new("Segoe UI", 9f);

    public YzYorumPenceresi(string altBaslik, RaporYorumu sonuc, string istemciAdi)
    {
        // Sırayla çizilecek parçalar: (yazı, font, renk)
        var parcalar = new List<(string Metin, Font Font, Color Renk)>
        {
            ("Programın hesabı", _baslikFontu, Tema.Vurgu),
            (sonuc.ProgramOzeti, _yaziFontu, Tema.YaziAna),
            ("Yapay zekâ yorumu", _baslikFontu, Tema.Vurgu),
            (string.IsNullOrWhiteSpace(sonuc.Yorum) ? "(yorum yok)" : YapayZekaMetni.Temizle(sonuc.Yorum), _yaziFontu, Tema.YaziAna)
        };
        if (sonuc.Uyari != null)
        {
            parcalar.Add((sonuc.Uyari, _kucukFont, Tema.KartTuruncuVurgu));
        }

        Text = "Marsa — YZ değerlendirmesi";
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        AutoScaleMode = AutoScaleMode.None;
        BackColor = Tema.Zemin;
        ClientSize = new Size(S(600), S(520));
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

        // Özet + yorum: kart içinde, uzunsa kendi içinde dikey kayar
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
        int parcaArasi = S(8);
        int Yukseklik(string metin, Font font, int genislik) =>
            TextRenderer.MeasureText(metin, font, new Size(Math.Max(1, genislik), int.MaxValue), YaziBicimi).Height;

        kaydirma.YukseklikHesabi = g => parcalar.Sum(p => Yukseklik(p.Metin, p.Font, g) + parcaArasi) + S(4);
        kaydirma.Icerik.Paint += (s, e) =>
        {
            int genislik = kaydirma.Icerik.ClientSize.Width;
            int y = 0;
            for (int i = 0; i < parcalar.Count; i++)
            {
                var (metin, font, renk) = parcalar[i];
                // "Yapay zekâ yorumu" başlığının üstünde ince ayırıcı çizgi
                if (i == 2)
                {
                    using var kalem = new Pen(Tema.Kenarlik);
                    e.Graphics.DrawLine(kalem, 0, y, genislik, y);
                    y += parcaArasi;
                }
                int h = Yukseklik(metin, font, genislik);
                TextRenderer.DrawText(e.Graphics, metin, font, new Rectangle(0, y, genislik, h), renk, YaziBicimi);
                y += h + parcaArasi;
            }
        };
        kart.Controls.Add(kaydirma);

        // Altta not ve "Kapat"
        int kapatGenisligi = S(110);
        var lblNot = Etiket($"Yapay zekâ: {istemciAdi}. Sayıları Marsa hesapladı; yorumu yapay zekâ yazdı, kontrol edin.",
            new Font("Segoe UI", 8.5f), Tema.YaziSoluk,
            new Rectangle(bosluk, altY, genislik - kapatGenisligi - S(12), S(40)));
        lblNot.TextAlign = ContentAlignment.MiddleLeft;
        Controls.Add(lblNot);

        var btnKapat = new YuvarlakButon
        {
            Text = "Kapat",
            Font = new Font("Segoe UI Semibold", 10f),
            Renk1 = Tema.VurguKoyu,
            Renk2 = Tema.VurguKoyu,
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
            _baslikFontu.Dispose();
            _kucukFont.Dispose();
        }
        base.Dispose(disposing);
    }
}
