using System.Drawing.Drawing2D;
using System.Globalization;
using Marsa.IsMantigi.Servisler;
using Marsa.VeriErisim.Enumlar;

namespace Marsa.Arayuz.Kontroller;

/// <summary>
/// "Son işlemler" tablosu: en yeni ödeme talepleri ve makbuzlar, renkli durum etiketiyle.
/// </summary>
public class SonIslemlerKarti : YuvarlakPanel
{
    private const TextFormatFlags YaziBicimi = TextFormatFlags.Left | TextFormatFlags.VerticalCenter
                                             | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding
                                             | TextFormatFlags.EndEllipsis;

    private static readonly string[] Basliklar = ["İşlem no", "İşlem türü", "Araç / Gemi", "Tarih", "Tutar (USD)", "Durum"];

    // Her sütunun başladığı yer (tablo genişliğine oran); sondaki 1 tablonun sağ kenarıdır
    private static readonly float[] SutunYerleri = [0f, 0.18f, 0.37f, 0.53f, 0.68f, 0.83f, 1f];

    // Tutar sütunu (sağa yaslı yazılır)
    private const int TutarSutunu = 4;

    private static readonly CultureInfo Turkce = CultureInfo.GetCultureInfo("tr-TR");

    private readonly Font _ikonFontu;
    private readonly Font _baslikFontu = new("Segoe UI", 12f, FontStyle.Bold);
    private readonly Font _sutunFontu = new("Segoe UI Semibold", 9.5f);
    private readonly Font _satirFontu = new("Segoe UI", 9.5f);
    private readonly Font _darSatirFontu = new("Segoe UI", 8.5f);
    private readonly Font _etiketFontu = new("Segoe UI Semibold", 8.5f);

    private List<SonIslem> _islemler = [];

    public SonIslemlerKarti(Font ikonFontu)
    {
        _ikonFontu = ikonFontu;
        DolguRengi = Tema.PanelZemini;
        KenarRengi = Tema.Kenarlik;
    }

    /// <summary>Tablodaki satırları günceller.</summary>
    public void Goster(List<SonIslem> islemler)
    {
        _islemler = islemler;
        Invalidate();
    }

    // Ekran ölçeğine (DPI) göre piksel değeri
    private int S(int deger) => (int)Math.Round(deger * DeviceDpi / 96f);

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        if (Width < S(200) || Height < S(130))
        {
            return;
        }

        Graphics g = e.Graphics;
        TextRenderer.DrawText(g, "\uE823", _ikonFontu, new Rectangle(S(18), S(10), S(26), S(28)), Tema.Vurgu, YaziBicimi);
        TextRenderer.DrawText(g, "Son işlemler", _baslikFontu,
            new Rectangle(S(46), S(10), Width - S(60), S(28)), Tema.YaziAna, YaziBicimi);

        var tablo = new Rectangle(S(20), S(44), Width - S(40), S(28));
        SutunBasliklariniCiz(g, tablo);

        int y = tablo.Bottom + S(2);
        if (_islemler.Count == 0)
        {
            TextRenderer.DrawText(g, "Henüz işlem yok", _satirFontu, new Rectangle(0, y, Width, Height - y - S(10)),
                Tema.YaziSoluk, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter);
            return;
        }

        // Karta sığmayan satırlar yarım çizilmez
        int satirYuksekligi = S(34);
        int satirSayisi = Math.Min(_islemler.Count, (Height - y - S(6)) / satirYuksekligi);
        for (int i = 0; i < satirSayisi; i++)
        {
            SatiriCiz(g, _islemler[i], new Rectangle(tablo.X, y, tablo.Width, satirYuksekligi));
            y += satirYuksekligi;
        }
    }

    private void SutunBasliklariniCiz(Graphics g, Rectangle tablo)
    {
        Rectangle serit = Rectangle.Inflate(tablo, S(8), 0);
        using GraphicsPath yol = Sekiller.YuvarlakDikdortgen(serit, S(8));
        using var firca = new SolidBrush(Tema.Zemin);
        g.FillPath(firca, yol);

        for (int i = 0; i < Basliklar.Length; i++)
        {
            TextRenderer.DrawText(g, Basliklar[i], _sutunFontu, Hucre(tablo, i), Tema.YaziSoluk, Bicim(i));
        }
    }

    private void SatiriCiz(Graphics g, SonIslem islem, Rectangle satir)
    {
        // Dar pencerede işlem numarası kesilmesin diye yazı biraz küçülür
        Font font = satir.Width < S(540) ? _darSatirFontu : _satirFontu;

        TextRenderer.DrawText(g, islem.IslemNo, font, Hucre(satir, 0), Tema.YaziAna, YaziBicimi);
        TextRenderer.DrawText(g, islem.IslemTuru, font, Hucre(satir, 1), Tema.YaziAna, YaziBicimi);
        TextRenderer.DrawText(g, islem.AracVeyaGemi, font, Hucre(satir, 2), Tema.YaziSoluk, YaziBicimi);

        // Dar pencerede saat sığmıyorsa sadece gün yazılır
        Rectangle tarihHucresi = Hucre(satir, 3);
        string tarih = islem.Tarih.ToString("dd.MM.yyyy  HH:mm", CultureInfo.InvariantCulture);
        if (Sekiller.YaziGenisligi(g, tarih, font) > tarihHucresi.Width)
        {
            tarih = islem.Tarih.ToString("dd.MM.yyyy", CultureInfo.InvariantCulture);
        }
        TextRenderer.DrawText(g, tarih, font, tarihHucresi, Tema.YaziSoluk, YaziBicimi);

        TextRenderer.DrawText(g, islem.TutarUsd.ToString("N2", Turkce), font, Hucre(satir, TutarSutunu), Tema.YaziAna,
            Bicim(TutarSutunu));

        DurumEtiketiniCiz(g, islem, Hucre(satir, 5));

        using var kalem = new Pen(Tema.Kenarlik);
        g.DrawLine(kalem, satir.Left, satir.Bottom - 1, satir.Right, satir.Bottom - 1);
    }

    // Talep satırı kendi durumunu gösterir; makbuz satırı her zaman mavi "Tahsil edildi"
    private void DurumEtiketiniCiz(Graphics g, SonIslem islem, Rectangle hucre)
    {
        var (metin, renk) = islem.MakbuzMu
            ? ("Tahsil edildi", Tema.KartMaviVurgu)
            : islem.Durum switch
            {
                OdemeTalebiDurumu.Bekliyor => ("Bekliyor", Tema.KartTuruncuVurgu),
                OdemeTalebiDurumu.Odendi => ("Ödendi", Tema.Radar),
                OdemeTalebiDurumu.IptalEdildi => ("İptal edildi", Tema.YaziSoluk),
                _ => throw new ArgumentException("Ödeme talebi durumu tanımlı değil.")
            };

        // Dar pencerede etiket, hücre ile kart kenarı arasındaki boşluğu da kullanabilir
        hucre.Width += S(14);
        Sekiller.DurumEtiketiCiz(g, metin, _etiketFontu, renk, hucre, DeviceDpi / 96f);
    }

    // Satırın verilen sütununa düşen alan. Tutar sağa yaslı olduğu için sağında durumla arasında daha çok boşluk kalır.
    private Rectangle Hucre(Rectangle satir, int sutun)
    {
        int sol = satir.X + (int)(satir.Width * SutunYerleri[sutun]);
        int sag = satir.X + (int)(satir.Width * SutunYerleri[sutun + 1]);
        int bosluk = sutun == TutarSutunu ? S(18) : S(6);
        return new Rectangle(sol, satir.Y, sag - sol - bosluk, satir.Height);
    }

    // Tutar sağa, diğerleri sola yaslı
    private static TextFormatFlags Bicim(int sutun) => sutun == TutarSutunu
        ? (YaziBicimi & ~TextFormatFlags.Left) | TextFormatFlags.Right
        : YaziBicimi;

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _ikonFontu.Dispose();
            _baslikFontu.Dispose();
            _sutunFontu.Dispose();
            _satirFontu.Dispose();
            _darSatirFontu.Dispose();
            _etiketFontu.Dispose();
        }
        base.Dispose(disposing);
    }
}
