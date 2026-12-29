using System.ComponentModel;

namespace Marsa.Arayuz.Kontroller;

/// <summary>
/// Ayarlar ekranının sağındaki basit form kartı: başlık, alt alta alanlar (etiket + kutu), mesaj kutusu ve
/// altta iki düğme (istenirse solda üçüncü olarak kırmızı "Sil" düğmesi). Tüccar, acente ve yeni kullanıcı formları
/// bu kartı kullanır; kuralları servisler kontrol eder. Alanlar kendi içinde kayar; mesaj kutusu ve düğmeler altta sabit durur.
/// </summary>
public class TanimFormKarti : YuvarlakPanel
{
    private readonly List<(Label Etiket, GirisCercevesi Cerceve)> _alanlar = [];
    // Gizlenen alanlar (Visible, sayfa görünmezken hep false okunduğu için ayrıca tutulur)
    private readonly HashSet<GirisCercevesi> _gizliAlanlar = [];
    private readonly KaydirmaAlani _kaydirma = new() { OdaklananiGoster = true };
    private readonly Label _lblBaslik;
    private readonly Label _lblAciklama;
    private readonly MesajKutusu _mesaj = new() { Visible = false };
    private readonly YuvarlakButon _btnKaydet = new();
    private readonly YuvarlakButon _btnIkinci = new();
    private readonly YuvarlakButon _btnSil = new();
    private bool _silGorunur;    // Visible, sayfa gizliyken hep false okunduğu için ayrıca tutulur

    /// <summary>"Kaydet" düğmesine basılınca.</summary>
    public event EventHandler? KaydetIstendi;

    /// <summary>Soldaki düğmeye ("+ Yeni" veya "Vazgeç") basılınca.</summary>
    public event EventHandler? IkinciDugmeIstendi;

    /// <summary>"Sil" düğmesine basılınca (düğme sadece SilGorunur true iken görünür).</summary>
    public event EventHandler? SilIstendi;

    public TanimFormKarti()
    {
        DolguRengi = Tema.PanelZemini;
        KenarRengi = Tema.Kenarlik;

        SuspendLayout();
        Controls.Add(_kaydirma);
        _lblBaslik = YeniEtiket(13f, FontStyle.Bold, Tema.YaziAna);
        _lblAciklama = YeniEtiket(9f, FontStyle.Regular, Tema.YaziSoluk);
        _lblAciklama.TextAlign = ContentAlignment.TopLeft;

        DugmeHazirla(_btnIkinci, "+ Yeni", Tema.IcZemin, Tema.IcZemin, (s, e) => IkinciDugmeIstendi?.Invoke(this, EventArgs.Empty));
        DugmeHazirla(_btnKaydet, "Kaydet", Tema.VurguKoyu, Tema.VurguKoyu, (s, e) => KaydetIstendi?.Invoke(this, EventArgs.Empty));
        DugmeHazirla(_btnSil, "Sil", Tema.TehlikeZemini, Tema.TehlikeZemini, (s, e) => SilIstendi?.Invoke(this, EventArgs.Empty));
        _btnSil.ForeColor = Tema.Hata;
        _btnSil.Visible = false;
        Controls.Add(_mesaj);

        _kaydirma.Icerik.Layout += (s, e) => Yerlesim(_kaydirma.Icerik.Width, uygula: true);
        _kaydirma.YukseklikHesabi = genislik => Yerlesim(genislik, uygula: false);
        ResumeLayout();
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string Baslik
    {
        get => _lblBaslik.Text;
        set => _lblBaslik.Text = value;
    }

    /// <summary>Başlığın altında soluk küçük yazı (örn. "3 araç, 2 hesap"); boşsa yer kaplamaz.</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string Aciklama
    {
        get => _lblAciklama.Text;
        set
        {
            _lblAciklama.Text = value;
            _kaydirma.Icerik.PerformLayout();
            _kaydirma.Yenile();
        }
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string KaydetYazisi
    {
        get => _btnKaydet.Text;
        set { _btnKaydet.Text = value; _btnKaydet.Invalidate(); }
    }

    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public string IkinciDugmeYazisi
    {
        get => _btnIkinci.Text;
        set { _btnIkinci.Text = value; _btnIkinci.Invalidate(); }
    }

    /// <summary>Kırmızı "Sil" düğmesi görünsün mü (örn. sadece var olan kayıt düzenlenirken).</summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public bool SilGorunur
    {
        get => _silGorunur;
        set
        {
            _silGorunur = value;
            _btnSil.Visible = value;
            PerformLayout();
        }
    }

    /// <summary>Alan ekler (etiket + kutu). Kutu metin kutusu veya açılır liste olabilir; Enter "Kaydet" yapar.</summary>
    public GirisCercevesi AlanEkle(string etiket, Control kutu)
    {
        Label lbl = YeniEtiket(9f, FontStyle.Regular, Tema.YaziSoluk);
        lbl.Text = etiket;
        var cerceve = new GirisCercevesi(kutu) { KoseYaricapi = S(10) };
        _kaydirma.Icerik.Controls.Add(cerceve);
        _alanlar.Add((lbl, cerceve));

        if (kutu is TextBox metinKutusu)
        {
            metinKutusu.KeyDown += (s, e) =>
            {
                if (e.KeyCode == Keys.Enter)
                {
                    e.SuppressKeyPress = true;
                    KaydetIstendi?.Invoke(this, EventArgs.Empty);
                }
            };
        }
        return cerceve;
    }

    /// <summary>Alanı (etiketiyle birlikte) gösterir veya gizler; gizli alan yer kaplamaz.</summary>
    public void AlanGorunur(GirisCercevesi cerceve, bool gorunur)
    {
        if (gorunur)
        {
            _gizliAlanlar.Remove(cerceve);
        }
        else
        {
            _gizliAlanlar.Add(cerceve);
        }
        foreach (var (etiket, c) in _alanlar.Where(a => a.Cerceve == cerceve))
        {
            etiket.Visible = gorunur;
            c.Visible = gorunur;
        }
        _kaydirma.Icerik.PerformLayout();
        _kaydirma.Yenile();
    }

    /// <summary>Altta mesaj gösterir (hata kırmızı, başarı yeşil); null verilirse gizler.</summary>
    public void MesajGoster(string? mesaj, MesajTuru tur = MesajTuru.Hata)
    {
        _mesaj.Tur = tur;
        _mesaj.Text = mesaj ?? "";
        _mesaj.Visible = mesaj != null;
        PerformLayout();
    }

    /// <summary>Kaydırmayı başa alır ve ilk görünür kutuya odaklanır.</summary>
    public void BasaDon()
    {
        _kaydirma.BasaDon();
        GirisCercevesi? ilk = _alanlar.Select(a => a.Cerceve).FirstOrDefault(AlanAcikMi);
        ilk?.Controls[0].Focus();
    }

    // Ekran ölçeğine (DPI) göre piksel değeri
    private int S(int deger) => (int)Math.Round(deger * DeviceDpi / 96f);

    private Label YeniEtiket(float boyut, FontStyle stil, Color renk)
    {
        var etiket = new Label
        {
            Font = new Font("Segoe UI", boyut, stil),
            ForeColor = renk,
            BackColor = Color.Transparent,
            UseMnemonic = false,
            AutoEllipsis = true,
            TextAlign = ContentAlignment.MiddleLeft
        };
        _kaydirma.Icerik.Controls.Add(etiket);
        return etiket;
    }

    private void DugmeHazirla(YuvarlakButon dugme, string metin, Color renk1, Color renk2, EventHandler tiklaninca)
    {
        dugme.Text = metin;
        dugme.Renk1 = renk1;
        dugme.Renk2 = renk2;
        dugme.KoseYaricapi = S(10);
        dugme.Font = new Font("Segoe UI Semibold", 9.5f);
        dugme.Click += tiklaninca;
        Controls.Add(dugme);
    }

    // Düğmeler ve mesaj kutusu kartın altında sabit; kayan alan üstte kalan yerde
    protected override void OnLayout(LayoutEventArgs e)
    {
        base.OnLayout(e);

        int x = S(16);
        int genislik = Width - 2 * x;
        int y = Height - S(14) - S(40);
        if (_silGorunur)
        {
            // Üç düğme yan yana: Sil | + Yeni | Kaydet
            int ucte = (genislik - 2 * S(8)) / 3;
            _btnSil.SetBounds(x, y, ucte, S(40));
            _btnIkinci.SetBounds(x + ucte + S(8), y, ucte, S(40));
            _btnKaydet.SetBounds(x + genislik - ucte, y, ucte, S(40));
        }
        else
        {
            int yarim = (genislik - S(8)) / 2;
            _btnIkinci.SetBounds(x, y, yarim, S(40));
            _btnKaydet.SetBounds(x + genislik - yarim, y, yarim, S(40));
        }

        // Visible, sayfa gizliyken hep false okunduğu için yazıya bakılır
        if (_mesaj.Text.Length > 0)
        {
            int yukseklik = _mesaj.GerekenYukseklik(genislik);
            y -= S(8) + yukseklik;
            _mesaj.SetBounds(x, y, genislik, yukseklik);
        }

        _kaydirma.SetBounds(S(4), S(6), Width - S(8), Math.Max(0, y - S(14)));
    }

    // Kayan alanın içindeki başlık, açıklama ve alanlar. Verilen genişlikte içeriğin yüksekliğini döndürür.
    private int Yerlesim(int icerikGenisligi, bool uygula)
    {
        int x = S(12);
        int genislik = Math.Max(1, icerikGenisligi - 2 * x);
        if (uygula)
        {
            _lblBaslik.SetBounds(x, S(6), genislik, S(28));
        }

        int y = S(38);
        if (_lblAciklama.Text.Length > 0)
        {
            int yukseklik = TextRenderer.MeasureText(_lblAciklama.Text, _lblAciklama.Font, new Size(genislik, 0),
                TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix).Height + S(2);
            if (uygula)
            {
                _lblAciklama.SetBounds(x, y - S(4), genislik, yukseklik);
            }
            y += yukseklik + S(4);
        }
        else if (uygula)
        {
            _lblAciklama.SetBounds(x, y, 0, 0);
        }

        // Gizlenen alanın etiketinin Visible'ı sayfa görünmezken de doğru okunmaz; bu yüzden çerçevenin kendi bayrağı kullanılır
        foreach (var (etiket, cerceve) in _alanlar)
        {
            if (!AlanAcikMi(cerceve))
            {
                continue;
            }
            if (uygula)
            {
                etiket.SetBounds(x, y, genislik, S(20));
                cerceve.SetBounds(x, y + S(21), genislik, S(36));
            }
            y += S(62);
        }
        return y + S(4);
    }

    private bool AlanAcikMi(GirisCercevesi cerceve) => !_gizliAlanlar.Contains(cerceve);
}
