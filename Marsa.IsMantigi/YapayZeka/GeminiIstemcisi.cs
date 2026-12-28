using System.Net;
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
        // Gemini'de asistanın rolü "model" adıyla gönderilir
        var govde = new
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

        using var icerik = new StringContent(JsonSerializer.Serialize(govde), Encoding.UTF8, "application/json");

        HttpResponseMessage yanit;
        string yanitMetni;
        try
        {
            yanit = await _istemci.PostAsync($"models/{Model}:generateContent", icerik, iptal);
            yanitMetni = await yanit.Content.ReadAsStringAsync(iptal);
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
            throw new YapayZekaHatasi(AnahtariGizle(HataMesaji(yanit.StatusCode, yanitMetni, Model)));
        }
        return CevabiCoz(yanitMetni);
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
            if (!belge.RootElement.TryGetProperty("candidates", out JsonElement adaylar) || adaylar.GetArrayLength() == 0)
            {
                throw new YapayZekaHatasi("Gemini cevap vermedi (soru güvenlik süzgecine takılmış olabilir).");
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

            string cevap = metin.ToString().Trim();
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
