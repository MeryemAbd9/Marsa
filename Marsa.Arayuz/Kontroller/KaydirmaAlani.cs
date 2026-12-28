using System.ComponentModel;

namespace Marsa.Arayuz.Kontroller;

/// <summary>
/// Kartın içinde sadece DİKEY kayan alan. İçerik, Icerik paneline eklenir veya çizilir.
/// WinForms'un AutoScroll özelliği kullanılmaz (o, içerik bir an geniş kalınca yatay çubuk da açıyordu):
/// içerik paneli her zaman alanın genişliğine sığdırılır, kaydırma çubuğunu bu sınıf kendisi çizer.
/// Böylece yatay kaydırma hiçbir durumda çıkamaz.
/// </summary>
public class KaydirmaAlani : Panel
{
    private readonly DikeyCubuk _cubuk;
    private int _kayma;

    /// <summary>Kayan içerik: genişliği alanın genişliğine eşit tutulur, yüksekliği YukseklikHesabi'ndan gelir.</summary>
    public Panel Icerik { get; } = new CizimPaneli();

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

    public KaydirmaAlani()
    {
        // Çubuk önce oluşturulur: Controls.Add yerleşimi hemen çalıştırır ve Yerlestir çubuğu kullanır
        _cubuk = new DikeyCubuk(this) { Visible = false };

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
    private int EnFazlaKayma => Math.Max(0, Icerik.Height - ClientSize.Height);

    /// <summary>İçerik değişti (yeni kayıt, yazı uzadı): yükseklik yeniden hesaplanır.</summary>
    public void Yenile()
    {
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
        int genislik = ClientSize.Width;
        int yukseklik = YukseklikHesabi?.Invoke(genislik) ?? Icerik.Height;
        bool cubukGerekli = yukseklik > ClientSize.Height;
        if (cubukGerekli)
        {
            genislik -= CubukGenisligi;
            yukseklik = YukseklikHesabi?.Invoke(genislik) ?? yukseklik;
        }

        // Pencere büyüyüp içerik kısalınca boşluk kalmasın
        _kayma = Math.Clamp(_kayma, 0, Math.Max(0, yukseklik - ClientSize.Height));
        bool kaydi = Icerik.Top != -_kayma;
        Icerik.SetBounds(0, -_kayma, Math.Max(0, genislik), yukseklik);
        if (kaydi)
        {
            // Pencere büyüyünce içerik aşağı kaydıysa eski çizim kalmasın
            Icerik.Invalidate(true);
        }

        _cubuk.Visible = cubukGerekli;
        _cubuk.SetBounds(ClientSize.Width - CubukGenisligi, 0, CubukGenisligi, ClientSize.Height);
        _cubuk.Invalidate();
    }

    /// <summary>İçeriği verilen yere kaydırır (0 = en üst).</summary>
    public void Kaydir(int kayma)
    {
        kayma = Math.Clamp(kayma, 0, EnFazlaKayma);
        if (kayma == _kayma && Icerik.Top == -kayma)
        {
            return;
        }
        _kayma = kayma;
        Icerik.Top = -_kayma;
        TamamenYenidenCiz();
        _cubuk.Invalidate();
    }

    // Panel taşınınca Windows eski pikselleri yeni yere kopyalar ve sadece yeni açılan şeridi çizdirir.
    // Kodla çizilen içerikte bu kopya eski çizimi yerinde bırakabiliyor (yazılar üst üste biniyordu).
    // Bu yüzden kaydırmadan sonra görünen içeriğin tamamı (içindeki kutular dahil) hemen yeniden çizilir.
    // İçerik paneli çift tamponlu olduğu için bu titreme yapmaz.
    private void TamamenYenidenCiz()
    {
        Invalidate();
        Icerik.Invalidate(true);
        Update();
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

    // Titremesin diye çift tamponlu çizim yapan panel
    private sealed class CizimPaneli : Panel
    {
        public CizimPaneli()
        {
            DoubleBuffered = true;
            ResizeRedraw = true;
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
            int icerik = Math.Max(1, _alan.Icerik.Height);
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

            e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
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
