using System.Net;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;

namespace Marsa.IsMantigi.YapayZeka;

/// <summary>
/// Google Gemini REST API ile konuşan istemci (internet gerekir).
/// Anahtar MARSA_YZ_ANAHTARI ortam değişkeninden gelir; kodda ve depoda yazılmaz.
/// Anahtar adres satırına değil "x-goog-api-key" başlığına konur; hiçbir hata mesajında görünmez.
/// </summary>
public class GeminiIstemcisi : IYapayZekaIstemcisi
{
    /// <summary>Model verilmezse kullanılan model (MARSA_YZ_MODEL ortam değişkeniyle değiştirilebilir).</summary>
    public const string VarsayilanModel = "gemini-flash-latest";

    private const string TemelAdres = "https://generativelanguage.googleapis.com/v1beta/";

    private readonly HttpClient _istemci;
    private readonly string _anahtar;

    public string Model { get; }

    public string Ad => $"Google Gemini ({Model})";

    /// <param name="anahtar">Gemini API anahtarı.</param>
    /// <param name="model">Boşsa VarsayilanModel.</param>
    /// <param name="isleyici">Testlerde sahte HTTP işleyicisi; normalde null.</param>
    public GeminiIstemcisi(string anahtar, string? model = null, HttpMessageHandler? isleyici = null)
    {
        if (string.IsNullOrWhiteSpace(anahtar))
        {
            throw new ArgumentException("Gemini API anahtarı boş olamaz.");
        }

        _anahtar = anahtar.Trim();
        Model = string.IsNullOrWhiteSpace(model) ? VarsayilanModel : model.Trim();

        _istemci = isleyici == null ? new HttpClient() : new HttpClient(isleyici);
        _istemci.BaseAddress = new Uri(TemelAdres);
        _istemci.Timeout = TimeSpan.FromSeconds(60);
        _istemci.DefaultRequestHeaders.Add("x-goog-api-key", _anahtar);
    }

    public async Task<string> CevapAlAsync(string sistemTalimati, IReadOnlyList<SohbetMesaji> mesajlar,
        CancellationToken iptal = default)
    {
        using HttpResponseMessage yanit = await GonderAsync($"models/{Model}:generateContent",
            Govde(sistemTalimati, mesajlar), false, iptal);
        string yanitMetni = await yanit.Content.ReadAsStringAsync(iptal);
        return CevabiCoz(yanitMetni);
    }

    /// <summary>
    /// Cevabı akış olarak alır (streamGenerateContent, "data: {...}" satırları).
    /// Gemini'de uzunluk talimatla kısa tutulur; enFazlaParca sınırı burada kullanılmaz, çünkü
    /// bazı modellerde "düşünme" de bu sınırdan yer ve cevap yarıda kesilebilir.
    /// </summary>
    public async IAsyncEnumerable<string> AkisAlAsync(string sistemTalimati, IReadOnlyList<SohbetMesaji> mesajlar,
        int enFazlaParca, [EnumeratorCancellation] CancellationToken iptal = default)
    {
        using HttpResponseMessage yanit = await GonderAsync($"models/{Model}:streamGenerateContent?alt=sse",
            Govde(sistemTalimati, mesajlar), true, iptal);
        await using Stream akis = await yanit.Content.ReadAsStreamAsync(iptal);
        using var okuyucu = new StreamReader(akis, Encoding.UTF8);

        bool yaziGeldi = false;
        while (await okuyucu.ReadLineAsync(iptal) is string satir)
        {
            if (!satir.StartsWith("data:", StringComparison.Ordinal))
            {
                continue;
            }
            string parca = AkisSatiriniCoz(satir["data:".Length..].Trim());
            if (parca.Length > 0)
            {
                yaziGeldi = true;
                yield return parca;
            }
        }

        if (!yaziGeldi)
        {
            throw new YapayZekaHatasi("Gemini boş bir cevap döndürdü. Soruyu farklı yazıp tekrar deneyin.");
        }
    }

    /// <summary>Gemini uzak bir servistir; önceden yüklenecek model yoktur.</summary>
    public Task IsitAsync(CancellationToken iptal = default) => Task.CompletedTask;

    // Gemini'de asistanın rolü "model" adıyla gönderilir
    private static object Govde(string sistemTalimati, IReadOnlyList<SohbetMesaji> mesajlar) => new
    {
        systemInstruction = new { parts = new[] { new { text = sistemTalimati } } },
        contents = mesajlar.Select(m => new
        {
            role = m.KullaniciMi ? "user" : "model",
            parts = new[] { new { text = m.Metin } }
        }),
        // Düşük sıcaklık: cevaplar daha tutarlı, uydurma daha az
        generationConfig = new { temperature = 0.2 }
    };

    // İsteği gönderir; bağlantı ve HTTP hatalarını anlaşılır Türkçe mesaja çevirir (anahtar hiçbir mesajda görünmez)
    private async Task<HttpResponseMessage> GonderAsync(string adres, object govde, bool akis, CancellationToken iptal)
    {
        using var istek = new HttpRequestMessage(HttpMethod.Post, adres)
        {
            Content = new StringContent(JsonSerializer.Serialize(govde), Encoding.UTF8, "application/json")
        };

        HttpResponseMessage yanit;
        try
        {
            yanit = await _istemci.SendAsync(istek,
                akis ? HttpCompletionOption.ResponseHeadersRead : HttpCompletionOption.ResponseContentRead, iptal);
        }
        catch (HttpRequestException)
        {
            throw new YapayZekaHatasi("İnternet bağlantısı yok veya Gemini servisine ulaşılamıyor.");
        }
        catch (TaskCanceledException) when (!iptal.IsCancellationRequested)
        {
            throw new YapayZekaHatasi("Gemini zamanında cevap vermedi (zaman aşımı). Tekrar deneyin.");
        }

        if (!yanit.IsSuccessStatusCode)
        {
            string hataMetni = await yanit.Content.ReadAsStringAsync(iptal);
            HttpStatusCode kod = yanit.StatusCode;
            yanit.Dispose();
            throw new YapayZekaHatasi(AnahtariGizle(HataMesaji(kod, hataMetni, Model)));
        }
        return yanit;
    }

    /// <summary>
    /// Akıştaki bir "data:" satırının JSON'undaki yazı (düşünce parçaları hariç). Yazı yoksa boş metin.
    /// </summary>
    public static string AkisSatiriniCoz(string json)
    {
        try
        {
            using JsonDocument belge = JsonDocument.Parse(json);
            return ParcalarinYazisi(belge.RootElement) ?? string.Empty;
        }
        catch (JsonException)
        {
            throw new YapayZekaHatasi("Gemini'den gelen cevap okunamadı.");
        }
    }

    // candidates[0].content.parts[].text; "düşünce" parçaları (thought = true) atlanır. Aday yoksa null.
    private static string? ParcalarinYazisi(JsonElement kok)
    {
        if (!kok.TryGetProperty("candidates", out JsonElement adaylar) || adaylar.GetArrayLength() == 0)
        {
            return null;
        }

        var metin = new StringBuilder();
        if (adaylar[0].TryGetProperty("content", out JsonElement icerik)
            && icerik.TryGetProperty("parts", out JsonElement parcalar))
        {
            foreach (JsonElement parca in parcalar.EnumerateArray())
            {
                bool dusunceMi = parca.TryGetProperty("thought", out JsonElement d) && d.ValueKind == JsonValueKind.True;
                if (!dusunceMi && parca.TryGetProperty("text", out JsonElement yazi))
                {
                    metin.Append(yazi.GetString());
                }
            }
        }
        return metin.ToString();
    }

    /// <summary>
    /// Cevaptaki metni çıkarır: candidates[0].content.parts[].text.
    /// Modelin "düşünce" parçaları (thought = true) atlanır.
    /// </summary>
    public static string CevabiCoz(string json)
    {
        try
        {
            using JsonDocument belge = JsonDocument.Parse(json);
            string? yazi = ParcalarinYazisi(belge.RootElement)
                ?? throw new YapayZekaHatasi("Gemini cevap vermedi (soru güvenlik süzgecine takılmış olabilir).");

            string cevap = yazi.Trim();
            if (cevap.Length == 0)
            {
                throw new YapayZekaHatasi("Gemini boş bir cevap döndürdü. Soruyu farklı yazıp tekrar deneyin.");
            }
            return cevap;
        }
        catch (JsonException)
        {
            throw new YapayZekaHatasi("Gemini'den gelen cevap okunamadı.");
        }
    }

    /// <summary>HTTP hata koduna göre anlaşılır Türkçe mesaj.</summary>
    public static string HataMesaji(HttpStatusCode kod, string json, string model)
    {
        string detay = HataDetayi(json);
        return (int)kod switch
        {
            400 when detay.Contains("API key", StringComparison.OrdinalIgnoreCase)
                => "Gemini API anahtarı geçersiz. MARSA_YZ_ANAHTARI ortam değişkenini kontrol edin.",
            400 => "Gemini isteği kabul etmedi: " + detay,
            401 or 403 => "Gemini API anahtarı geçersiz veya bu hesapta yetkisi yok. MARSA_YZ_ANAHTARI ortam değişkenini kontrol edin.",
            404 => $"'{model}' modeli bulunamadı. MARSA_YZ_MODEL ortam değişkeniyle başka bir model seçin.",
            429 => "Gemini ücretsiz kullanım limiti doldu. Biraz bekleyip tekrar deneyin.",
            >= 500 => "Gemini servisi şu anda cevap vermiyor. Daha sonra tekrar deneyin.",
            _ => $"Gemini beklenmeyen bir hata verdi ({(int)kod}): {detay}"
        };
    }

    // Hata cevabındaki açıklama: { "error": { "message": "..." } }
    private static string HataDetayi(string json)
    {
        try
        {
            using JsonDocument belge = JsonDocument.Parse(json);
            if (belge.RootElement.TryGetProperty("error", out JsonElement hata)
                && hata.TryGetProperty("message", out JsonElement mesaj))
            {
                return mesaj.GetString() ?? string.Empty;
            }
        }
        catch (JsonException)
        {
        }
        return string.Empty;
    }

    // Servis hata metninde anahtarı geri yazsa bile kullanıcıya gösterilmez
    private string AnahtariGizle(string metin) => metin.Replace(_anahtar, "***", StringComparison.Ordinal);
}
