using System.Net;
using System.Text;
using System.Text.Json;

namespace Marsa.IsMantigi.YapayZeka;

/// <summary>
/// Bu bilgisayarda çalışan Ollama ile konuşan istemci (ücretsiz, anahtar ve internet gerekmez).
/// MARSA_YZ_ANAHTARI tanımlı değilse kullanılır. Ollama kurulu ve açık, model indirilmiş olmalıdır.
/// </summary>
public class OllamaIstemcisi : IYapayZekaIstemcisi
{
    /// <summary>Model verilmezse kullanılan model (YMH219-Chatbot projesindekiyle aynı).</summary>
    public const string VarsayilanModel = "qwen2.5:3b";

    private const string TemelAdres = "http://localhost:11434/api/";

    private readonly HttpClient _istemci;

    public string Model { get; }

    public string Ad => $"Yerel Ollama ({Model})";

    /// <param name="model">Boşsa VarsayilanModel.</param>
    /// <param name="isleyici">Testlerde sahte HTTP işleyicisi; normalde null.</param>
    public OllamaIstemcisi(string? model = null, HttpMessageHandler? isleyici = null)
    {
        Model = string.IsNullOrWhiteSpace(model) ? VarsayilanModel : model.Trim();

        _istemci = isleyici == null ? new HttpClient() : new HttpClient(isleyici);
        _istemci.BaseAddress = new Uri(TemelAdres);
        // Model ilk kez belleğe yüklenirken cevap gecikebilir
        _istemci.Timeout = TimeSpan.FromMinutes(3);
    }

    public async Task<string> CevapAlAsync(string sistemTalimati, IReadOnlyList<SohbetMesaji> mesajlar,
        CancellationToken iptal = default)
    {
        // Önce sistem talimatı, sonra sohbet geçmişi
        var liste = new List<object> { new { role = "system", content = sistemTalimati } };
        liste.AddRange(mesajlar.Select(m => new { role = m.KullaniciMi ? "user" : "assistant", content = m.Metin }));

        var govde = new
        {
            model = Model,
            messages = liste,
            stream = false,
            options = new { temperature = 0.2 }
        };

        using var icerik = new StringContent(JsonSerializer.Serialize(govde), Encoding.UTF8, "application/json");

        HttpResponseMessage yanit;
        string yanitMetni;
        try
        {
            yanit = await _istemci.PostAsync("chat", icerik, iptal);
            yanitMetni = await yanit.Content.ReadAsStringAsync(iptal);
        }
        catch (HttpRequestException)
        {
            // Anahtar yoksa Ollama seçilir; o da yoksa iki yolu da anlatan mesaj
            throw new YapayZekaHatasi(
                "Yapay zekâ kullanılamıyor: MARSA_YZ_ANAHTARI ortam değişkeni tanımlı değil ve bu bilgisayarda " +
                "Ollama çalışmıyor. Gemini API anahtarını tanımlayın veya Ollama'yı kurup açın.");
        }
        catch (TaskCanceledException) when (!iptal.IsCancellationRequested)
        {
            throw new YapayZekaHatasi("Yerel model zamanında cevap vermedi (zaman aşımı). Tekrar deneyin.");
        }

        if (!yanit.IsSuccessStatusCode)
        {
            throw new YapayZekaHatasi(yanit.StatusCode == HttpStatusCode.NotFound
                ? $"'{Model}' modeli bu bilgisayarda yüklü değil. Komut satırında çalıştırın: ollama pull {Model}"
                : $"Ollama bir hata verdi ({(int)yanit.StatusCode}).");
        }
        return CevabiCoz(yanitMetni);
    }

    /// <summary>Cevaptaki metni çıkarır: { "message": { "content": "..." } }.</summary>
    public static string CevabiCoz(string json)
    {
        try
        {
            using JsonDocument belge = JsonDocument.Parse(json);
            string? cevap = belge.RootElement.GetProperty("message").GetProperty("content").GetString();
            if (string.IsNullOrWhiteSpace(cevap))
            {
                throw new YapayZekaHatasi("Yerel model boş bir cevap döndürdü. Tekrar deneyin.");
            }
            return cevap.Trim();
        }
        catch (Exception ex) when (ex is JsonException or KeyNotFoundException or InvalidOperationException)
        {
            throw new YapayZekaHatasi("Ollama'dan gelen cevap okunamadı.");
        }
    }
}
