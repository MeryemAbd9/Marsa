# Marsa — Proje Bağlamı (yapay zeka asistanları için)

Bu dosya, bu depoda çalışan her yapay zeka asistanının projeyi ve alınan kararları anlaması içindir. Kod yazmadan önce tamamını oku ve buradaki kurallara uy.

## 1. Proje nedir?
- **Ad:** Marsa (Arapça: مرسى) — Liman Araç Ücret Takip Sistemi.
- **Ders:** Nesne Tabanlı Programlama dönem projesi (Fırat Üniversitesi). Bireysel proje.
- **Konu:** Bir limanda Ro-Ro gemileriyle gelen araçların ücretlerini (boşaltma, garaj, ardiye) ve gemilerin rıhtım ücretini hesaplayan, ödeme talebi ve makbuz süreçlerini yöneten masaüstü uygulaması.
- **Teslim tarihi:** 30 Aralık 2026.
- **Öğrenci:** Meryem. C# öğreniyor. Kod yazarken onu da düşün: sade, okunur, açıklamalı.

## 2. Ders kuralları (föyden)
- C#, Visual Studio, **Windows Forms** masaüstü uygulaması. Mobil yok.
- Arayüzde **DevExpress zorunlu** (föy: "Standart Windows Forms kontrolleri tek başına yeterli sayılmaz"). Deneme sürümünün lisans maddesi 1.4 konusu hocaya soruldu; cevap bekleniyor. Şimdilik ekranlar standart WinForms + görsellerle yapılıyor; DevExpress (GridControl, raporlar) sonradan az sayıda yere eklenecek. DevExpress SADECE `Marsa.Arayuz` katmanında olabilir.
- Veritabanı: **SQL Server LocalDB** (Access yasak).
- OOP: sınıflar, kapsülleme, kalıtım, arayüz (interface), çok biçimlilik, generic, try/catch. Katmanlı mimari.
- GitHub: düzenli commit + README. **Bağlantı cümlesi, şifre, API anahtarı GitHub'a yüklenmez.**
- Yapay zeka özelliği zorunlu (+10). Yapay zeka kullanımı raporda belirtilecek.

## 3. Mimari (katmanlar) — ÇOK ÖNEMLİ
```
Marsa.Arayuz      → ekranlar (WinForms). SADECE Marsa.IsMantigi'ye referans verir.
Marsa.IsMantigi   → iş mantığı: hesaplayıcılar, servisler, güvenlik. Marsa.VeriErisim'e referans verir.
Marsa.VeriErisim  → EF Core, DbContext, varlıklar, enumlar, depolar (repository).
Marsa.Testler     → xUnit testleri. Marsa.IsMantigi'ye referans verir.
```
- Arayüz veritabanına **doğrudan erişmez**. Tüm servisleri `Marsa.IsMantigi/ServisKurulumu` hazırlar; ekranlar servisleri buradan alır.
- `Marsa.Arayuz` projesine `Marsa.VeriErisim` referansı **eklenmez**.
- Hedef çatı: **.NET 10**. EF Core paketleri **10.0.16** (11.x kullanma, .NET 10 ile uyumsuz).

## 4. Adlandırma ve kod stili
- Tüm sınıf, metot, değişken adları **Türkçe**, ama Türkçe özel karakter YOK (ı ş ğ ü ö ç kullanma): `Gemi`, `Arac`, `SasiNo`, `TuccarId`, `OdemeTalebi`.
- Kullanıcıya görünen metinler (mesajlar, etiketler) Türkçe ve Türkçe karakterli olabilir: "Şifre", "Giriş yap".
- File-scoped namespace (`namespace Marsa.IsMantigi.Servisler;`).
- Her public sınıfın üstünde kısa Türkçe `/// <summary>`.
- Para ve ağırlık için **decimal** (double değil).
- Enum değerleri **1'den** başlar (0 = "seçilmemiş").
- Hata durumlarında anlaşılır Türkçe mesajla `ArgumentException` / `InvalidOperationException` / `UnauthorizedAccessException` fırlat.
- Commit mesajları Türkçe, özel karaktersiz: `Giris ekrani eklendi`.

## 5. Veritabanı ve güvenlik
- Bağlantı cümlesi Windows ortam değişkeninden okunur: **`MARSA_BAGLANTI`** (kodda ve depoda yazılmaz). Veritabanı adı: `MarsaDb` (LocalDB).
  - **İstisna (öğrenci kararı):** ortam değişkeni yoksa `Marsa.VeriErisim/Baglanti.cs`'deki şifresiz LocalDB varsayılanı kullanılır (`(localdb)\MSSQLLocalDB`, Windows hesabıyla). İçine şifre, kullanıcı adı veya sunucu adresi KONMAZ.
  - Uygulama açılışta `ServisKurulumu.VeritabaniniHazirla()` ile migration'ları kendisi uygular (veritabanı yoksa oluşturur).
- Migration için `MarsaDbContextFactory` (IDesignTimeDbContextFactory) kullanılır.
- Tüm ilişkilerde silme davranışı **Restrict** (finansal kayıt silinmez; pasif yapılır veya iptal edilir).
  - **İstisna (öğrenci kararı):** Ayarlar'da Tüccar ve Acente "Sil" ile gerçekten silinebilir; sadece Müdür (`YetkiKontrolu.TanimSilebilir`), "Emin misiniz?" onayıyla. Acentenin gemisi (veya talebi), tüccarın aracı, kullanıcı hesabı veya ödeme talebi varsa silinmez; kontrol `TanimServisi` içinde, `Repository<T>.Sil` ile. Başka hiçbir kayıt silinmez.
- Benzersiz alanlar: `Arac.SasiNo`, `Kullanici.KullaniciAdi`, `Ayar.Anahtar`, `Rihtim.Numara`, `OdemeTalebi.TalepNo`, `Makbuz.MakbuzNo`.
- decimal hassasiyeti (18,4).
- Şifreler PBKDF2-SHA256 + tuz (salt), 100.000 tekrar ile hash'lenir (`SifreHasher`). Şifre asla düz saklanmaz.
- İlk müdür hesabı: kullanıcı adı **`mudur`**. İlk şifre kodda yazılmaz. Hiç kullanıcı yoksa ilk açılışta `IlkKurulumFormu` şifreyi iki kez sorar; geliştirmede `MARSA_ILK_SIFRE` ortam değişkeni de kullanılabilir.
- **Hesaplar (öğrenci kararları):** `Kullanici.Durum` (`HesapDurumu`: Aktif, Pasif, OnayBekliyor, Reddedildi); sadece Aktif giriş yapar, hesap silinmez.
  - Giriş ekranında "Kayıt ol" SADECE tüccar içindir (`KayitServisi`); hesap OnayBekliyor açılır, müdür Ayarlar > Kullanıcılar'da onaylar/reddeder. Çalışanları sadece müdür ekler.
  - `Tuccar.VergiKimlikNo` ("Vergi / Kimlik No"): sadece rakam, 5-20 hane, doluysa benzersiz; araç formunda isteğe bağlı, kayıtta zorunlu. Aynı numarayla kayıt mevcut tüccara bağlanır. Bir tüccarın birden fazla hesabı olabilir.
  - Müdür kullanıcının gerçek şifresini hiç bilmez: yeni kullanıcı, "Şifre sıfırla" ve "Şifremi unuttum" talebinde program geçici şifre üretir (`GeciciSifre`), bir kez gösterir; `SifreDegistirmeli` olan kullanıcı programa girmeden yeni şifresini iki kez yazar.
  - "Şifremi unuttum": kullanıcı adı + Vergi / Kimlik No; bilgi doğru da yanlış da olsa aynı mesaj. Kullanıcı başına tek açık talep (`SifreTalebiZamani`). Zil: onay bekleyen başvuru + şifre talebi sayısı (müdür).
- Setup: `kurulum/` (Inno Setup, self-contained x64, içinde `SqlLocalDB.msi`). `kurulum/yayinla.ps1` üretir. `SqlLocalDB.msi` ve `kurulum/cikti/` depoya konmaz. DevExpress deneme lisansı dağıtımı yasaklar; hocanın cevabı gelmeden setup dağıtılmaz.
- Fiyatlar ve kural sayıları KODDA DEĞİL, veritabanında: `Tarife` (fiyatlar) ve `Ayar` (kural sayıları). Ayar anahtarları `Sabitler/AyarAnahtarlari` sabitlerinden kullanılır.
- **Tüm fiyatlar örnektir (gerçek değil).** Gerçek liman verisi depoya konmaz.
- **Saat (öğrenci kararı):** servisler `DateTime.Now` yerine `ISaat` kullanır (`Saat.cs`). `ServisKurulumu` tek bir `ProgramSaati` oluşturur; program çalışırken her zaman gerçek saattir. Saati SADECE Debug'daki örnek veri yükleyici geçici olarak ayarlayabilir (`internal`, `#if DEBUG`) ve iş bitince hata olsa bile (`finally`) gerçek saate döndürür.
- **Sunum örnek verisi (öğrenci kararı):** Ayarlar ekranında "Örnek verileri yükle" düğmesi (Müdür) ve `OrnekVeriServisi` SADECE Debug derlemesindedir (`#if DEBUG`); Release/setup'ta yoktur. Tarife, ayar, rıhtım ve müdür dışında kayıt varsa çalışmaz. Kayıtlar normal servislerle ve doğru rolün kullanıcısıyla eklenir (SQL yok). Bütün adlar hayalidir. Açılan hesapların geçici şifreleri bir kez gösterilir. Sunum için ayrı veritabanı kullanılır (`MarsaSunumDb`, öğrenci `MARSA_BAGLANTI`'yı kendisi değiştirir); asıl veritabanına yüklenmez.

## 6. İş kuralları (ücret hesabı)
**Gün sayımı:** gün parçası tam gün sayılır (`GunHesabi.TamGunSayisi`, Math.Ceiling).

**Araç ücreti (tüccar öder, sadece USD):**
- Boşaltma: kendi motoruyla inerse 0; mekanizmayla (arızalı) inerse ağırlık sınıfına göre tek seferlik ücret.
- Garaj: ağırlık sınıfına göre tek seferlik (her araç öder).
- Ardiye: araç 10 gün içinde çıkarsa yok. 10 günü geçerse muafiyet 5 güne düşer ve **6. günden** itibaren her gün için gün aralığına göre ücret alınır (ardiye tarifesi 1. günden başlar).
- Ağırlık aralığı: `MinAgirlikTon < ağırlık <= MaxAgirlikTon` (Max null = "ve üzeri").
- Tavan: toplam, araç değerinin (gümrük onaylı fatura) yarısını geçemez. Geçerse `TavanIndirimi` kalemi (eksi tutar) eklenir.
- 180 günü geçen araç limana devredilir.
- Tam ödeme yapılmadan araç çıkamaz.
- Örnek (doğrulandı): 1,5 ton, mekanizmayla, 15 gün = 75 + 42,7 + 10×2,76 = **145,3 USD**.

**Rıhtım ücreti (acente öder):**
- Günlük ücret = boş ağırlık × 0,06 USD. Boşaltma günleri (yanaşma → boşaltma bitişi) normal ücret.
- Boşaltma bitişinden sonra 3 saat mühlet. Mühlet geçilirse gecikme günleri: 5 güne kadar ×2, 5 günü geçerse TÜM gecikme günleri ×3.
- Örnek (doğrulandı): 5000 ton, 23 gün boşaltma = 6900; gecikme 2 gün = 8100; 5 gün = 9900; 6 gün = 12300; 7 gün = 13200.

**Ödeme talebi / makbuz:**
- Talep no: `OT-YYYY-00001`, makbuz no: `MK-YYYY-00001`.
- Araç talebi sadece çıkarıldığı gün geçerlidir; ertesi gün iptal edilip yenisi çıkarılır.
- Talep iptal edilir, silinmez.

**Roller:** RihtimGozetmeni, SahaGozetmeni, SahaSorumlusu (ödeme talebi çıkarır), Maliye (tahsil eder, makbuz keser), Mudur (tarifeler, ayarlar, kullanıcılar), Tuccar (sadece kendi araçları ve talepleri, salt okunur). Rıhtımlar: 9 ve 14. Bir rıhtımda aynı anda tek gemi.

## 7. Arayüz kararları
- Arayüz dili **Türkçe**. Arapça (sağdan sola) sonra eklenebilir.
- Giriş ekranı: tam ekran (Maximized), arka plan `Gorseller/giris_arkaplan.png`, oranı bozulmadan ekranı kaplayacak şekilde çizilir (sol sabit). Sağda ortada beyaz, köşeleri yuvarlak giriş kartı: Marsa logosu, "Giriş yap", kullanıcı adı, şifre (göster/gizle), "Beni hatırla", "Şifremi unuttum", "Sisteme giriş" düğmesi (düz koyu turkuaz), altta "Teknik destek | Bilgi işlem birimi".
- Ana ekran (Dashboard): koyu lacivert tema. Sağda/solda sabit yan menü (Ana sayfa, Gemiler, İşlemler, Ücretler, Raporlar, Ayarlar, Yardım), üstte tarih + kullanıcı + bildirim, karşılama banner'ı (`banner_cizim.png`), arama çubuğu, 4 istatistik kartı (tek `UserControl`), "Liman detayları" kartı (`liman_gemi.png`), radar kartı (kodla çizilir, döner), "Son işlemler" tablosu. Sayılar veritabanından gelir (sabit sayı yazılmaz).
- **Tema (öğrenci kararı, `Referans/ana_ekran.jpg`):** koyu, sade lacivert. Büyük parlak dolgu ve degrade YOK. Renkler sadece `Tema`'dan; turkuaz (`Tema.Vurgu`) az kullanılır: seçili menü/sekme (`SeciliZemin` + ince turkuaz çizgi/kenar), ikonlar, ince çizgiler. Ana düğme düz `VurguKoyu`, ikincil `IcZemin`, tehlikeli işlem `TehlikeZemini`; düğmenin ince kenarı `Tema.DugmeKenari`'ndan gelir. PDF belgeleri (beyaz kâğıt) bu temadan etkilenmez. Zeminlerin koyuluğu tek sayıyla ayarlanır: `Tema.Koyuluk` (şu an 0,28; sunum dizüstünde yapılacağı için referanstan koyu). Vurgu, durum ve yazı renkleri bu ayardan etkilenmez.
- Görseller `Marsa.Arayuz/Gorseller` klasöründe, "Çıkış Dizinine Kopyala = Daha yeniyse kopyala".
- Yuvarlak köşeli panel/düğme için harici kütüphane (Guna vb.) KULLANILMAZ; `Panel`/`Button`'dan kalıtım alan kendi sınıflarımız yazılır.
- Gemi animasyonu zorunlu özellik (Timer ile).

## 7a. Yapay zekâ asistanı (öğrenci kararları)
- Sağ altta yuvarlak robot düğmesi → sohbet paneli. Düğme sayfaların altındaki kendi boş şeridinde durur (sayfalar o şeridin üstünde biter), hiçbir düğmeyi veya tablo satırını kapatmaz. Sadece **Tüccar ve Müdür** (`YetkiKontrolu.AsistaniKullanabilir`). Panelde kullanılan yapay zekâ küçük yazıyla görünür.
- Asistan **sadece okur**, işlem yapmaz. Veri mevcut servislerden, rolün yetkisiyle alınır (`AsistanServisi`). Tüccar sadece kendi araçlarını görür.
- **Sayıları program hesaplar**, yapay zekâ sadece açıklar. Tüccar senaryoları (bugün, yarın, +3, +7 gün) `OdemeTalebiServisi.AracBorcuHesapla` ile hesaplanır.
- **Hazır sorular (öğrenci kararı):** liste, tutarlar ve toplam doğrudan programdan gelir (`AsistanIstegi.ProgramMetni`, sadece sahadaki araçlar) ve balonda önce gösterilir; yapay zekâ altına 1-2 cümlelik kısa yorum yazar. Yapay zekâya soru ve sayı gitmez, sadece programın sayısız notları gider (küçük model adetleri tutar sanıyordu).
- **Serbest sorular:** yapay zekâya sadece sorunun gerektirdiği veri gider (çıkan araçlar, senaryolar, ücret kuralları sadece sorulursa). Tutar soruluyorsa programın listesi de gösterilir. Yapay zekâ programın hesabında olmayan bir tutar yazarsa altında uyarı çıkar (`AsistanServisi.TutarUyarisi`).
- **Hız:** cevap akış olarak gelir (Ollama `stream`, Gemini `streamGenerateContent?alt=sse`); Ollama'da `num_predict` sınırı ve `keep_alive` 30 dakika. Tüccar veya Müdür girince arka planda ısınma isteği gider (`IsitAsync`, program beklemez).
- Müdür hazır soruları: "Dikkat gerektirenler" (azami süreye `AsistanUyariGunu` = 15 gün veya daha az kalan araçlar, gecikmedeki gemiler ve günlük artış, dünden kalan talepler) ve "Ödenmemiş talebi olan tüccarlar". Raporlar'da "YZ ile yorumla" sadece Müdür; hazır sorular gibi çalışır: özeti (toplam, paylar, günlük ortalama, en yüksek gün, önceki dönemle fark) program hesaplar ve önce gösterir, yapay zekâya sadece sayısız notlar gider, tutar/yüzde yazarsa uyarı çıkar (`RaporYorumu`).
- Servis: `IYapayZekaIstemcisi` → `MARSA_YZ_ANAHTARI` varsa `GeminiIstemcisi` (REST, anahtar başlıkta), yoksa `OllamaIstemcisi` (localhost:11434, qwen2.5:3b). İsteğe bağlı `MARSA_YZ_MODEL`. Yeni NuGet paketi yok. Anahtar kodda/GitHub'da asla olmaz; hiçbir mesajda görünmez.
- Sohbet geçmişi sadece bellekte, çıkışta silinir. Google'a giden veri (şasi no, tutarlar, tüccar adları) raporda belirtilecek.

## 8. Durum
Bitti: varlıklar, enumlar, DbContext, migration'lar, başlangıç verisi, hesaplayıcılar (rıhtım, araç), testler (21 test geçiyor), repository'ler, servisler (Ayar, Ucret, Giris, Kullanici, OdemeTalebi, Makbuz, Arac, Gemi, Tanim), `ServisKurulumu`, Arayuz projesi ve tam ekran giriş arka planı.
Sonra eklenenler: giriş, ana ekran, gemi/araç/talep/makbuz ekranları, raporlar, yapay zekâ asistanı, setup, Ayarlar ekranı (kullanıcılar, tüccarlar, acenteler, tarifeler), tüccar kaydı ve şifre talepleri, Yardım ekranı (role göre ekran rehberi ve sık sorulan sorular; kural sayıları ayarlardan, `YardimServisi`).
Sıradaki: README ve rapor.

## 9. Öğrenciyle çalışma şekli
- Açıklamaları **Arapça veya Türkçe** yap. **İngilizce yazma.**
- Arapça ile Türkçeyi aynı satırda karıştırma: Türkçe adlar ayrı satırda/kod bloğunda, Arapça açıklama altında.
- Küçük adımlarla ilerle; önce fikri anlat, sonra kodu ver, her dosya için tek cümleyle "neden yazdık" açıkla.
- Bir karar gerekiyorsa (tasarım, kural) **önce öğrenciye sor**, kendi kafana göre ekleme.
- Her adımdan sonra: derle (Ctrl+Shift+B) → hata yoksa commit.

## 10. Sonra yapılacak
- **Gemi gecikmesi ödeme yapılmadığı için büyümemeli.** Ödeme aynı gün zorunludur; ödenmezse hukuki süreç başlar. Teslimden sonra liman işleyişine göre değiştirilecek. (Şu an rıhtım ücreti, ödeme yapılmadıkça gecikme günleriyle artmaya devam ediyor.)
- **Pencere sadece belirli boyutlarda küçültülebiliyor.** Gerçek kullanımdan önce düzeltilecek.
- **Yapay zekâ anahtarı Ayarlar ekranından girilebilsin**, böylece ek program kurmak gerekmesin (şu an sadece `MARSA_YZ_ANAHTARI` ortam değişkeni; yoksa Ollama gerekiyor).
- **Müdürün kendi şifresini değiştirebileceği ekran.** Şu an müdür kendi şifresini sıfırlayamıyor ve programda kendi şifresini değiştireceği bir ekran yok.
