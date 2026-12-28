# Marsa
Liman araç ücret takip sistemi — C# WinForms, DevExpress, EF Core

Fırat Üniversitesi Nesne Tabanlı Programlama dönem projesi. Ro-Ro gemileriyle gelen araçların boşaltma, garaj ve
ardiye ücretlerini, gemilerin rıhtım ücretini, ödeme taleplerini ve makbuzları yönetir.

> Programdaki bütün fiyatlar örnektir, gerçek liman verisi değildir.
>
> Görseller yapay zekâ ile üretilmiştir.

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

## Geliştirme
- Visual Studio, .NET 10 SDK, SQL Server LocalDB, DevExpress 26.2.
- Bağlantı: `MARSA_BAGLANTI` ortam değişkeni varsa o kullanılır; yoksa bu bilgisayardaki
  `(localdb)\MSSQLLocalDB` üzerinde `MarsaDb` (şifresiz, Windows hesabıyla).
- İsteğe bağlı: `MARSA_ILK_SIFRE` ortam değişkeni tanımlıysa ilk müdür hesabı sessizce bu şifreyle oluşturulur;
  tanımlı değilse ilk açılışta şifre sorulur.
- Testler: `dotnet test Marsa.slnx`

## Yapay zekâ asistanı
Tüccar ve müdür, sağ alttaki robot düğmesiyle asistana soru sorabilir; müdür ayrıca Raporlar ekranında
"YZ ile yorumla" düğmesini kullanabilir. Asistan sadece okur. Bütün tutarları program hesaplar,
yapay zekâ yalnızca açıklar.
- `MARSA_YZ_ANAHTARI` ortam değişkeni tanımlıysa **Google Gemini** kullanılır (anahtar: https://aistudio.google.com).
  Bu durumda sorulan bilgiler (şasi numaraları, tutarlar, müdür sorularında tüccar adları) Google'a gönderilir.
- Tanımlı değilse bu bilgisayardaki **Ollama** kullanılır: https://ollama.com/download adresinden kurup
  `ollama pull qwen2.5:3b` komutunu çalıştırın. Veriler bilgisayardan çıkmaz.
- İsteğe bağlı `MARSA_YZ_MODEL` ortam değişkeni model adını değiştirir.
- İkisi de yoksa asistan anlaşılır bir mesaj gösterir; programın geri kalanı etkilenmez.

## Setup dosyası üretme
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
