#if DEBUG
using Marsa.IsMantigi.Guvenlik;
using Marsa.VeriErisim.Enumlar;
using Marsa.VeriErisim.Varliklar;

namespace Marsa.IsMantigi.Servisler;

/// <summary>Örnek veriyle açılan hesap ve ekranda bir kez gösterilecek geçici şifresi.</summary>
public record OrnekHesap(KullaniciRolu Rol, string AdSoyad, string KullaniciAdi, string GeciciSifre);

/// <summary>Örnek veri yüklemesinin özeti.</summary>
public record OrnekVeriSonucu(List<OrnekHesap> Hesaplar, int GemiSayisi, int AracSayisi, int TalepSayisi, int MakbuzSayisi);

/// <summary>
/// SADECE Debug derlemesinde: sunum ve ekran görüntüleri için boş veritabanına hayali ama gerçekçi veri ekler.
/// Bütün kayıtlar normal servislerle ve doğru rolün kullanıcısıyla eklenir (SQL yok); böylece kurallar aynen çalışır.
/// Geçmiş tarihli işlemler için programın saati sırayla geriye ayarlanır ve iş bitince (hata olsa bile) gerçek saate döner.
/// Bütün adlar, numaralar ve tutarlar hayalidir.
/// </summary>
public class OrnekVeriServisi
{
    private readonly ProgramSaati _saat;
    private readonly KullaniciServisi _kullaniciServisi;
    private readonly KayitServisi _kayitServisi;
    private readonly TanimServisi _tanimServisi;
    private readonly GemiServisi _gemiServisi;
    private readonly AracServisi _aracServisi;
    private readonly OdemeTalebiServisi _talepServisi;
    private readonly MakbuzServisi _makbuzServisi;
    private readonly TahsilatServisi _tahsilatServisi;

    public OrnekVeriServisi(ProgramSaati saat, KullaniciServisi kullaniciServisi, KayitServisi kayitServisi,
        TanimServisi tanimServisi, GemiServisi gemiServisi, AracServisi aracServisi, OdemeTalebiServisi talepServisi,
        MakbuzServisi makbuzServisi, TahsilatServisi tahsilatServisi)
    {
        _saat = saat;
        _kullaniciServisi = kullaniciServisi;
        _kayitServisi = kayitServisi;
        _tanimServisi = tanimServisi;
        _gemiServisi = gemiServisi;
        _aracServisi = aracServisi;
        _talepServisi = talepServisi;
        _makbuzServisi = makbuzServisi;
        _tahsilatServisi = tahsilatServisi;
    }

    /// <summary>
    /// Örnek veri yüklenebiliyorsa null, yüklenemiyorsa nedeni. Sadece müdür yükler ve veritabanında
    /// tarife, ayar ve rıhtımlar dışında hiçbir kayıt (müdürün kendisi hariç) olmamalıdır.
    /// </summary>
    public string? YuklemeEngeli(Kullanici yapan)
    {
        if (yapan.Rol != KullaniciRolu.Mudur)
        {
            return "Örnek verileri sadece müdür yükleyebilir.";
        }

        bool kayitVar =
            _kullaniciServisi.Kullanicilar().Any(k => k.Id != yapan.Id) ||
            _tanimServisi.Tuccarlar().Count > 0 ||
            _tanimServisi.Acenteler().Count > 0 ||
            _gemiServisi.GemileriGetir(yapan).Count > 0 ||
            _aracServisi.AraclariGetir(yapan).Count > 0 ||
            _tahsilatServisi.TalepleriGetir(yapan).Count > 0 ||
            _tahsilatServisi.MakbuzlariGetir(yapan).Count > 0;

        return kayitVar
            ? "Veritabanında kayıt var. Örnek veriler sadece boş (yeni) bir veritabanına yüklenebilir."
            : null;
    }

    /// <summary>
    /// Örnek verileri ekler. Geri alınamaz. Açılan hesapların geçici şifrelerini döndürür (hiçbir yerde saklanmaz).
    /// </summary>
    public OrnekVeriSonucu Yukle(Kullanici mudur)
    {
        string? engel = YuklemeEngeli(mudur);
        if (engel != null)
        {
            throw new InvalidOperationException(engel);
        }

        // Bütün zamanlar bu andan geriye doğru hesaplanır
        DateTime simdi = DateTime.Now;
        var senaryo = new Senaryo(simdi);

        try
        {
            return senaryo.Calistir(this, mudur);
        }
        finally
        {
            // Hata olsa bile program gerçek saate döner
            _saat.GercekSaateDon();
        }
    }

    // ---------- Örnek içerik (hepsi hayali) ----------

    // Aracın hikâyesinin sonu
    private enum AracSonu
    {
        Sahada = 1,         // hâlâ sahada, talep yok
        Cikti = 2,          // talep, ödeme ve çıkış aynı gün
        BugunTalep = 3,     // bugün talep çıkarıldı, ödeme bekliyor
        DundenKalan = 4,    // dün talep çıkarıldı, ödenmedi (süresi doldu)
        BugunCikti = 5      // bugün talep, ödeme ve çıkış
    }

    private record OrnekGemi(string Kod, string Ad, string SeferNo, decimal BosAgirlikTon, int RihtimNo, int AcenteSira,
        DateTime Yanasma, DateTime? BosaltmaBitis, DateTime? Odeme, DateTime? Ayrilis, DateTime? BugunTalep);

    private record OrnekArac(string SasiNo, string Tur, string Renk, decimal Ton, decimal Deger, bool Mekanizmayla,
        string GemiKodu, int TuccarSira, DateTime Giris, AracSonu Sonu, DateTime? Islem);

    // Saati sırayla ilerleterek yapılacak bir iş
    private record Olay(DateTime Zaman, int Sira, Action Is);

    /// <summary>Bir yüklemenin bütün adımları ve o sırada açılan kayıtlar.</summary>
    private sealed class Senaryo
    {
        private readonly DateTime _simdi;
        private readonly DateTime _bugun;

        private readonly Dictionary<KullaniciRolu, Kullanici> _calisanlar = new();
        private readonly List<Acente> _acenteler = new();
        private readonly List<Tuccar> _tuccarlar = new();
        private readonly Dictionary<string, Gemi> _gemiler = new();
        private readonly Dictionary<int, int> _rihtimIdleri = new();
        private int _talepSayisi;
        private int _makbuzSayisi;

        public Senaryo(DateTime simdi)
        {
            _simdi = simdi;
            _bugun = simdi.Date;
        }

        // "gun" gün önce, saat:dakika (dün ve daha eski günler; her zaman geçmiştedir)
        private DateTime Gun(int gun, int saat, int dakika = 0) =>
            _bugun.AddDays(-gun).AddHours(saat).AddMinutes(dakika);

        // Bugün gece yarısı ile şu an arasında bir an (oran 0..1); program hangi saatte çalışırsa çalışsın geçmiştedir
        private DateTime Bugun(double oran) => _bugun + (_simdi - _bugun) * oran;

        public OrnekVeriSonucu Calistir(OrnekVeriServisi s, Kullanici mudur)
        {
            List<OrnekHesap> hesaplar = HesaplariAc(s, mudur);
            Kullanici rihtimci = _calisanlar[KullaniciRolu.RihtimGozetmeni];
            Kullanici sahaci = _calisanlar[KullaniciRolu.SahaGozetmeni];

            foreach ((string ad, string telefon) in Acenteler)
            {
                _acenteler.Add(s._tanimServisi.AcenteEkle(rihtimci, ad, telefon));
            }
            foreach ((string ad, string telefon, string vergiNo) in Tuccarlar)
            {
                _tuccarlar.Add(s._tanimServisi.TuccarEkle(sahaci, ad, telefon, vergiNo));
            }

            // Araçları olan tüccarın hesabı (ilk tüccar)
            YeniKullaniciSonucu tuccarHesabi = s._kullaniciServisi.Ekle(mudur, _tuccarlar[0].AdSoyad, "kuzey.yildizi",
                KullaniciRolu.Tuccar, _tuccarlar[0].Id);
            hesaplar.Add(new OrnekHesap(KullaniciRolu.Tuccar, tuccarHesabi.Kullanici.AdSoyad,
                tuccarHesabi.Kullanici.KullaniciAdi, tuccarHesabi.GeciciSifre));

            // Onay bekleyen tüccar başvurusu: şifresi rastgele üretilir, hiç gösterilmez ve saklanmaz
            string rastgele = GeciciSifre.Uret() + GeciciSifre.Uret();
            s._kayitServisi.TuccarKayitOl(new TuccarKayitBilgisi("Sahil Oto Pazarlama", "0 (000) 000 00 17",
                "1000000017", "sahil.oto", rastgele, rastgele));

            foreach (RihtimDurumu rihtim in s._gemiServisi.RihtimlariGetir(mudur))
            {
                _rihtimIdleri[rihtim.Numara] = rihtim.Id;
            }

            // Gemi ve araç işlemleri zaman sırasıyla; her işlemden önce saat o ana ayarlanır
            List<Olay> olaylar = Olaylar(s);
            foreach (Olay olay in olaylar.OrderBy(o => o.Zaman).ThenBy(o => o.Sira))
            {
                s._saat.Ayarla(olay.Zaman);
                olay.Is();
            }

            return new OrnekVeriSonucu(hesaplar, Gemiler().Count, Araclar().Count, _talepSayisi, _makbuzSayisi);
        }

        // Her rolden bir çalışan; şifreyi program üretir, ilk girişte kullanıcı değiştirir
        private List<OrnekHesap> HesaplariAc(OrnekVeriServisi s, Kullanici mudur)
        {
            var hesaplar = new List<OrnekHesap>();
            (KullaniciRolu Rol, string AdSoyad, string KullaniciAdi)[] calisanlar =
            [
                (KullaniciRolu.RihtimGozetmeni, "Selin Aydın", "rihtim.gozetmeni"),
                (KullaniciRolu.SahaGozetmeni, "Murat Çelik", "saha.gozetmeni"),
                (KullaniciRolu.SahaSorumlusu, "Elif Şahin", "saha.sorumlusu"),
                (KullaniciRolu.Maliye, "Kerem Yıldız", "maliye")
            ];

            foreach ((KullaniciRolu rol, string adSoyad, string kullaniciAdi) in calisanlar)
            {
                YeniKullaniciSonucu sonuc = s._kullaniciServisi.Ekle(mudur, adSoyad, kullaniciAdi, rol, null);
                _calisanlar[rol] = sonuc.Kullanici;
                hesaplar.Add(new OrnekHesap(rol, adSoyad, sonuc.Kullanici.KullaniciAdi, sonuc.GeciciSifre));
            }
            return hesaplar;
        }

        private static readonly (string Ad, string Telefon)[] Acenteler =
        [
            ("Mavi Rota Gemi Acenteliği", "0 (000) 000 00 01"),
            ("Poyraz Denizcilik", "0 (000) 000 00 02"),
            ("Lodos Acentelik", "0 (000) 000 00 03")
        ];

        private static readonly (string Ad, string Telefon, string VergiNo)[] Tuccarlar =
        [
            ("Kuzey Yıldızı Otomotiv", "0 (000) 000 00 11", "1000000011"),
            ("Ufuk Araç Ticaret", "0 (000) 000 00 12", "1000000012"),
            ("Deniz Feneri Motorlu Araçlar", "0 (000) 000 00 13", "1000000013"),
            ("Mavi Körfez Oto", "0 (000) 000 00 14", "1000000014"),
            ("Bozkır Ticaret", "0 (000) 000 00 15", "1000000015"),
            ("Yelken Otomotiv", "0 (000) 000 00 16", "1000000016")
        ];

        // Rıhtım 9: ATLAS → HORIZON → PIONEER (hâlâ rıhtımda, gecikmede). Rıhtım 14: POLARIS → AURORA (boşaltıyor).
        // Ödeme ile ayrılış, mühlet içinde veya aynı gecikme gününde olur; böylece ödenen tutar ayrılışta da geçerlidir.
        private List<OrnekGemi> Gemiler() =>
        [
            new("AT", "MARSA ATLAS", "AT-2601", 4200m, 9, 0, Gun(175, 8), Gun(172, 23, 40), Gun(171, 1), Gun(171, 2), null),
            new("PO", "MARSA POLARIS", "PO-2604", 5000m, 14, 1, Gun(45, 7), Gun(43, 18), Gun(43, 19), Gun(43, 20), null),
            new("HO", "MARSA HORIZON", "HO-2607", 6200m, 9, 2, Gun(20, 6), Gun(18, 22), Gun(17, 9), Gun(17, 10), null),
            new("PI", "MARSA PIONEER", "PI-2611", 5500m, 9, 0, Gun(6, 7), Gun(4, 16), null, null, Bugun(0.5)),
            new("AU", "MARSA AURORA", "AU-2612", 4800m, 14, 1, Gun(2, 9), null, null, null, null)
        ];

        // Araçlar saat 09:00'dan sonra sahaya girer, talep/ödeme/çıkış sabah 08:00-08:30 arasındadır.
        // Böylece talep ile çıkış arasında aracın gün sayısı değişmez (ardiye farkı çıkmaz).
        private List<OrnekArac> Araclar() =>
        [
            // MARSA ATLAS (175 gün önce): biri 172 gündür sahada, azami süreye 8 gün kaldı
            new("MRSAT7K2400104512", "Otomobil", "Beyaz", 1.4m, 14500m, false, "AT", 1, Gun(174, 14), AracSonu.Cikti, Gun(168, 8)),
            new("MRSAT3H2400209877", "Kamyon", "Kırmızı", 12.5m, 62000m, false, "AT", 4, Gun(174, 16), AracSonu.Cikti, Gun(150, 8)),
            new("MRSAT5L2300317764", "SUV", "Siyah", 2.3m, 23000m, true, "AT", 0, Gun(173, 10), AracSonu.Cikti, Gun(166, 8)),
            new("MRSAT9M2400428830", "Otomobil", "Gri", 1.6m, 11800m, true, "AT", 0, Gun(172, 23, 30), AracSonu.Sahada, null),

            // MARSA POLARIS (45 gün önce)
            new("MRSPO2K2400511203", "Otomobil", "Beyaz", 1.3m, 12500m, false, "PO", 0, Gun(45, 12), AracSonu.Cikti, Gun(29, 8)),
            new("MRSPO4N2400522418", "Otomobil", "Mavi", 1.5m, 13900m, false, "PO", 1, Gun(45, 13), AracSonu.Cikti, Gun(27, 8)),
            new("MRSPO6R2400533624", "SUV", "Siyah", 2.2m, 27500m, false, "PO", 2, Gun(45, 15), AracSonu.Cikti, Gun(25, 8)),
            new("MRSPO1T2400544890", "Hafif ticari", "Beyaz", 1.9m, 16800m, true, "PO", 3, Gun(44, 9), AracSonu.Cikti, Gun(22, 8)),
            new("MRSPO8V2400556071", "Kamyon", "Mavi", 11.8m, 58000m, false, "PO", 4, Gun(44, 11), AracSonu.Cikti, Gun(20, 8)),
            new("MRSPO3B2400567352", "Otomobil", "Kırmızı", 1.2m, 9800m, false, "PO", 5, Gun(44, 14), AracSonu.Cikti, Gun(15, 8)),
            new("MRSPO7D2400578419", "Minibüs", "Beyaz", 4.1m, 31000m, false, "PO", 1, Gun(44, 16), AracSonu.Cikti, Gun(12, 8)),
            new("MRSPO5F2400589725", "Otomobil", "Gri", 1.5m, 12200m, false, "PO", 0, Gun(43, 10), AracSonu.Sahada, null),
            new("MRSPO9G2400590143", "Kamyonet", "Beyaz", 3.4m, 24500m, true, "PO", 2, Gun(43, 12), AracSonu.Sahada, null),

            // MARSA HORIZON (20 gün önce); biri değeri çok düşük (hasarlı) araç: değer tavanı uygulanır
            new("MRSHO2C2400601318", "Otomobil", "Beyaz", 1.4m, 15200m, false, "HO", 0, Gun(20, 11), AracSonu.Cikti, Gun(16, 8)),
            new("MRSHO4E2400612527", "SUV", "Gri", 2.4m, 29800m, false, "HO", 1, Gun(20, 13), AracSonu.Cikti, Gun(14, 8)),
            new("MRSHO6H2400623736", "Otomobil", "Siyah", 1.6m, 17400m, true, "HO", 2, Gun(20, 15), AracSonu.Cikti, Gun(13, 8)),
            new("MRSHO8J2400634945", "Otobüs", "Beyaz", 13.4m, 85000m, false, "HO", 3, Gun(19, 9), AracSonu.Cikti, Gun(11, 8)),
            new("MRSHO1L2400645154", "Otomobil", "Kırmızı", 1.1m, 180m, true, "HO", 5, Gun(19, 14), AracSonu.Cikti, Gun(9, 8)),
            new("MRSHO3N2400656363", "Hafif ticari", "Beyaz", 1.8m, 14900m, false, "HO", 4, Gun(19, 16), AracSonu.Cikti, Gun(10, 8)),
            new("MRSHO5P2400667572", "Otomobil", "Mavi", 1.3m, 11600m, false, "HO", 1, Gun(18, 10), AracSonu.Cikti, Gun(8, 8)),
            new("MRSHO7S2400678781", "Kamyon", "Turuncu", 12.2m, 64000m, false, "HO", 4, Gun(18, 12), AracSonu.Cikti, Gun(5, 8)),
            new("MRSHO9U2400689990", "SUV", "Beyaz", 2.1m, 26500m, false, "HO", 0, Gun(18, 15), AracSonu.Cikti, Gun(3, 8)),
            new("MRSHO2W2400690209", "Otomobil", "Gri", 1.5m, 13200m, false, "HO", 3, Gun(18, 17), AracSonu.Sahada, null),

            // MARSA PIONEER (6 gün önce, rıhtımda gecikmede)
            new("MRSPI3X2400701418", "Otomobil", "Beyaz", 1.4m, 14100m, false, "PI", 2, Gun(6, 12), AracSonu.Cikti, Gun(2, 8)),
            new("MRSPI5Y2400712627", "SUV", "Siyah", 2.3m, 31200m, false, "PI", 5, Gun(6, 14), AracSonu.Cikti, Gun(1, 8)),
            new("MRSPI7Z2400723836", "Otomobil", "Kırmızı", 1.5m, 12900m, true, "PI", 0, Gun(5, 10), AracSonu.BugunTalep, Bugun(0.40)),
            new("MRSPI1A2400734045", "Kamyonet", "Beyaz", 3.2m, 22800m, false, "PI", 1, Gun(5, 13), AracSonu.BugunTalep, Bugun(0.45)),
            new("MRSPI4C2400745254", "Otomobil", "Gri", 1.6m, 15800m, false, "PI", 3, Gun(5, 15), AracSonu.DundenKalan, Gun(1, 16)),
            new("MRSPI6E2400756463", "Çekici", "Beyaz", 8.4m, 72000m, false, "PI", 4, Gun(4, 11), AracSonu.Sahada, null),

            // MARSA AURORA (2 gün önce, boşaltma sürüyor)
            new("MRSAU2G2400801672", "Otomobil", "Beyaz", 1.3m, 13400m, false, "AU", 1, Gun(2, 13), AracSonu.BugunCikti, Bugun(0.20)),
            new("MRSAU4K2400812881", "SUV", "Gri", 2.2m, 28700m, false, "AU", 0, Gun(2, 15), AracSonu.Sahada, null),
            new("MRSAU6M2400823090", "Otomobil", "Siyah", 1.5m, 16200m, true, "AU", 2, Gun(1, 10), AracSonu.Sahada, null),
            new("MRSAU8P2400834209", "Hafif ticari", "Beyaz", 1.9m, 17900m, false, "AU", 5, Gun(1, 14), AracSonu.BugunTalep, Bugun(0.50))
        ];

        private List<Olay> Olaylar(OrnekVeriServisi s)
        {
            Kullanici rihtimci = _calisanlar[KullaniciRolu.RihtimGozetmeni];
            Kullanici sahaci = _calisanlar[KullaniciRolu.SahaGozetmeni];
            Kullanici sorumlu = _calisanlar[KullaniciRolu.SahaSorumlusu];
            Kullanici maliye = _calisanlar[KullaniciRolu.Maliye];

            var olaylar = new List<Olay>();
            void Ekle(DateTime zaman, Action @is) => olaylar.Add(new Olay(zaman, olaylar.Count, @is));

            foreach (OrnekGemi g in Gemiler())
            {
                Ekle(g.Yanasma, () =>
                {
                    int rihtimId = _rihtimIdleri.TryGetValue(g.RihtimNo, out int id)
                        ? id
                        : throw new InvalidOperationException($"{g.RihtimNo} numaralı rıhtım bulunamadı.");
                    _gemiler[g.Kod] = s._gemiServisi.Kaydet(rihtimci,
                        new GemiBilgisi(g.Ad, g.SeferNo, g.BosAgirlikTon, rihtimId, _acenteler[g.AcenteSira].Id, g.Yanasma));
                });

                if (g.BosaltmaBitis is DateTime bitis)
                {
                    Ekle(bitis, () => s._gemiServisi.BosaltmaBitti(rihtimci, _gemiler[g.Kod].Id, bitis));
                }
                if (g.Odeme is DateTime odeme)
                {
                    Ekle(odeme, () => TalepVeOdeme(s, () => s._talepServisi.GemiIcinOlustur(sorumlu, _gemiler[g.Kod].Id), maliye, odeme));
                }
                if (g.Ayrilis is DateTime ayrilis)
                {
                    Ekle(ayrilis, () => s._gemiServisi.Ayrildi(rihtimci, _gemiler[g.Kod].Id, ayrilis));
                }
                if (g.BugunTalep is DateTime talepZamani)
                {
                    Ekle(talepZamani, () =>
                    {
                        s._talepServisi.GemiIcinOlustur(sorumlu, _gemiler[g.Kod].Id);
                        _talepSayisi++;
                    });
                }
            }

            foreach (OrnekArac a in Araclar())
            {
                Ekle(a.Giris, () => s._aracServisi.Kaydet(sahaci, new AracBilgisi(a.SasiNo, a.Tur, a.Renk, a.Ton, a.Deger,
                    a.Mekanizmayla ? BosaltmaYontemi.Mekanizmayla : BosaltmaYontemi.KendiMotoruyla,
                    _gemiler[a.GemiKodu].Id, _tuccarlar[a.TuccarSira].Id, a.Giris)));

                if (a.Islem is not DateTime islem)
                {
                    continue;
                }

                switch (a.Sonu)
                {
                    case AracSonu.Cikti:
                    case AracSonu.BugunCikti:
                        // Talep ve ödeme aynı anda, çıkış biraz sonra (bugünkü işlemlerde aradaki süre kısa)
                        DateTime cikis = a.Sonu == AracSonu.Cikti ? islem.AddMinutes(30) : Bugun(0.30);
                        Ekle(islem, () => TalepVeOdeme(s, () => s._talepServisi.AracIcinOlustur(sorumlu, a.SasiNo), maliye,
                            a.Sonu == AracSonu.Cikti ? islem.AddMinutes(15) : Bugun(0.25)));
                        Ekle(cikis, () => s._aracServisi.CikisYap(sahaci, a.SasiNo, cikis));
                        break;

                    case AracSonu.BugunTalep:
                    case AracSonu.DundenKalan:
                        Ekle(islem, () =>
                        {
                            s._talepServisi.AracIcinOlustur(sorumlu, a.SasiNo);
                            _talepSayisi++;
                        });
                        break;
                }
            }
            return olaylar;
        }

        // Talep çıkarılır, saat ödeme anına ilerletilir ve maliye tahsil eder
        private void TalepVeOdeme(OrnekVeriServisi s, Func<OdemeTalebi> talepCikar, Kullanici maliye, DateTime odemeZamani)
        {
            OdemeTalebi talep = talepCikar();
            _talepSayisi++;

            s._saat.Ayarla(odemeZamani);
            s._makbuzServisi.OdemeAl(maliye, talep.Id);
            _makbuzSayisi++;
        }
    }
}
#endif
