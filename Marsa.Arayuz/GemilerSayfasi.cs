using Marsa.Arayuz.Kontroller;
using Marsa.IsMantigi;
using Marsa.IsMantigi.Guvenlik;
using Marsa.IsMantigi.Servisler;
using Marsa.VeriErisim.Varliklar;

namespace Marsa.Arayuz;

/// <summary>
/// "Gemiler" sayfası: üstte rıhtımlar, solda gemi listesi, sağda seçili geminin detayı veya kayıt formu.
/// </summary>
public class GemilerSayfasi : Panel
{
    private readonly ServisKurulumu _servisler;
    private readonly Kullanici _kullanici;

    private readonly TableLayoutPanel _ustAlan = new();
    private readonly Label _lblHata = new();
    private readonly GemiListesiKarti _liste = new();
    private readonly GemiDetayKarti _detay;
    private readonly GemiFormKarti _form;

    public GemilerSayfasi(ServisKurulumu servisler, Kullanici kullanici)
    {
        _servisler = servisler;
        _kullanici = kullanici;

        Padding = new Padding(S(16), S(16), 0, 0);
        AutoScroll = true;
        AutoScrollMinSize = new Size(0, S(668));
        KoyuKaydirma.Uygula(this);

        _detay = new GemiDetayKarti(servisler, kullanici) { Dock = DockStyle.Fill, KoseYaricapi = S(16) };
        _form = new GemiFormKarti(servisler, kullanici) { Dock = DockStyle.Fill, KoseYaricapi = S(16), Visible = false };
        AlanlariYerlestir();

        _liste.SecimDegisti += (s, e) => DetayiYenile();
        _detay.IslemYapildi += (s, e) => Yenile();
        _detay.DuzeltmeIstendi += FormuAc;
        _form.Vazgecildi += (s, e) => FormuKapat();
        _form.Kaydedildi += id =>
        {
            FormuKapat();
            Yenile(id);
        };
    }

    /// <summary>Sayfadaki bütün bilgileri yeniden okur. Numara verilirse o gemi seçilir.</summary>
    public void Yenile(int? secilecekId = null)
    {
        Dene(() =>
        {
            RihtimlariGoster(_servisler.GemiServisi.RihtimlariGetir(_kullanici));
            _liste.Goster(_servisler.GemiServisi.GemileriGetir(_kullanici), secilecekId ?? _liste.SeciliGemiId);
        });
    }

    // Ekran ölçeğine (DPI) göre piksel değeri
    private int S(int deger) => (int)Math.Round(deger * DeviceDpi / 96f);

    private void AlanlariYerlestir()
    {
        var icerik = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1 };
        icerik.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 200f / 3));
        icerik.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / 3));
        icerik.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        Controls.Add(icerik);

        _liste.Dock = DockStyle.Fill;
        _liste.KoseYaricapi = S(16);
        _liste.Margin = new Padding(0, 0, S(16), S(16));
        icerik.Controls.Add(_liste, 0, 0);

        // Detay ve form aynı yerde durur, biri görünürken diğeri gizlidir
        var sagAlan = new Panel { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 0, S(16)) };
        sagAlan.Controls.Add(_detay);
        sagAlan.Controls.Add(_form);
        icerik.Controls.Add(sagAlan, 1, 0);

        _lblHata.Dock = DockStyle.Top;
        _lblHata.Height = S(40);
        _lblHata.Font = new Font("Segoe UI", 10f);
        _lblHata.ForeColor = Tema.Hata;
        _lblHata.TextAlign = ContentAlignment.MiddleLeft;
        _lblHata.UseMnemonic = false;
        _lblHata.Visible = false;
        Controls.Add(_lblHata);

        _ustAlan.Dock = DockStyle.Top;
        _ustAlan.Height = S(80);
        _ustAlan.RowCount = 1;
        _ustAlan.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        Controls.Add(_ustAlan);
    }

    // Her rıhtım için bir kart, en sağda "Yeni gemi" düğmesi
    private void RihtimlariGoster(List<RihtimDurumu> rihtimlar)
    {
        _ustAlan.SuspendLayout();
        foreach (Control eski in _ustAlan.Controls.Cast<Control>().ToArray())
        {
            eski.Dispose();
        }
        _ustAlan.ColumnStyles.Clear();
        _ustAlan.ColumnCount = rihtimlar.Count + 1;

        for (int i = 0; i < rihtimlar.Count; i++)
        {
            _ustAlan.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 200f / 3 / rihtimlar.Count));
            _ustAlan.Controls.Add(new RihtimKarti(rihtimlar[i])
            {
                Dock = DockStyle.Fill,
                Margin = new Padding(0, 0, S(16), S(16)),
                KoseYaricapi = S(16)
            }, i, 0);
        }

        _ustAlan.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f / 3));
        if (YetkiKontrolu.GemiKaydiYapabilir(_kullanici.Rol))
        {
            var btnYeni = new YuvarlakButon
            {
                Text = "+  Yeni gemi",
                Renk1 = Tema.AktifMavi,
                Renk2 = Tema.AktifTurkuaz,
                KoseYaricapi = S(16),
                Dock = DockStyle.Fill,
                Margin = new Padding(0, 0, 0, S(16))
            };
            btnYeni.Click += (s, e) => FormuAc(null);
            _ustAlan.Controls.Add(btnYeni, rihtimlar.Count, 0);
        }
        _ustAlan.ResumeLayout();
    }

    private void DetayiYenile()
    {
        Dene(() =>
        {
            int? id = _liste.SeciliGemiId;
            _detay.Goster(id == null ? null : _servisler.GemiServisi.DetayGetir(_kullanici, id.Value));

            // Form açıkken başka gemi seçilirse detaya dönülür
            FormuKapat();
        });
    }

    private void FormuAc(GemiDetayi? duzeltilecek)
    {
        Dene(() =>
        {
            _form.Visible = true;
            _detay.Visible = false;
            _form.Ac(duzeltilecek);
        });
    }

    private void FormuKapat()
    {
        _detay.Visible = true;
        _form.Visible = false;
    }

    // Hata olursa uygulama kapanmaz, mesaj sayfanın üstünde görünür
    private void Dene(Action islem)
    {
        try
        {
            _lblHata.Visible = false;
            islem();
        }
        catch (Exception ex)
        {
            _lblHata.Text = "Bilgiler yüklenemedi: " + ex.Message;
            _lblHata.Visible = true;
        }
    }
}
