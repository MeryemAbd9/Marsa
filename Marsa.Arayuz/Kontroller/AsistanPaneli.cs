using System.Drawing.Drawing2D;
using Marsa.IsMantigi.Servisler;
using Marsa.IsMantigi.YapayZeka;
using Marsa.VeriErisim.Enumlar;
using Marsa.VeriErisim.Varliklar;

namespace Marsa.Arayuz.Kontroller;

/// <summary>
/// Sağ altta açılan yapay zekâ sohbet paneli (Tüccar ve Müdür).
/// Üstte başlık ve kullanılan yapay zekâ, altında hazır soru düğmeleri, ortada mesaj balonları, altta yazma kutusu.
/// Sohbet geçmişi sadece bu nesnenin belleğinde durur; çıkış yapınca ana ekranla birlikte silinir.
/// Asistan sadece okur; bütün sayılar AsistanServisi'nde program tarafından hesaplanır.
/// </summary>
public class AsistanPaneli : YuvarlakPanel
{
    private enum BalonTuru
    {
        Kullanici = 1,
        Asistan = 2,
        Hata = 3,
        Bekliyor = 4,
        ProgramListesi = 5,
        Uyari = 6
    }

    // Akışta yazı geldikçe metni değişir (Bekliyor → Asistan)
    private sealed class Balon(string metin, BalonTuru tur)
    {
        public string Metin { get; set; } = metin;
        public BalonTuru Tur { get; set; } = tur;
    }

    private sealed record HazirDugme(string Etiket, string Soru, HazirSoru Tur);

    private const TextFormatFlags YaziBicimi = TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix
                                             | TextFormatFlags.TextBoxControl | TextFormatFlags.NoPadding;

    private readonly AsistanServisi _servis;
    private readonly Kullanici _kullanici;
    private readonly bool _mudurMu;

    private readonly List<SohbetMesaji> _gecmis = [];
    private readonly List<Balon> _balonlar = [];
    private readonly CancellationTokenSource _iptal = new();
    private readonly System.Windows.Forms.Timer _noktaZamanlayici = new() { Interval = 450 };
    private int _noktaSayisi = 1;
    private bool _bekliyor;

    private readonly Font _yaziFontu = new("Segoe UI", 9.75f);
    private readonly Font _kucukFont = new("Segoe UI", 8.25f);

    private readonly Label _lblRobot = new();
    private readonly Label _lblBaslik = new();
    private readonly Label _lblServis = new();
    private readonly Label _lblKapat = new();
    private readonly List<(YuvarlakButon Dugme, HazirDugme Soru)> _hazirDugmeler = [];
    private readonly KaydirmaAlani _kaydirma = new();
    private readonly TextBox _txtSoru = new() { MaxLength = 500 };
    private readonly GirisCercevesi _soruCercevesi;
    private readonly YuvarlakButon _btnGonder = new();
    private readonly Label _lblNot = new();

    /// <summary>Kapat (X) tıklanınca; ana form paneli gizler.</summary>
    public event EventHandler? KapatIstendi;

    public AsistanPaneli(AsistanServisi servis, Kullanici kullanici)
    {
        _servis = servis;
        _kullanici = kullanici;
        _mudurMu = kullanici.Rol == KullaniciRolu.Mudur;

        DolguRengi = Tema.MenuZemini;
        KenarRengi = Tema.Kenarlik;
        KoseYaricapi = S(18);
        _soruCercevesi = new GirisCercevesi(_txtSoru) { KoseYaricapi = S(10) };

        BaslikKur();
        HazirSorulariKur();
        MesajAlaniniKur();
        YazmaAlaniniKur();

        _noktaZamanlayici.Tick += (s, e) =>
        {
            _noktaSayisi = _noktaSayisi % 3 + 1;
            _kaydirma.Icerik.Invalidate();
        };

        _balonlar.Add(new Balon(_mudurMu
            ? "Merhaba! Hazır sorulardan birini seçin veya limanla ilgili bir soru yazın. " +
              "Hesapları program yapar, ben açıklarım. İşlem yapamam."
            : "Merhaba! Araçlarınızın kaç gündür sahada olduğunu, borcunu, \"yarın alırsam ne kadar öderim\" " +
              "gibi soruları ve ücret kalemlerinin anlamını sorabilirsiniz. Hesapları program yapar, ben açıklarım. " +
              "İşlem yapamam.", BalonTuru.Asistan));
    }

    /// <summary>Paneli gösterir ve yazma kutusuna odaklanır.</summary>
    public void Ac()
    {
        Visible = true;
        BringToFront();
        _kaydirma.Yenile();
        _kaydirma.Kaydir(int.MaxValue);
        _txtSoru.Focus();
    }

    // Ekran ölçeğine (DPI) göre piksel değeri
    private int S(int deger) => (int)Math.Round(deger * DeviceDpi / 96f);

    // ---------- Kurulum ----------

    private void BaslikKur()
    {
        _lblRobot.Text = "\uE99A";
        _lblRobot.Font = GirisFormu.IkonFontu(17f);
        _lblRobot.ForeColor = Tema.Vurgu;
        _lblRobot.TextAlign = ContentAlignment.MiddleCenter;

        _lblBaslik.Text = "Marsa Asistan";
        _lblBaslik.Font = new Font("Segoe UI", 12f, FontStyle.Bold);
        _lblBaslik.ForeColor = Tema.YaziAna;

        // Hangi yapay zekânın kullanıldığı küçük yazıyla görünür
        _lblServis.Text = "Yapay zekâ: " + _servis.IstemciAdi;
        _lblServis.Font = _kucukFont;
        _lblServis.ForeColor = Tema.YaziSoluk;
        _lblServis.AutoEllipsis = true;

        _lblKapat.Text = "\uE711";
        _lblKapat.Font = GirisFormu.IkonFontu(11f);
        _lblKapat.ForeColor = Tema.YaziSoluk;
        _lblKapat.TextAlign = ContentAlignment.MiddleCenter;
        _lblKapat.Cursor = Cursors.Hand;
        _lblKapat.Click += (s, e) => KapatIstendi?.Invoke(this, EventArgs.Empty);
        _lblKapat.MouseEnter += (s, e) => _lblKapat.ForeColor = Tema.YaziAna;
        _lblKapat.MouseLeave += (s, e) => _lblKapat.ForeColor = Tema.YaziSoluk;

        foreach (Label etiket in new[] { _lblRobot, _lblBaslik, _lblServis, _lblKapat })
        {
            etiket.BackColor = Color.Transparent;
            etiket.UseMnemonic = false;
            Controls.Add(etiket);
        }
    }

    private void HazirSorulariKur()
    {
        // Hazır sorularda liste ve tutarlar programdan gelir; yapay zekâ altına kısa yorum yazar
        HazirDugme[] sorular = _mudurMu
            ?
            [
                new("Dikkat gerektirenler", "Dikkat gerektirenler neler?", HazirSoru.DikkatGerektirenler),
                new("Ödenmemiş talebi olan tüccarlar", "Ödenmemiş talebi olan tüccarlar kimler?", HazirSoru.OdenmemisTuccarlar)
            ]
            :
            [
                new("Borcum ne kadar?", "Araçlarımın şu anki borcu ne kadar?", HazirSoru.Borcum),
                new("Yarın alırsam?", "Araçlarımı yarın alırsam ne kadar öderim?", HazirSoru.YarinAlirsam),
                new("3 gün daha kalırsa?", "Araçlarım 3 gün daha kalırsa ne kadar öderim?", HazirSoru.UcGunSonra),
                new("180 güne kaç gün kaldı?", "Araçlarımın azami saha süresine kaç gün kaldı?", HazirSoru.AzamiSureyeKalan),
                new("Kalemler ne demek?", "Ücret kalemleri ne demek?", HazirSoru.KalemlerNeDemek)
            ];

        foreach (HazirDugme soru in sorular)
        {
            var dugme = new YuvarlakButon
            {
                Text = soru.Etiket,
                Font = new Font("Segoe UI Semibold", 8.75f),
                ForeColor = Tema.YaziMenu,
                Renk1 = Tema.PanelZemini,
                Renk2 = Tema.FareUzeri,
                KoseYaricapi = S(13)
            };
            dugme.Click += (s, e) => Gonder(soru.Soru, soru.Tur);
            _hazirDugmeler.Add((dugme, soru));
            Controls.Add(dugme);
        }
    }

    private void MesajAlaniniKur()
    {
        _kaydirma.BackColor = Tema.MenuZemini;
        _kaydirma.Icerik.BackColor = Tema.MenuZemini;
        _kaydirma.YukseklikHesabi = genislik => BalonlariCiz(null, genislik);
        _kaydirma.Icerik.Paint += (s, e) => BalonlariCiz(e.Graphics, _kaydirma.Icerik.Width);
        Controls.Add(_kaydirma);
    }

    // Yazma kutusu (Enter ile gönderir), gönder düğmesi ve altta kısa not
    private void YazmaAlaniniKur()
    {
        _txtSoru.KeyDown += (s, e) =>
        {
            if (e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                SoruyuGonder();
            }
        };
        Controls.Add(_soruCercevesi);

        _btnGonder.Text = "\uE724";
        _btnGonder.Font = GirisFormu.IkonFontu(13f);
        _btnGonder.Renk1 = Tema.VurguKoyu;
        _btnGonder.Renk2 = Tema.VurguKoyu;
        _btnGonder.KoseYaricapi = S(10);
        _btnGonder.Click += (s, e) => SoruyuGonder();
        Controls.Add(_btnGonder);

        _lblNot.Text = "Asistan sadece okur, işlem yapamaz. Hesapları program yapar.";
        _lblNot.Font = _kucukFont;
        _lblNot.ForeColor = Tema.YaziSoluk;
        _lblNot.BackColor = Color.Transparent;
        _lblNot.TextAlign = ContentAlignment.MiddleCenter;
        _lblNot.AutoEllipsis = true;
        Controls.Add(_lblNot);
    }

    private void SoruyuGonder()
    {
        string soru = _txtSoru.Text;
        if (_bekliyor || string.IsNullOrWhiteSpace(soru))
        {
            return;
        }
        _txtSoru.Clear();
        Gonder(soru);
    }

    // ---------- Yerleşim ----------

    protected override void OnSizeChanged(EventArgs e)
    {
        base.OnSizeChanged(e);
        // Köşelerden alttaki sayfa görünsün diye panel gerçekten yuvarlaktır
        if (Width > 0 && Height > 0)
        {
            using GraphicsPath yol = Sekiller.YuvarlakDikdortgen(new Rectangle(0, 0, Width, Height), KoseYaricapi);
            Region = new Region(yol);
        }
    }

    protected override void OnLayout(LayoutEventArgs e)
    {
        base.OnLayout(e);
        if (_soruCercevesi == null)
        {
            return;    // kurucu henüz bitmedi
        }

        int bosluk = S(16);
        int genislik = Width - 2 * bosluk;

        _lblRobot.SetBounds(bosluk, S(14), S(34), S(34));
        _lblKapat.SetBounds(Width - bosluk - S(28), S(16), S(28), S(28));
        int yaziX = bosluk + S(42);
        _lblBaslik.SetBounds(yaziX, S(10), _lblKapat.Left - yaziX - S(4), S(24));
        _lblServis.SetBounds(yaziX, S(34), _lblKapat.Left - yaziX - S(4), S(18));

        // Hazır soru düğmeleri yan yana, sığmazsa alt satıra geçer
        int x = bosluk;
        int y = S(64);
        int dugmeYuksekligi = S(28);
        foreach (var (dugme, _) in _hazirDugmeler)
        {
            int dugmeGenisligi = Math.Min(genislik, TextRenderer.MeasureText(dugme.Text, dugme.Font).Width + S(20));
            if (x > bosluk && x + dugmeGenisligi > bosluk + genislik)
            {
                x = bosluk;
                y += dugmeYuksekligi + S(6);
            }
            dugme.SetBounds(x, y, dugmeGenisligi, dugmeYuksekligi);
            x += dugmeGenisligi + S(6);
        }
        int mesajUst = y + dugmeYuksekligi + S(10);

        // Alttan yukarı: not, yazma kutusu
        int notYuksekligi = S(18);
        int notY = Height - S(10) - notYuksekligi;
        _lblNot.SetBounds(bosluk, notY, genislik, notYuksekligi);

        int kutuYuksekligi = S(40);
        int kutuY = notY - S(4) - kutuYuksekligi;
        int gonderGenisligi = S(44);
        _soruCercevesi.SetBounds(bosluk, kutuY, genislik - gonderGenisligi - S(8), kutuYuksekligi);
        _btnGonder.SetBounds(bosluk + genislik - gonderGenisligi, kutuY, gonderGenisligi, kutuYuksekligi);

        _kaydirma.SetBounds(bosluk, mesajUst, genislik, Math.Max(S(40), kutuY - S(10) - mesajUst));
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        base.OnPaint(e);
        // Başlığın altında ince çizgi
        using var kalem = new Pen(Tema.Kenarlik);
        e.Graphics.DrawLine(kalem, S(16), S(56), Width - S(16), S(56));
    }

    // ---------- Mesaj balonları ----------

    // g null ise sadece yüksekliği hesaplar (KaydirmaAlani için); değilse çizer
    private int BalonlariCiz(Graphics? g, int genislik)
    {
        if (genislik <= 0)
        {
            return 0;
        }
        if (g != null)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
        }

        int y = S(4);
        int icBosluk = S(10);
        int enFazla = Math.Max(S(80), (int)(genislik * 0.86));

        foreach (Balon balon in _balonlar)
        {
            bool kullaniciMi = balon.Tur == BalonTuru.Kullanici;
            string metin = balon.Tur == BalonTuru.Bekliyor ? "Yazıyor" + new string('.', _noktaSayisi) : balon.Metin;
            Font font = balon.Tur == BalonTuru.Uyari ? _kucukFont : _yaziFontu;

            Size olcu = TextRenderer.MeasureText(metin, font, new Size(enFazla - 2 * icBosluk, int.MaxValue), YaziBicimi);
            if (balon.Tur == BalonTuru.Bekliyor)
            {
                // Noktalar değişince balon genişliği oynamasın
                // (tek satır ölçülür; satır kaydırma bayrağı sıfır genişlikte yanlış sonuç verir)
                olcu.Width = TextRenderer.MeasureText("Yazıyor...", font, Size.Empty,
                    TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding).Width + S(2);
            }

            int balonGenisligi = Math.Min(enFazla, olcu.Width + 2 * icBosluk);
            int balonYuksekligi = olcu.Height + 2 * S(8);
            int balonX = kullaniciMi ? genislik - balonGenisligi - S(2) : S(2);

            if (g != null)
            {
                var alan = new Rectangle(balonX, y, balonGenisligi, balonYuksekligi);
                var (dolgu, kenar, yazi) = Renkler(balon.Tur);
                using (GraphicsPath yol = Sekiller.YuvarlakDikdortgen(alan, S(12)))
                using (var firca = new SolidBrush(dolgu))
                {
                    g.FillPath(firca, yol);
                    if (kenar != Color.Empty)
                    {
                        using var kalem = new Pen(kenar);
                        g.DrawPath(kalem, yol);
                    }
                }
                TextRenderer.DrawText(g, metin, font,
                    new Rectangle(balonX + icBosluk, y + S(8), balonGenisligi - 2 * icBosluk, olcu.Height), yazi, YaziBicimi);
            }
            y += balonYuksekligi + S(10);
        }
        return y;
    }

    private static (Color Dolgu, Color Kenar, Color Yazi) Renkler(BalonTuru tur) => tur switch
    {
        BalonTuru.Kullanici => (Tema.SeciliZemin, Color.FromArgb(110, Tema.Vurgu), Tema.YaziAna),
        BalonTuru.Hata => (Color.FromArgb(70, Tema.Hata), Tema.Hata, Tema.YaziAna),
        BalonTuru.Bekliyor => (Tema.PanelZemini, Tema.Kenarlik, Tema.YaziSoluk),
        BalonTuru.ProgramListesi => (Tema.IcZemin, Color.FromArgb(150, Tema.Vurgu), Tema.YaziAna),
        BalonTuru.Uyari => (Color.FromArgb(40, Tema.KartTuruncuVurgu), Tema.KartTuruncuVurgu, Tema.YaziAna),
        _ => (Tema.PanelZemini, Tema.Kenarlik, Tema.YaziAna)
    };

    private void BalonEkle(string metin, BalonTuru tur)
    {
        _balonlar.Add(new Balon(metin, tur));
        EnAltaKaydir();
    }

    private void EnAltaKaydir()
    {
        _kaydirma.Yenile();
        _kaydirma.Kaydir(int.MaxValue);
    }

    // ---------- Soru gönderme ----------

    /// <summary>
    /// Soruyu gönderir. Önce programın hesapladığı liste ve toplam (varsa) hemen gösterilir; yapay zekânın
    /// cevabı altına akış olarak, yazıldıkça gelir. Yapay zekâ kullanılamasa bile programın listesi ekranda kalır.
    /// </summary>
    /// <param name="hazir">Soru bir hazır soru düğmesinden geldiyse onun türü.</param>
    private async void Gonder(string soru, HazirSoru? hazir = null)
    {
        soru = soru.Trim();
        if (_bekliyor || soru.Length == 0)
        {
            return;
        }

        _gecmis.Add(new SohbetMesaji(true, soru));
        _balonlar.Add(new Balon(soru, BalonTuru.Kullanici));

        AsistanIstegi istek;
        try
        {
            // Veri bu iş parçacığında okunur (veritabanı bağlantısı tek); sadece yapay zekâ beklenir
            istek = _servis.Hazirla(_kullanici, _gecmis, hazir);
        }
        catch (Exception ex)
        {
            _gecmis.RemoveAt(_gecmis.Count - 1);
            BalonEkle("Cevap hazırlanamadı: " + ex.Message, BalonTuru.Hata);
            return;
        }

        if (istek.ProgramMetni != null)
        {
            _balonlar.Add(new Balon(istek.ProgramMetni, BalonTuru.ProgramListesi));
        }
        var cevapBalonu = new Balon(string.Empty, BalonTuru.Bekliyor);
        _balonlar.Add(cevapBalonu);
        BeklemeyeGec(true);
        EnAltaKaydir();

        var hamCevap = new System.Text.StringBuilder();
        try
        {
            await foreach (string parca in _servis.CevapAkisi(istek, _iptal.Token))
            {
                if (IsDisposed)
                {
                    return;
                }
                hamCevap.Append(parca);
                string temiz = YapayZekaMetni.Temizle(hamCevap.ToString());
                if (temiz.Length > 0)
                {
                    // İlk yazı gelince "Yazıyor..." balonu cevap balonuna döner; sonra yazıldıkça büyür
                    cevapBalonu.Tur = BalonTuru.Asistan;
                    cevapBalonu.Metin = temiz;
                    EnAltaKaydir();
                }
            }
            if (IsDisposed)
            {
                return;
            }

            string cevap = YapayZekaMetni.Temizle(hamCevap.ToString());
            _gecmis.Add(new SohbetMesaji(false, cevap));

            // Yapay zekâ programın hesabında olmayan bir tutar yazdıysa uyarı
            string? uyari = AsistanServisi.TutarUyarisi(istek, cevap);
            if (uyari != null)
            {
                BalonEkle(uyari, BalonTuru.Uyari);
            }
        }
        catch (OperationCanceledException) when (_iptal.IsCancellationRequested)
        {
            // Panel kapatıldı (çıkış yapıldı); yapılacak bir şey yok
        }
        catch (Exception ex)
        {
            if (IsDisposed)
            {
                return;
            }
            // Cevapsız kalan soru geçmişten çıkarılır (geçmiş soru-cevap sırasını korusun)
            _gecmis.RemoveAt(_gecmis.Count - 1);
            if (cevapBalonu.Tur == BalonTuru.Bekliyor)
            {
                _balonlar.Remove(cevapBalonu);
            }
            string mesaj = ex is YapayZekaHatasi ? ex.Message : "Cevap alınamadı: " + ex.Message;
            BalonEkle(istek.ProgramMetni != null ? "Yapay zekâ yorumu alınamadı (yukarıdaki liste programındır). " + mesaj : mesaj,
                BalonTuru.Hata);
        }
        finally
        {
            if (!IsDisposed)
            {
                BeklemeyeGec(false);
            }
        }
    }

    private void BeklemeyeGec(bool bekliyor)
    {
        _bekliyor = bekliyor;
        _txtSoru.ReadOnly = bekliyor;
        _btnGonder.Enabled = !bekliyor;
        foreach (var (dugme, _) in _hazirDugmeler)
        {
            dugme.Enabled = !bekliyor;
        }

        if (bekliyor)
        {
            _noktaZamanlayici.Start();
        }
        else
        {
            _noktaZamanlayici.Stop();
            _txtSoru.Focus();
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            // Bekleyen istek iptal edilir; sohbet geçmişi bellekten silinir
            _iptal.Cancel();
            _iptal.Dispose();
            _noktaZamanlayici.Dispose();
            _gecmis.Clear();
            _balonlar.Clear();
            _yaziFontu.Dispose();
            _kucukFont.Dispose();
        }
        base.Dispose(disposing);
    }
}
