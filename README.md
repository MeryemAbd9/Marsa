# Marsa
Liman araç ücret takip sistemi — C# WinForms, DevExpress, EF Core

Fırat Üniversitesi Nesne Tabanlı Programlama dönem projesi.

📄 **Proje raporu:** [Marsa_Proje_Raporu.pdf](Marsa_Proje_Raporu.pdf)

> Programdaki bütün fiyatlar örnektir, gerçek liman verisi değildir.
> Programda ve örnek verilerde gerçek bir liman, kurum veya kişi adı kullanılmamıştır.
>
> Görseller yapay zekâ ile üretilmiştir.

## Proje Tanıtımı
Marsa, bir Ro-Ro limanında gemilerle gelen araçların ve rıhtıma yanaşan gemilerin ücretlerini takip eden bir
masaüstü uygulamasıdır. Gemilerin rıhtımda, araçların sahada kaldığı süreyi kayıt altına alır ve ücretleri
kurallara göre otomatik hesaplar:
- **Araç ücreti** (tüccar öder): boşaltma, garaj ve ardiye; araç değerine göre tavan.
- **Rıhtım ücreti** (acente öder): gemi ağırlığına göre günlük ücret; boşaltmadan sonra gecikme katları.

Hesaplanan ücret için ödeme talebi (`OT-YYYY-00001`) çıkarılır, ödeme alınınca makbuz (`MK-YYYY-00001`) kesilir ve
PDF olarak yazdırılır. Ücreti tamamen ödenmeden araç veya gemi çıkış yapamaz.

**Amaç:** limanlarda çoğu zaman elle veya dağınık tablolarla yapılan ücret hesaplarını tek bir sistemde, her
seferinde aynı kurallarla ve kimin ne yaptığı kayıt altında olacak şekilde yapmak. Fiyatlar ve kural sayıları
kodda değil, veritabanında (`Tarife` ve `Ayar` tabloları) durur.

### Kullanıcı rolleri
| Rol | Görevi |
|---|---|
| Müdür | Bütün ekranlar; kullanıcılar, tüccar başvuruları, şifre talepleri, 180 günü aşan aracı limana devretme, yapay zekâ asistanı ve rapor yorumu. |
| Rıhtım Gözetmeni | Gemi kaydı, boşaltma bitişi ve ayrılış; gemi taleplerini görür. |
| Saha Gözetmeni | Araç kaydı, düzeltme ve araç çıkışı; tüccar ekleme. |
| Saha Sorumlusu | Araç ve gemi için ödeme talebi çıkarır, gerekirse iptal eder. |
| Maliye | Ödeme alır, makbuz keser, tahsilat raporlarını görür. |
| Tüccar | Sadece kendi araçlarını, taleplerini ve makbuzlarını görür; asistana soru sorabilir. Giriş ekranından kayıt başvurusu yapar, Müdür onaylar. |

### Ana ekranlar
- **Giriş:** kullanıcı adı ve şifre; tüccar kaydı ve "Şifremi unuttum".
- **Ana sayfa:** role göre özet kartları, liman durumu (radar) ve son işlemler.
- **Gemiler:** rıhtım doluluğu, gemi listesi, gemi adımları ve anlık rıhtım ücreti.
- **İşlemler:** araç listesi, şasi numarasıyla arama (tam veya son 6 hane), araç ücreti, çıkış ve limana devir.
- **Ücretler:** ödeme talepleri (ödeme al, iptal et) ve makbuzlar (önizle / yazdır).
- **Raporlar:** tarih aralığına göre tahsilat özeti, günlük grafik, PDF rapor ve "YZ ile yorumla".
- **Ayarlar** (Müdür): kullanıcılar, tüccarlar, acenteler ve tarifeler.
- **Yardım:** role göre ekran rehberi ve sık sorulan sorular.
- **Marsa Asistan:** sağ alttaki robot düğmesiyle açılan yapay zekâ sohbet paneli (Tüccar ve Müdür).

## Kullanılan Teknolojiler
| Teknoloji | Kullanım amacı |
|---|---|
| C# ve .NET 10 | Uygulamanın dili ve çatısı |
| Windows Forms | Masaüstü arayüz |
| DevExpress 26.2 (WinForms) | GridControl (listeler), ChartControl (tahsilat grafiği), XtraReports (makbuz ve rapor PDF'i) |
| Entity Framework Core 10 | Veritabanı erişimi; Code First ve migration ile tabloların oluşturulması |
| SQL Server LocalDB | Uygulamanın veritabanı (`MarsaDb`) |
| xUnit | Birim testleri (iş kuralları, sahte depolarla, veritabanı olmadan) |
| Inno Setup 6 | Kurulum dosyası (setup .exe) |
| PBKDF2-SHA256 | Şifrelerin tuzlu (salt) ve 100.000 tekrarla özetlenerek saklanması |
| Ollama (qwen2.5:3b) | Bilgisayarda yerel çalışan yapay zekâ; asistanın varsayılan motoru |
| Google Gemini API | İsteğe bağlı bulut yapay zekâ (`MARSA_YZ_ANAHTARI` tanımlıysa); HttpClient ile REST |

Katmanlar: `Marsa.Arayuz` (ekranlar) → `Marsa.IsMantigi` (servisler, ücret hesaplayıcıları, yetki) →
`Marsa.VeriErisim` (EF Core, varlıklar, depolar). `Marsa.Testler` iş mantığını test eder.

## Kurulum (setup ile)
1. `Marsa_Kurulum_<sürüm>.exe` dosyasını çalıştırın (GitHub "Releases" sayfasından veya USB'den).
2. Windows "Bilgisayarınız korundu" uyarısı gösterirse: **Ek bilgi → Yine de çalıştır**.
   Setup imzasız olduğu için bu uyarı normaldir.
3. Setup yönetici izni ister. Bilgisayarda SQL Server LocalDB yoksa onu da kendisi kurar.
   .NET kurmak gerekmez; uygulama kendi .NET'ini taşır.
4. Marsa ilk açılışta veritabanını kendisi oluşturur (bir dakika kadar sürebilir).
5. İlk açılışta **İlk kurulum** penceresi çıkar: müdür hesabının şifresini belirleyin.
   Kullanıcı adı `mudur`'dur. Diğer kullanıcılar müdür hesabıyla eklenir.

Gereksinim: 64 bit Windows 10 veya 11.
Veritabanı (`MarsaDb`) her Windows kullanıcısının kendi LocalDB'sinde durur.
Marsa kaldırılınca veritabanı silinmez.

## Kaynaktan Çalıştırma
Gerekenler: Visual Studio 2026 (".NET masaüstü geliştirme" iş yükü), .NET 10 SDK, SQL Server LocalDB
(Visual Studio ile birlikte gelir), DevExpress 26.2 WinForms.

1. Depoyu klonlayın:
   ```
   git clone https://github.com/MeryemAbd9/Marsa.git
   ```
2. Visual Studio 2026'da `Marsa.slnx` çözümünü açın.
3. Çözüm Gezgini'nde `Marsa.Arayuz` projesine sağ tıklayıp **Başlangıç Projesi Olarak Ayarla**'yı seçin.
4. Ortam değişkenlerini tanımlayın (hepsi **isteğe bağlıdır**). Komut İstemi'nde (`cmd`):
   ```
   :: Veritabanı bağlantısı. Tanımlanmazsa aşağıdaki LocalDB varsayılanı kullanılır.
   setx MARSA_BAGLANTI "Server=(localdb)\MSSQLLocalDB;Database=MarsaDb;Trusted_Connection=True;TrustServerCertificate=True"

   :: İlk müdür şifresi. Tanımlanmazsa ilk açılışta şifre iki kez sorulur.
   setx MARSA_ILK_SIFRE "<kendi şifreniz>"

   :: Google Gemini anahtarı. Tanımlanmazsa bu bilgisayardaki Ollama kullanılır.
   setx MARSA_YZ_ANAHTARI "<kendi anahtarınız>"
   ```
   `setx` yeni açılan pencereleri etkiler; tanımladıktan sonra Visual Studio'yu kapatıp yeniden açın.
   Şifre ve anahtar kodda veya depoda tutulmaz; bu değerleri GitHub'a yüklemeyin.
5. Yapay zekâ asistanı için (Gemini anahtarı yoksa) Ollama'yı kurun (https://ollama.com/download) ve modeli indirin:
   ```
   ollama pull qwen2.5:3b
   ```
6. **F5** ile çalıştırın. Program ilk açılışta veritabanını ve tabloları migration ile kendisi oluşturur;
   ardından `mudur` kullanıcısıyla giriş yapın.

Testler:
```
dotnet test Marsa.slnx
```

Debug derlemesinde Ayarlar ekranında sunum için **"Örnek verileri yükle"** düğmesi vardır (Release/setup
sürümünde yoktur). Asıl veritabanına değil, ayrı bir sunum veritabanına yükleyin (`MARSA_BAGLANTI` içinde
`Database=MarsaSunumDb`).

## Yapay Zekâ Asistanı
Tüccar ve müdür, sağ alttaki robot düğmesiyle asistana soru sorabilir; müdür ayrıca Raporlar ekranında
"YZ ile yorumla" düğmesini kullanabilir. Asistan sadece okur, hiçbir işlem yapmaz.
- **Sayıları program hesaplar.** Hazır sorularda (örn. "Borcum ne kadar?", "Dikkat gerektirenler") liste, tutarlar
  ve toplam doğrudan programdan gelir; yapay zekâ altına sadece 1-2 cümlelik kısa bir yorum yazar.
- Yapay zekâ programın hesabında olmayan bir tutar yazarsa cevabın altında uyarı çıkar.
- Tüccar sadece kendi araçlarını görür; başka tüccarın verisi yapay zekâya gönderilmez.
- `MARSA_YZ_ANAHTARI` tanımlıysa **Google Gemini** kullanılır (anahtar: https://aistudio.google.com).
  Bu durumda sorunun gerektirdiği bilgiler (şasi numaraları, tutarlar, müdür sorularında tüccar adları) Google'a gönderilir.
- Tanımlı değilse bu bilgisayardaki **Ollama** kullanılır; veriler bilgisayardan çıkmaz.
- İsteğe bağlı `MARSA_YZ_MODEL` ortam değişkeni model adını değiştirir.
- İkisi de yoksa asistan anlaşılır bir mesaj gösterir; programın geri kalanı etkilenmez.
- Sohbet geçmişi sadece bellekte tutulur, programdan çıkınca silinir.

## Geliştirmede Yapay Zekâ Kullanımı
- **Anthropic Claude ve Claude Code:** gereksinimlerin ve kuralların planlanması, kodun yazılması ve incelenmesi,
  birim testlerinin hazırlanması ve proje raporunun taslağının yazılmasında yapay zekâ asistanı olarak kullanıldı.
  Ücret kuralları ve iş akışı öğrenci tarafından belirlendi; önerilen her karar onaylanmadan uygulanmadı.
- **Google Gemini:** ana sayfa tasarımı için görsel taslak (renk ve yerleşim fikri) hazırlamada kullanıldı.
- Programdaki görseller (giriş arka planı, banner, gemi ve fener çizimleri) yapay zekâ ile üretildi.

## Setup Dosyası Üretme
Bir kere hazırlanır:
1. **Inno Setup 6**'yı kurun (https://jrsoftware.org/isdl.php).
2. **SqlLocalDB.msi** dosyasını indirin ve `kurulum\SqlLocalDB.msi` olarak koyun:
   Microsoft'un SQL Server Express kurulum programını çalıştırın → **Medya İndir (Download Media)** → **LocalDB**.
   Bu dosya Microsoft'a aittir ve depoya konmaz (`.gitignore`).

Sonra depo klasöründe:
```
powershell -ExecutionPolicy Bypass -File kurulum\yayinla.ps1
```
Betik testleri çalıştırır, uygulamayı yayınlar ve `kurulum\cikti\Marsa_Kurulum_<sürüm>.exe` dosyasını üretir.
Setup dosyası büyük olduğu için depoya değil, GitHub "Releases"e konur.
Sürüm numarası `Marsa.Arayuz\Marsa.Arayuz.csproj` içindeki `<Version>` alanıdır.

**DevExpress lisansı:** Deneme sürümüyle derlenen uygulama başka bilgisayarlara dağıtılamaz
("Redistribution prohibited"). Setup, ders hocasının onayı veya geçerli bir lisans olmadan dağıtılmamalıdır.
