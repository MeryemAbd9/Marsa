#if DEBUG
using System.Text;
using Marsa.IsMantigi.Servisler;

namespace Marsa.Arayuz.Kontroller;

/// <summary>
/// SADECE Debug: örnek veriler yüklenince eklenenlerin özetini ve açılan hesapların geçici şifrelerini
/// BİR KEZ gösterir. Şifreler hiçbir yerde saklanmaz; pencere kapanınca bir daha görülemez.
/// </summary>
public class OrnekVeriSonucPenceresi : Form
{
    public OrnekVeriSonucPenceresi(OrnekVeriSonucu sonuc)
    {
        Text = "Marsa — Örnek veriler yüklendi";
        FormBorderStyle = FormBorderStyle.FixedSingle;
        MaximizeBox = false;
        MinimizeBox = false;
        ShowInTaskbar = false;
        StartPosition = FormStartPosition.CenterParent;
        AutoScaleMode = AutoScaleMode.None;
        BackColor = Tema.Zemin;

        int x = S(28);
        int genislik = S(600);

        Controls.Add(Etiket("Örnek veriler yüklendi", new Font("Segoe UI", 15f, FontStyle.Bold), Tema.YaziAna,
            new Rectangle(x, S(20), genislik, S(32))));
        Controls.Add(Etiket($"{sonuc.GemiSayisi} gemi, {sonuc.AracSayisi} araç, {sonuc.TalepSayisi} ödeme talebi, " +
                            $"{sonuc.MakbuzSayisi} makbuz eklendi.",
            new Font("Segoe UI", 10f), Tema.YaziSoluk, new Rectangle(x, S(54), genislik, S(22))));

        // Hesaplar: rol, ad soyad, kullanıcı adı, geçici şifre
        int y = S(92);
        int[] sutunlar = [S(150), S(170), S(150), S(130)];
        string[] basliklar = ["Rol", "Ad soyad", "Kullanıcı adı", "Geçici şifre"];
        SatirEkle(basliklar, y, sutunlar, new Font("Segoe UI Semibold", 9.5f), Tema.YaziSoluk, null);
        y += S(28);

        var kopyaMetni = new StringBuilder();
        foreach (OrnekHesap hesap in sonuc.Hesaplar)
        {
            string[] hucreler = [HesapGorunumu.RolAdi(hesap.Rol), hesap.AdSoyad, hesap.KullaniciAdi, hesap.GeciciSifre];
            SatirEkle(hucreler, y, sutunlar, new Font("Segoe UI", 10f), Tema.YaziAna, new Font("Consolas", 11f, FontStyle.Bold));
            kopyaMetni.AppendLine(string.Join("\t", hucreler));
            y += S(30);
        }

        y += S(12);
        const string uyari = "Bu şifreler bir daha gösterilmeyecek. Her kullanıcı ilk girişte bu geçici şifreyi yazar " +
                             "ve kendi yeni şifresini iki kez girer. Onay bekleyen tüccar başvurusunun şifresi " +
                             "rastgeledir ve gösterilmez; bu hesap sadece Kullanıcılar listesinde görünmesi içindir.";
        var mesaj = new MesajKutusu { Tur = MesajTuru.Uyari, BackColor = Tema.Zemin, Text = uyari };
        mesaj.Bounds = new Rectangle(x, y, genislik, mesaj.GerekenYukseklik(genislik));
        Controls.Add(mesaj);

        y = mesaj.Bottom + S(18);
        int dugmeGenisligi = (genislik - S(12)) / 2;
        var btnKopyala = Dugme("Hepsini kopyala", Tema.IcZemin, new Rectangle(x, y, dugmeGenisligi, S(42)));
        btnKopyala.Click += (s, e) =>
        {
            Clipboard.SetText(kopyaMetni.ToString());
            btnKopyala.Text = "Kopyalandı";
            btnKopyala.Invalidate();
        };
        Controls.Add(btnKopyala);

        var btnTamam = Dugme("Tamam", Tema.VurguKoyu,
            new Rectangle(x + dugmeGenisligi + S(12), y, dugmeGenisligi, S(42)));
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
    }

    // Ekran ölçeğine (DPI) göre piksel değeri
    private int S(int deger) => (int)Math.Round(deger * DeviceDpi / 96f);

    // Bir tablo satırı; son sütun (şifre) ayrı yazı tipi ve turuncu renkle
    private void SatirEkle(string[] hucreler, int y, int[] sutunlar, Font font, Color renk, Font? sifreFontu)
    {
        int hx = S(28);
        for (int i = 0; i < hucreler.Length; i++)
        {
            bool sifreMi = sifreFontu != null && i == hucreler.Length - 1;
            Controls.Add(Etiket(hucreler[i], sifreMi ? sifreFontu! : font, sifreMi ? Tema.KartTuruncuVurgu : renk,
                new Rectangle(hx, y, sutunlar[i] - S(8), S(26))));
            hx += sutunlar[i];
        }
    }

    private YuvarlakButon Dugme(string metin, Color renk, Rectangle alan) => new()
    {
        Text = metin,
        Font = new Font("Segoe UI Semibold", 10f),
        Renk1 = renk,
        Renk2 = renk,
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
#endif
