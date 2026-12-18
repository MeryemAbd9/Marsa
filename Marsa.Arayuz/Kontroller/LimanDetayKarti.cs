using System.Drawing.Drawing2D;
using System.Globalization;
using Marsa.IsMantigi.Servisler;

namespace Marsa.Arayuz.Kontroller;

/// <summary>
/// "Liman detayları" kartı: başlık, gemi görseli ve altta üç bilgi kutusu.
/// </summary>
public class LimanDetayKarti : YuvarlakPanel
{
    private readonly Image _gorsel;
    private readonly Font _ikonFontu;
    private readonly Font _baslikFontu = new("Segoe UI", 12f, FontStyle.Bold);
    private readonly Font _degerFontu = new("Segoe UI", 15f, FontStyle.Bold);
    private readonly Font _etiketFontu = new("Segoe UI", 8.5f);

    private (string Etiket, int Deger)[] _bilgiler = [];

    public LimanDetayKarti(string gorselYolu, Font ikonFontu)
    {
        _gorsel = Image.FromFile(gorselYolu);
        _ikonFontu = ikonFontu;
        DolguRengi = Tema.PanelZemini;
        KenarRengi = Tema.Kenarlik;
    }

    /// <summary>Kutulardaki sayıları günceller.</summary>
    public void Goster(LimanOzeti ozet)
    {
        _bilgiler =
        [
            ("Toplam rıhtım", ozet.ToplamRihtim),
            ("Bu ay gelen gemi", ozet.BuAyGelenGemi),
            ("Bu ay gelen araç", ozet.BuAyGelenArac)
        ];
        Invalidate();
    }

    // Ekran ölçeğine (DPI) göre piksel değeri
    private int S(int deger) => (int)Math.Round(deger * DeviceDpi / 96f);

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        if (Width < S(120) || Height < S(160))
        {
            return;
        }

        Graphics g = e.Graphics;
        BasligiCiz(g);

        int kutuYuksekligi = S(72);
        int kutuY = Height - kutuYuksekligi - S(12);
        GorseliCiz(g, new Rectangle(S(12), S(46), Width - S(24), kutuY - S(54)));
        KutulariCiz(g, kutuY, kutuYuksekligi);
    }

    private void BasligiCiz(Graphics g)
    {
        const TextFormatFlags bicim = TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding;

        TextRenderer.DrawText(g, "\uE7E3", _ikonFontu, new Rectangle(S(16), S(12), S(26), S(28)), Tema.Vurgu, bicim);
        TextRenderer.DrawText(g, "Liman detayları", _baslikFontu,
            new Rectangle(S(46), S(12), Width - S(58), S(28)), Tema.YaziAna, bicim);
    }

    // Görsel, oranı bozulmadan alana sığdırılır ve ortalanır
    private void GorseliCiz(Graphics g, Rectangle alan)
    {
        float olcek = Math.Min((float)alan.Width / _gorsel.Width, (float)alan.Height / _gorsel.Height);
        float genislik = _gorsel.Width * olcek;
        float yukseklik = _gorsel.Height * olcek;

        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
        g.DrawImage(_gorsel,
            alan.X + (alan.Width - genislik) / 2,
            alan.Y + (alan.Height - yukseklik) / 2,
            genislik, yukseklik);
    }

    private void KutulariCiz(Graphics g, int y, int yukseklik)
    {
        if (_bilgiler.Length == 0)
        {
            return;
        }

        int bosluk = S(8);
        int genislik = (Width - S(24) - bosluk * (_bilgiler.Length - 1)) / _bilgiler.Length;

        using var firca = new SolidBrush(Tema.Zemin);
        using var kalem = new Pen(Tema.Kenarlik);

        for (int i = 0; i < _bilgiler.Length; i++)
        {
            var kutu = new Rectangle(S(12) + i * (genislik + bosluk), y, genislik, yukseklik);
            using GraphicsPath yol = Sekiller.YuvarlakDikdortgen(kutu, S(10));
            g.FillPath(firca, yol);
            g.DrawPath(kalem, yol);

            TextRenderer.DrawText(g, _bilgiler[i].Deger.ToString("N0", CultureInfo.GetCultureInfo("tr-TR")), _degerFontu,
                new Rectangle(kutu.X, kutu.Y + S(4), kutu.Width, S(28)), Tema.YaziAna,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);

            // Dar kartta etiket iki satıra bölünür
            TextRenderer.DrawText(g, _bilgiler[i].Etiket, _etiketFontu,
                new Rectangle(kutu.X + S(2), kutu.Y + S(34), kutu.Width - S(4), S(36)), Tema.YaziSoluk,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.WordBreak | TextFormatFlags.NoPadding);
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _gorsel.Dispose();
            _ikonFontu.Dispose();
            _baslikFontu.Dispose();
            _degerFontu.Dispose();
            _etiketFontu.Dispose();
        }
        base.Dispose(disposing);
    }
}
