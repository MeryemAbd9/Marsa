using System.Globalization;
using Marsa.IsMantigi.Guvenlik;
using Marsa.VeriErisim.Enumlar;
using Marsa.VeriErisim.Sabitler;

namespace Marsa.IsMantigi.Servisler;

/// <summary>Yardım ekranında bir menü sayfasının açıklaması: ne işe yarar ve nasıl kullanılır.</summary>
public sealed record YardimBolumu(MenuSayfasi Sayfa, string Baslik, string Aciklama, IReadOnlyList<string> Adimlar);

/// <summary>Sık sorulan bir soru ve cevabı.</summary>
public sealed record SikSorulanSoru(string Soru, string Cevap);

/// <summary>"Program hakkında" kartının bilgileri. Sürüm numarası arayüzün proje dosyasından gelir.</summary>
public sealed record ProgramBilgisi(string Ad, string Aciklama, string Proje, IReadOnlyList<string> Notlar);

/// <summary>
/// Yardım ekranının metinleri. Kullanıcı sadece kendi rolünün gördüğü ekranların açıklamasını ve
/// kendi rolüyle ilgili soruları görür. Kural sayıları (gün, saat, çarpan, oran) koda yazılmaz;
/// Ayar tablosundan okunur, böylece müdür bir kuralı değiştirince yardım metni de değişir.
/// </summary>
public class YardimServisi
{
    private static readonly CultureInfo Turkce = CultureInfo.GetCultureInfo("tr-TR");

    private readonly AyarServisi _ayarlar;

    public YardimServisi(AyarServisi ayarlar)
    {
        _ayarlar = ayarlar;
    }

    // ---------- Ekran rehberi ----------

    /// <summary>Rolün menüsündeki sayfaların açıklamaları, menüdeki sırayla.</summary>
    public List<YardimBolumu> EkranRehberi(KullaniciRolu rol)
    {
        return MenuYetkileri.SayfalariGetir(rol).Select(sayfa => SayfaAciklamasi(sayfa, rol)).ToList();
    }

    private static YardimBolumu SayfaAciklamasi(MenuSayfasi sayfa, KullaniciRolu rol)
    {
        bool tuccar = rol == KullaniciRolu.Tuccar;
        return sayfa switch
        {
            MenuSayfasi.AnaSayfa => new(sayfa, "Ana sayfa",
                tuccar
                    ? "Araçlarınızın ve ödeme taleplerinizin günlük özeti."
                    : "Limanın günlük özeti: sayı kartları, rıhtımların durumu ve son işlemler.",
                tuccar
                    ? ["Kartlarda sahadaki araçlarınızın ve bekleyen taleplerinizin sayısı görünür.",
                       "\"Son işlemler\" tablosunda size ait son ödeme talepleri ve makbuzlar listelenir."]
                    : ["Kartlardaki sayılar her açılışta veritabanından yeniden okunur.",
                       "\"Liman detayları\" kartı rıhtımların dolu ya da boş olduğunu gösterir.",
                       "\"Son işlemler\" tablosunda en son talepler ve makbuzlar listelenir."]),

            MenuSayfasi.Gemiler => new(sayfa, "Gemiler",
                "Limana gelen gemilerin kaydı, aşamaları ve rıhtım ücreti.",
                GemiAdimlari(rol)),

            MenuSayfasi.Islemler => new(sayfa, "İşlemler",
                tuccar
                    ? "Size ait araçların listesi ve her aracın güncel ücreti (sadece okunur)."
                    : "Sahadaki araçların listesi, araç kaydı ve araç işlemleri.",
                AracAdimlari(rol)),

            MenuSayfasi.Ucretler => new(sayfa, "Ücretler",
                tuccar
                    ? "Size ait ödeme talepleri ve makbuzlar (sadece okunur)."
                    : "Ödeme talepleri ve makbuzlar.",
                UcretAdimlari(rol)),

            MenuSayfasi.Raporlar => new(sayfa, "Raporlar",
                "Seçilen dönemdeki tahsilatların grafiği, özeti ve PDF raporu.",
                RaporAdimlari(rol)),

            MenuSayfasi.Ayarlar => new(sayfa, "Ayarlar",
                "Kullanıcılar, kayıt başvuruları, şifre talepleri, tüccarlar, acenteler ve tarifeler.",
                ["Kullanıcılar: onay bekleyen başvurular ve şifre talepleri listenin en üstündedir; seçip onaylayın veya reddedin.",
                 "Yeni kullanıcıda ve şifre sıfırlamada şifreyi program üretir ve bir kez gösterir; kullanıcı ilk girişte kendi şifresini belirler.",
                 "Tüccarlar ve Acenteler: listeden seçip düzenleyin veya \"+ Yeni\" ile ekleyin. \"Sil\" sadece hiçbir " +
                 "kayda bağlı olmayan tüccar ve acenteyi siler (gemisi, aracı, hesabı veya talebi olan silinmez).",
                 "Tarifeler bu ekranda sadece okunur."]),

            MenuSayfasi.Yardim => new(sayfa, "Yardım",
                "Bu ekran: rolünüzün kullandığı ekranların açıklaması ve sık sorulan sorular.",
                ["Bir soruya tıklayınca cevabı açılır, tekrar tıklayınca kapanır."]),

            _ => throw new ArgumentException("Menü sayfası tanımlı değil.")
        };
    }

    private static List<string> GemiAdimlari(KullaniciRolu rol)
    {
        var adimlar = new List<string> { "Listeden bir gemi seçince sağda bilgileri ve aşamaları görünür." };
        if (YetkiKontrolu.GemiKaydiYapabilir(rol))
        {
            adimlar.Add("\"+ Yeni gemi\" ile gemiyi boş bir rıhtıma kaydedin; bir rıhtımda aynı anda tek gemi olabilir.");
            adimlar.Add("Boşaltma bitince \"Boşaltma bitti\", ödeme yapıldıktan sonra \"Gemi ayrıldı\" düğmesine basın.");
        }
        if (YetkiKontrolu.TalepCikarabilir(rol))
        {
            adimlar.Add("Boşaltma bitince \"Ödeme talebi çıkar\" ile acente için rıhtım ücreti talebi çıkarın.");
        }
        return adimlar;
    }

    private static List<string> AracAdimlari(KullaniciRolu rol)
    {
        if (rol == KullaniciRolu.Tuccar)
        {
            return ["Aracınızı şasi numarasıyla (tamamı veya son haneleri) arayabilirsiniz.",
                    "Bir araç seçince bugünkü ücreti ve kalemleri sağda görünür.",
                    "Ödeme talebi saha sorumlusu tarafından çıkarılır; ödeme maliyeye yapılır."];
        }

        var adimlar = new List<string>
        {
            "Aracı şasi numarasıyla (tamamı veya son haneleri) arayın; gemi ve durum süzgeçleriyle listeyi daraltın.",
            "Bir araç seçince güncel ücreti ve yapılabilecek işlemler sağda görünür."
        };
        if (YetkiKontrolu.AracKaydiYapabilir(rol))
        {
            adimlar.Add("\"+ Yeni araç\" ile aracı kaydedin; tüccar listede yoksa formdan yeni tüccar ekleyebilirsiniz.");
            adimlar.Add("Ödemesi tamamlanan araç için \"Çıkış yap\" düğmesine basın.");
        }
        if (YetkiKontrolu.TalepCikarabilir(rol))
        {
            adimlar.Add("\"Ödeme talebi çıkar\" ile tüccar için ödeme talebi çıkarın.");
        }
        if (YetkiKontrolu.LimanaDevredebilir(rol))
        {
            adimlar.Add("Azami saha süresini geçen araç \"Limana devret\" ile limana devredilir.");
        }
        return adimlar;
    }

    private static List<string> UcretAdimlari(KullaniciRolu rol)
    {
        if (rol == KullaniciRolu.Tuccar)
        {
            return ["\"Ödeme talepleri\" sekmesinde bekleyen ve ödenmiş talepleriniz görünür.",
                    "\"Makbuzlar\" sekmesinde makbuzunuzu seçip \"Önizle / Yazdır\" ile yazdırabilir veya PDF olarak kaydedebilirsiniz."];
        }

        var adimlar = new List<string>
        {
            "Üstteki arama kutusu ve süzgeçlerle (durum, tür, tarih) listeyi daraltın.",
            "Bir talep seçince kalemleri ve tutarı sağda görünür."
        };
        if (YetkiKontrolu.OdemeAlabilir(rol))
        {
            adimlar.Add("\"Ödeme al\" ile ödemeyi tahsil edin; makbuz kendiliğinden kesilir.");
        }
        if (YetkiKontrolu.TalepCikarabilir(rol))
        {
            adimlar.Add("Geçersiz kalan talebi \"Talebi iptal et\" ile iptal edin; talepler silinmez.");
        }
        if (YetkiKontrolu.MakbuzlariGorebilir(rol))
        {
            adimlar.Add("\"Makbuzlar\" sekmesinde makbuzu seçip \"Önizle / Yazdır\" ile yazdırabilir veya PDF olarak kaydedebilirsiniz.");
        }
        return adimlar;
    }

    private static List<string> RaporAdimlari(KullaniciRolu rol)
    {
        var adimlar = new List<string>
        {
            "Dönemi seçin (bugün, bu hafta, bu ay veya özel aralık) ve \"Göster\"e basın; grafik ve özet kartları gelir.",
            "\"PDF rapor al\" ile raporu kaydedebilir veya yazdırabilirsiniz."
        };
        if (YetkiKontrolu.RaporuYorumlayabilir(rol))
        {
            adimlar.Add("\"YZ ile yorumla\" raporu yapay zekâya kısaca yorumlatır; sayıları program hesaplar.");
        }
        return adimlar;
    }

    // ---------- Sık sorulan sorular ----------

    /// <summary>Rolün sorabileceği sorular. Sayılar Ayar tablosundan okunur.</summary>
    public List<SikSorulanSoru> SikSorulanlar(KullaniciRolu rol)
    {
        var sorular = new List<SikSorulanSoru> { SifreSorusu(rol) };

        if (YetkiKontrolu.AraclariGorebilir(rol))
        {
            sorular.Add(AracCikisSorusu(rol));
            sorular.Add(AracUcretiSorusu());
        }
        if (YetkiKontrolu.GemileriGorebilir(rol))
        {
            sorular.Add(new("Gemi neden ayrılamıyor?",
                "Gemi iki durumda ayrılamaz: boşaltma bitişi girilmemişse veya rıhtım ücreti tamamen ödenmemişse. " +
                "Ödemeden sonra gecikme ücreti arttıysa farkın da ödenmesi gerekir. Detay kartında geminin hangi " +
                "aşamada olduğu ve neyin beklendiği yazar."));
        }
        if (YetkiKontrolu.GemileriGorebilir(rol) || YetkiKontrolu.OdemeAlabilir(rol))
        {
            sorular.Add(GecikmeSorusu());
        }
        if (YetkiKontrolu.UcretleriGorebilir(rol))
        {
            sorular.Add(TalepGecerlilikSorusu(rol));
        }
        if (YetkiKontrolu.AsistaniKullanabilir(rol))
        {
            sorular.Add(AsistanSorusu(rol));
        }
        if (YetkiKontrolu.AyarlariYonetebilir(rol))
        {
            sorular.Add(new("Üst çubuktaki zil ne gösterir?",
                "Onay bekleyen tüccar kayıt başvurularının ve \"Şifremi unuttum\" taleplerinin toplam sayısını. " +
                "Zile basınca Ayarlar > Kullanıcılar açılır; bekleyenler listenin en üstündedir."));
        }
        return sorular;
    }

    private static SikSorulanSoru SifreSorusu(KullaniciRolu rol)
    {
        string cevap = rol switch
        {
            KullaniciRolu.Tuccar =>
                "Giriş ekranında \"Şifremi unuttum\"a basın; kullanıcı adınızı ve Vergi / Kimlik No'nuzu yazın. " +
                "Müdür talebi onaylayınca size geçici bir şifre iletilir. Bu şifreyle girince programa girmeden önce " +
                "kendi yeni şifrenizi iki kez yazarsınız.",
            KullaniciRolu.Mudur =>
                "Bu sürümde müdür kendi şifresini programdan değiştiremez veya sıfırlayamaz; bu özellik sonraki " +
                "sürümde eklenecek. Diğer kullanıcıların şifresini Ayarlar > Kullanıcılar'da \"Şifre sıfırla\" ile " +
                "sıfırlarsınız: program geçici şifre üretir, kullanıcı ilk girişte kendi şifresini belirler.",
            _ =>
                "Müdüre başvurun. Müdür \"Şifre sıfırla\" ile geçici bir şifre üretir ve size iletir. Bu şifreyle " +
                "girince programa girmeden önce kendi yeni şifrenizi iki kez yazarsınız. Müdür sizin şifrenizi hiçbir " +
                "zaman göremez."
        };
        return new("Şifremi unuttum, ne yapmalıyım?", cevap);
    }

    private SikSorulanSoru AracCikisSorusu(KullaniciRolu rol)
    {
        int azami = Tam(AyarAnahtarlari.AzamiSahaGunu);
        string cevap =
            "Araç, ücreti tamamen ödenmeden sahadan çıkamaz. Ödemeden sonra günler geçip ardiye arttıysa farkın da " +
            "ödenmesi gerekir. Sahada " + azami + " günü geçen araç için talep, ödeme ve çıkış yapılamaz; araç " +
            "limana devredilir.";
        if (rol == KullaniciRolu.Tuccar)
        {
            cevap += " Aracınızın durumunu İşlemler ekranında görebilirsiniz.";
        }
        return new("Araç neden çıkış yapamıyor?", cevap);
    }

    private SikSorulanSoru AracUcretiSorusu()
    {
        int muafiyet = Tam(AyarAnahtarlari.MuafiyetGunu);
        int cezali = Tam(AyarAnahtarlari.CezaliMuafiyetGunu);
        decimal tavan = _ayarlar.Getir(AyarAnahtarlari.DegerTavanOrani);
        return new("Araç ücreti nasıl hesaplanır?",
            "Araç ücreti üç kalemdir ve USD ile ödenir. Boşaltma: araç kendi motoruyla inerse ücret yoktur; " +
            "mekanizmayla indirilirse ağırlık sınıfına göre bir kez alınır. Garaj: her araç için ağırlık sınıfına " +
            "göre bir kez alınır. Ardiye: araç " + muafiyet + " gün içinde çıkarsa alınmaz; " + muafiyet +
            " günü geçerse muafiyet " + cezali + " güne düşer ve " + (cezali + 1) + ". günden itibaren her gün için " +
            "tarifedeki gün aralığına göre alınır. Gün parçası tam gün sayılır. Toplam ücretin üst sınırı: araç değeri × %" +
            Sayi(tavan * 100) + ". Toplam bunu geçerse fark \"tavan indirimi\" olarak düşülür. Fiyatlar " +
            "tarifelerden gelir.");
    }

    private SikSorulanSoru GecikmeSorusu()
    {
        decimal tonBasina = _ayarlar.Getir(AyarAnahtarlari.RihtimTonBasinaUcret);
        int muhlet = Tam(AyarAnahtarlari.BosaltmaSonrasiMuhletSaat);
        decimal muzaaf = _ayarlar.Getir(AyarAnahtarlari.MuzaafCarpani);
        decimal triple = _ayarlar.Getir(AyarAnahtarlari.TripleCarpani);
        int esik = Tam(AyarAnahtarlari.TripleGunEsigi);
        return new("Gemi gecikme ücreti nasıl hesaplanır?",
            "Rıhtım ücretini acente öder. Günlük ücret, geminin boş ağırlığı × " + Sayi(tonBasina) + " USD'dir; " +
            "yanaşmadan boşaltma bitişine kadarki günler normal ücretle hesaplanır. Boşaltma bittikten sonra " +
            muhlet + " saat mühlet vardır. Gemi mühlet içinde ayrılmazsa gecikme günleri başlar: gecikme " + esik +
            " güne kadarsa her gecikme günü " + Sayi(muzaaf) + " katı, " + esik + " günü geçerse BÜTÜN gecikme " +
            "günleri " + Sayi(triple) + " katı ücretle hesaplanır. Gün parçası tam gün sayılır.");
    }

    private static SikSorulanSoru TalepGecerlilikSorusu(KullaniciRolu rol)
    {
        string cevap =
            "Ardiye her gün arttığı için araç ödeme talebi sadece çıkarıldığı gün geçerlidir. Ödenmeden ertesi güne " +
            "kalan talep iptal edilir ve güncel tutarla yeni talep çıkarılır. Gemide de gecikme ücreti artarsa " +
            "bekleyen talep iptal edilip yenisi çıkarılır. Talepler silinmez, iptal edilmiş olarak kalır.";
        if (rol == KullaniciRolu.Tuccar)
        {
            cevap += " Yeni talep için saha sorumlusuna başvurun.";
        }
        return new("Ödeme talebi neden ertesi gün geçersiz oluyor?", cevap);
    }

    private SikSorulanSoru AsistanSorusu(KullaniciRolu rol)
    {
        string cevap =
            "Sağ alttaki yuvarlak robot düğmesi asistanı açar. Asistan sadece okur, hiçbir işlem yapmaz. Sayıları " +
            "program hesaplar; yapay zekâ sadece açıklar. Yine de cevaplar hatalı olabilir, önemli bir kararda " +
            "ilgili ekrandan kontrol edin. Sohbet sadece bellekte tutulur, programdan çıkınca silinir.";
        cevap += rol == KullaniciRolu.Tuccar
            ? " Sadece kendi araçlarınızı sorabilirsiniz; örneğin bugün, yarın veya birkaç gün sonra çıkarsanız ne " +
              "kadar ödeyeceğinizi."
            : " \"Dikkat gerektirenler\" sorusu azami saha süresine " + Tam(AyarAnahtarlari.AsistanUyariGunu) +
              " gün veya daha az kalan araçları, gecikmedeki gemileri ve dünden kalan talepleri listeler.";
        return new("Asistan ne yapabilir?", cevap);
    }

    // ---------- Program hakkında ----------

    /// <summary>"Program hakkında" kartı. Gerçek liman veya kurum adı yazılmaz.</summary>
    public static ProgramBilgisi Hakkinda() => new(
        "Marsa",
        "Liman Araç Ücret Takip Sistemi",
        "Fırat Üniversitesi YMH219 Nesne Tabanlı Programlama dönem projesi.",
        ["Programdaki bütün fiyatlar örnektir; gerçek bir limanın fiyatları değildir.",
         "Asistan yapay zekâ kullanır. Cevapları kontrol edin; yapay zekâ hata yapabilir."]);

    // ---------- Yardımcılar ----------

    private int Tam(string anahtar) => (int)_ayarlar.Getir(anahtar);

    private static string Sayi(decimal sayi) => sayi.ToString("0.##", Turkce);
}
