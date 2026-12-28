using System.ComponentModel;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

namespace Marsa.Arayuz.Kontroller;

/// <summary>
/// Kartın içinde sadece DİKEY kayan alan. İçerik, Icerik paneline eklenir veya çizilir.
/// WinForms'un AutoScroll özelliği kullanılmaz (o, içerik bir an geniş kalınca yatay çubuk da açıyordu):
/// içerik paneli her zaman alanın genişliğine sığdırılır, kaydırma çubuğunu bu sınıf kendisi çizer.
/// Böylece yatay kaydırma hiçbir durumda çıkamaz.
///
/// İki çalışma şekli vardır:
/// - Normal (formlar, detay kartları): Icerik paneli içeriğin tamamı boyundadır ve kaydırınca yukarı taşınır.
///   İçine kutu, tablo gibi kontroller eklenebilir.
/// - ResimdenCiz = true (sadece kodla çizilen, içinde kontrol olmayan içerik, örn. Yardım): içerik BİR KEZ
///   bir resme çizilir ve saklanır; kaydırırken sadece resmin görünen kısmı ekrana kopyalanır, yeni çizim yapılmaz.
/// </summary>
public class KaydirmaAlani : Panel
{
    private readonly DikeyCubuk _cubuk;
    private readonly CizimPaneli _cizimPaneli;
    private int _kayma;

    // İçeriğin toplam yüksekliği (ResimdenCiz açıkken Icerik paneli sadece görünen alan kadardır)
    private int _yukseklik;

    /// <summary>Kayan içerik: genişliği alanın genişliğine eşit tutulur, yüksekliği YukseklikHesabi'ndan gelir.</summary>
    public Panel Icerik => _cizimPaneli;

    /// <summary>
    /// Verilen içerik genişliğinde içeriğin ne kadar uzun olacağı (piksel).
    /// Dar kartta yazılar alt satıra geçtiği için yükseklik genişliğe bağlıdır. Kodda verilir, tasarımcıda değil.
    /// </summary>
    [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
    public Func<int, int>? YukseklikHesabi { get; set; }

    /// <summary>
    /// true ise Tab ile aşağıdaki bir kutuya geçilince alan, kutu görünene kadar kayar (formlar için).
    /// Bilgi kartlarında kapalıdır: yoksa açılışta odak tabloya geçince kart kendiliğinden aşağı kayıyordu.
    /// </summary>
    [DefaultValue(false)]
    public bool OdaklananiGoster { get; set; }

    /// <summary>
    /// true ise içerik (Icerik.Paint) bir kez resme çizilip saklanır, kaydırma sadece resmi kopyalar.
    /// Sadece içinde kontrol OLMAYAN, tamamen kodla çizilen içerikte açılır; YukseklikHesabi da verilmelidir.
    /// Bu modda fare konumu Icerik'e göre değil görünen alana göredir: IcerikNoktasi ile çevrilir.
    /// İçerik değişince (soru açılınca vb.) Yenile() çağrılır; resim o zaman yeniden çizilir.
    /// </summary>
    [DefaultValue(false)]
    public bool ResimdenCiz
    {
        get => _cizimPaneli.ResimModu;
        set
        {
            _cizimPaneli.ResimModu = value;
            Yerlestir();
        }
    }

    public KaydirmaAlani()
    {
        // Çubuk ve içerik önce oluşturulur: Controls.Add yerleşimi hemen çalıştırır ve Yerlestir ikisini de kullanır
        _cubuk = new DikeyCubuk(this) { Visible = false };
        _cizimPaneli = new CizimPaneli(this);

        AutoScroll = false;
        BackColor = Tema.PanelZemini;
        Icerik.BackColor = Tema.PanelZemini;
        Controls.Add(Icerik);
        Controls.Add(_cubuk);
        _cubuk.BringToFront();

        // Fare tekerleği içeriğin neresinde çevrilirse çevrilsin alan kayar
        TekerlekBagla(Icerik);
        Icerik.ControlAdded += (s, e) => TekerlekBagla(e.Control!);
        // Tab ile aşağıdaki bir kutuya geçilince kutu görünene kadar kayar (OdaklananiGoster açıksa)
        Icerik.ControlAdded += (s, e) => e.Control!.Enter += (s2, e2) =>
        {
            if (OdaklananiGoster)
            {
                GoruneGetir((Control)s2!);
            }
        };
    }

    private int CubukGenisligi => SystemInformation.GetVerticalScrollBarWidthForDpi(DeviceDpi);

    // En fazla ne kadar kayabilir (içerik alandan kısaysa 0)
    private int EnFazlaKayma => Math.Max(0, _yukseklik - ClientSize.Height);

    /// <summary>
    /// Icerik üzerindeki fare konumunu içeriğin kendi koordinatına çevirir (tıklanan soruyu bulmak için).
    /// Normal modda Icerik zaten taşındığı için konum aynen döner.
    /// </summary>
    public Point IcerikNoktasi(Point nokta) => ResimdenCiz ? new Point(nokta.X, nokta.Y + _kayma) : nokta;

    /// <summary>İçerik değişti (yeni kayıt, yazı uzadı, soru açıldı): yükseklik yeniden hesaplanır, içerik yeniden çizilir.</summary>
    public void Yenile()
    {
        _cizimPaneli.ResmiAt();
        Yerlestir();
        Icerik.Invalidate();
    }

    /// <summary>Yeni bir kayıt gösterilince en üste döner.</summary>
    public void BasaDon() => Kaydir(0);

    protected override void OnLayout(LayoutEventArgs e)
    {
        base.OnLayout(e);
        Yerlestir();
    }

    // İçerik alandan uzunsa sağda kaydırma çubuğu çıkar ve içerik çubuğun yeri kadar daralır.
    // İçeriğin genişliği hiçbir zaman alanın genişliğini geçmez.
    private void Yerlestir()
    {
        // Kurucu bitmeden (Controls.Add sırasında) çağrılabilir
        if (_cizimPaneli == null)
        {
            return;
        }

        int genislik = ClientSize.Width;
        int eskiYukseklik = ResimdenCiz ? _yukseklik : Icerik.Height;
        int yukseklik = YukseklikHesabi?.Invoke(genislik) ?? eskiYukseklik;
        bool cubukGerekli = yukseklik > ClientSize.Height;
        if (cubukGerekli)
        {
            genislik -= CubukGenisligi;
            yukseklik = YukseklikHesabi?.Invoke(genislik) ?? yukseklik;
        }
        _yukseklik = yukseklik;

        // Pencere büyüyüp içerik kısalınca boşluk kalmasın
        _kayma = Math.Clamp(_kayma, 0, EnFazlaKayma);
        if (ResimdenCiz)
        {
            // Panel sadece görünen alan kadar ve hiç taşınmaz; resim boyu değişirse çizimde yeniden yapılır
            Icerik.SetBounds(0, 0, Math.Max(0, genislik), ClientSize.Height);
            Icerik.Invalidate();
        }
        else
        {
            bool kaydi = Icerik.Top != -_kayma;
            Icerik.SetBounds(0, -_kayma, Math.Max(0, genislik), yukseklik);
            if (kaydi)
            {
                GoruneniCiz();
            }
        }

        _cubuk.Visible = cubukGerekli;
        _cubuk.SetBounds(ClientSize.Width - CubukGenisligi, 0, CubukGenisligi, ClientSize.Height);
        _cubuk.Invalidate();
    }

    /// <summary>İçeriği verilen yere kaydırır (0 = en üst).</summary>
    public void Kaydir(int kayma)
    {
        kayma = Math.Clamp(kayma, 0, EnFazlaKayma);
        if (kayma == _kayma && (ResimdenCiz || Icerik.Top == -kayma))
        {
            return;
        }
        _kayma = kayma;

        if (ResimdenCiz)
        {
            // Yeni çizim yok: saklanan resmin başka bir kısmı kopyalanır (çok hızlı, bu yüzden hemen yapılır)
            Icerik.Invalidate();
            Icerik.Update();
        }
        else
        {
            // Panel taşınır (Windows eski pikselleri yeni yere kopyalar), sonra SADECE görünen kısım
            // hemen üstüne çizilir. Böylece ne boş alan görünür ne de eski çizim kalır.
            Icerik.Top = -_kayma;
            GoruneniCiz();
        }
        _cubuk.Invalidate();
        _cubuk.Update();
    }

    // Normal modda içeriğin sadece görünen kısmı (ve oradaki kutular) hemen yeniden çizilir
    private void GoruneniCiz()
    {
        Icerik.Invalidate(new Rectangle(0, _kayma, Icerik.Width, ClientSize.Height), true);
        Icerik.Update();
    }

    // Bir tekerlek tıkı 3 satır (60 piksel) kaydırır
    private void TekerlekleKaydir(int delta) => Kaydir(_kayma - delta * 60 * DeviceDpi / 96 / 120);

    // Tekerlek olayı işlendi sayılır; böylece üst kontrollere bir daha gidip iki kez kaydırmaz
    private void TekerlekBagla(Control kontrol)
    {
        kontrol.MouseWheel += (s, e) =>
        {
            TekerlekleKaydir(e.Delta);
            if (e is HandledMouseEventArgs islenen)
            {
                islenen.Handled = true;
            }
        };
    }

    protected override void OnMouseWheel(MouseEventArgs e)
    {
        base.OnMouseWheel(e);
        TekerlekleKaydir(e.Delta);
        if (e is HandledMouseEventArgs islenen)
        {
            islenen.Handled = true;
        }
    }

    // Odaklanan kontrol görünen alanın dışındaysa görünecek kadar kayar
    private void GoruneGetir(Control kontrol)
    {
        int ust = kontrol.Top;
        int alt = kontrol.Bottom;
        if (ust < _kayma)
        {
            Kaydir(ust);
        }
        else if (alt > _kayma + ClientSize.Height)
        {
            Kaydir(alt - ClientSize.Height);
        }
    }

    /// <summary>
    /// Kayan içerik paneli (çift tamponlu: titremez).
    /// Normal modda WinForms'un çizimi aynen kullanılır (Icerik.Paint içeriğin kendi koordinatında çizer).
    /// Resim modunda içerik bir kez resme çizilir, sonra hep o resimden kopyalanır; panel görünen alan kadar
    /// olduğu için çift tampon da küçüktür.
    /// </summary>
    private sealed class CizimPaneli : Panel
    {
        private readonly KaydirmaAlani _alan;
        private Bitmap? _resim;

        public CizimPaneli(KaydirmaAlani alan)
        {
            _alan = alan;
            DoubleBuffered = true;
            ResizeRedraw = true;
        }

        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public bool ResimModu { get; set; }

        /// <summary>Saklanan resim atılır; bir sonraki çizimde içerik yeniden resme çizilir.</summary>
        public void ResmiAt()
        {
            _resim?.Dispose();
            _resim = null;
        }

        // Resim modunda Icerik.Paint ekrana değil resme çizer (ResimdenKopyala içinde); ekrana resim kopyalanır.
        // Not: bu panelde saydam alt kontrol (etiket, yuvarlak düğme) varsa onların istediği çizim de buradan
        // geçer; resim modunda alt kontrol olmadığı için bu sadece normal modda olur ve normal yoldan gider.
        protected override void OnPaint(PaintEventArgs e)
        {
            if (ResimModu)
            {
                ResimdenKopyala(e);
            }
            else
            {
                base.OnPaint(e);
            }
        }

        // Resim modu: resim yoksa (veya boyu değiştiyse) içerik bir kez çizilir; sonra görünen kısım kopyalanır
        private void ResimdenKopyala(PaintEventArgs e)
        {
            int genislik = Math.Max(1, Width);
            int yukseklik = Math.Max(1, _alan._yukseklik);
            if (_resim == null || _resim.Width != genislik || _resim.Height != yukseklik)
            {
                ResmiAt();
                // Saydamlıksız biçim: TextRenderer (GDI) saydam resme yazınca yazı pikselleri saydam kalıyor
                _resim = new Bitmap(genislik, yukseklik, PixelFormat.Format32bppRgb);
                // Resmin çözünürlüğü ekranınki olsun (yazılar ekrandakiyle aynı boyda çizilir)
                _resim.SetResolution(e.Graphics.DpiX, e.Graphics.DpiY);
                using Graphics rg = Graphics.FromImage(_resim);
                var tumu = new Rectangle(0, 0, genislik, yukseklik);
                using (var zemin = new SolidBrush(BackColor))
                {
                    rg.FillRectangle(zemin, tumu);
                }
                base.OnPaint(new PaintEventArgs(rg, tumu));    // Icerik.Paint olayı resme çizer
            }

            Rectangle hedef = Rectangle.Intersect(e.ClipRectangle, ClientRectangle);
            if (hedef.Width <= 0 || hedef.Height <= 0)
            {
                return;
            }

            // Resmin bittiği yerin altı (içerik alandan kısaysa) düz zeminle doldurulur
            using (var zemin = new SolidBrush(BackColor))
            {
                e.Graphics.FillRectangle(zemin, hedef);
            }
            var kaynak = new Rectangle(hedef.X, hedef.Y + _alan._kayma, hedef.Width, hedef.Height);
            kaynak.Intersect(new Rectangle(0, 0, _resim.Width, _resim.Height));
            if (kaynak.Width <= 0 || kaynak.Height <= 0)
            {
                return;
            }
            // Bire bir kopya: büyütme/yumuşatma yapılmaz (yazılar bulanıklaşmasın)
            e.Graphics.InterpolationMode = InterpolationMode.NearestNeighbor;
            e.Graphics.PixelOffsetMode = PixelOffsetMode.Half;
            e.Graphics.CompositingMode = CompositingMode.SourceCopy;
            var ekrandaki = new Rectangle(kaynak.X, kaynak.Y - _alan._kayma, kaynak.Width, kaynak.Height);
            e.Graphics.DrawImage(_resim, ekrandaki, kaynak, GraphicsUnit.Pixel);
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                ResmiAt();
            }
            base.Dispose(disposing);
        }
    }

    /// <summary>
    /// Kodla çizilen dikey kaydırma çubuğu: kart renginde zemin, ortasında yuvarlak tutamaç
    /// (tablolardaki çubukla aynı görünüm). Tutamaç sürüklenir; boş yere tıklanınca bir sayfa kayar.
    /// </summary>
    private sealed class DikeyCubuk : Control
    {
        private readonly KaydirmaAlani _alan;
        private int? _surukleBaslangicY;
        private int _surukleBaslangicKayma;
        private bool _fareUzerinde;

        public DikeyCubuk(KaydirmaAlani alan)
        {
            _alan = alan;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer
                     | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            BackColor = Tema.PanelZemini;
        }

        private int S(int deger) => deger * DeviceDpi / 96;

        // Tutamacın boyu görünen kısmın içeriğe oranı kadar; yeri kaymaya göre
        private Rectangle Tutamac()
        {
            int icerik = Math.Max(1, _alan._yukseklik);
            int gorunen = _alan.ClientSize.Height;
            int boy = Math.Clamp(Height * gorunen / icerik, S(24), Height);
            int bosYol = Height - boy;
            int enFazla = _alan.EnFazlaKayma;
            int ust = enFazla == 0 ? 0 : bosYol * _alan._kayma / enFazla;
            return new Rectangle(0, ust, Width, boy);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Rectangle tutamac = Rectangle.Inflate(Tutamac(), -S(4), -S(2));
            if (tutamac.Width <= 0 || tutamac.Height <= 0)
            {
                return;
            }

            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            int yaricap = Math.Max(1, tutamac.Width / 2);
            using var yol = Sekiller.YuvarlakDikdortgen(tutamac, yaricap);
            // Fare üstündeyken veya sürüklenirken biraz açılır
            Color renk = _fareUzerinde || _surukleBaslangicY != null
                ? ControlPaint.Light(Tema.KaydirmaTutamaci, 0.3f)
                : Tema.KaydirmaTutamaci;
            using var firca = new SolidBrush(renk);
            e.Graphics.FillPath(firca, yol);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left)
            {
                return;
            }

            Rectangle tutamac = Tutamac();
            if (tutamac.Contains(e.Location))
            {
                _surukleBaslangicY = e.Y;
                _surukleBaslangicKayma = _alan._kayma;
            }
            else
            {
                // Tutamacın üstüne tıklanınca bir sayfa yukarı, altına tıklanınca bir sayfa aşağı
                int sayfa = Math.Max(S(20), _alan.ClientSize.Height - S(20));
                _alan.Kaydir(_alan._kayma + (e.Y < tutamac.Top ? -sayfa : sayfa));
            }
            Invalidate();
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (_surukleBaslangicY == null)
            {
                return;
            }

            // Tutamacın gidebileceği yol, içeriğin kayabileceği mesafeye denk gelir
            int bosYol = Math.Max(1, Height - Tutamac().Height);
            int fark = e.Y - _surukleBaslangicY.Value;
            _alan.Kaydir(_surukleBaslangicKayma + fark * _alan.EnFazlaKayma / bosYol);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            _surukleBaslangicY = null;
            Invalidate();
        }

        protected override void OnMouseEnter(EventArgs e)
        {
            base.OnMouseEnter(e);
            _fareUzerinde = true;
            Invalidate();
        }

        protected override void OnMouseLeave(EventArgs e)
        {
            base.OnMouseLeave(e);
            _fareUzerinde = false;
            Invalidate();
        }
    }
}
