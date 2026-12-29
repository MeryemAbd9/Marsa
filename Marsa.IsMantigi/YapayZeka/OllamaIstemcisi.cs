using System.Net;
using System.Runtime.CompilerServices;
using System.Text;
using System.Text.Json;

namespace Marsa.IsMantigi.YapayZeka;

/// <summary>
/// Bu bilgisayarda çalışan Ollama ile konuşan istemci (ücretsiz, anahtar ve internet gerekmez).
/// MARSA_YZ_ANAHTARI tanımlı değilse kullanılır. Ollama kurulu ve açık, model indirilmiş olmalıdır.
/// Hız için: model her istekte 30 dakika bellekte tutulur (keep_alive), cevap akış olarak alınır
/// ve uzunluğu sınırlanır (num_predict).
/// </summary>
public class OllamaIstemcisi : IYapayZekaIstemcisi
{
    /// <summary>Model verilmezse kullanılan model (YMH219-Chatbot projesindekiyle aynı).</summary>
    public const string VarsayilanModel = "qwen2.5:3b";

    /// <summary>Model son istekten sonra bu kadar süre bellekte kalır (yeniden yükleme beklenmesin).</summary>
    public const string BellekteKalmaSuresi = "30m";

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
        using HttpResponseMessage yanit = await GonderAsync("chat", Govde(sistemTalimati, mesajlar, akis: false, null), false, iptal);
        string yanitMetni = await yanit.Content.ReadAsStringAsync(iptal);
        return CevabiCoz(yanitMetni);
    }

    public async IAsyncEnumerable<string> AkisAlAsync(string sistemTalimati, IReadOnlyList<SohbetMesaji> mesajlar,
        int enFazlaParca, [EnumeratorCancellation] CancellationToken iptal = default)
    {
        using HttpResponseMessage yanit = await GonderAsync("chat",
            Govde(sistemTalimati, mesajlar, akis: true, enFazlaParca), true, iptal);
        await using Stream akis = await yanit.Content.ReadAsStreamAsync(iptal);
        using var okuyucu = new StreamReader(akis, Encoding.UTF8);

        // Her satır ayrı bir JSON: {"message":{"content":"..."},"done":false}
        bool yaziGeldi = false;
        while (await okuyucu.ReadLineAsync(iptal) is string satir)
        {
            if (satir.Length == 0)
            {
                continue;
            }
            (string parca, bool bitti) = AkisSatiriniCoz(satir);
            if (parca.Length > 0)
            {
                yaziGeldi = true;
                yield return parca;
            }
            if (bitti)
            {
                break;
            }
        }

        if (!yaziGeldi)
        {
            throw new YapayZekaHatasi("Yerel model boş bir cevap döndürdü. Tekrar deneyin.");
        }
    }

    /// <summary>
    /// Modeli belleğe yükler ve 30 dakika orada tutar. İstem boş gönderildiği için model bir şey yazmaz.
    /// </summary>
    public async Task IsitAsync(CancellationToken iptal = default)
    {
        var govde = new { model = Model, keep_alive = BellekteKalmaSuresi };
        using HttpResponseMessage yanit = await GonderAsync("generate", govde, false, iptal);
    }

    // İstek gövdesi: önce sistem talimatı, sonra sohbet geçmişi
    private object Govde(string sistemTalimati, IReadOnlyList<SohbetMesaji> mesajlar, bool akis, int? enFazlaParca)
    {
        var liste = new List<object> { new { role = "system", content = sistemTalimati } };
        liste.AddRange(mesajlar.Select(m => new { role = m.KullaniciMi ? "user" : "assistant", content = m.Metin }));

        object secenekler = enFazlaParca is int sinir
            ? new { temperature = 0.2, num_predict = sinir }
            : new { temperature = 0.2 };

        return new
        {
            model = Model,
            messages = liste,
            stream = akis,
            keep_alive = BellekteKalmaSuresi,
            options = secenekler
        };
    }

    // İsteği gönderir; bağlantı ve HTTP hatalarını anlaşılır Türkçe mesaja çevirir.
    // Akışta cevabın gövdesi beklenmez, başlıklar gelince okunmaya başlanır.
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
            HttpStatusCode kod = yanit.StatusCode;
            yanit.Dispose();
            throw new YapayZekaHatasi(kod == HttpStatusCode.NotFound
                ? $"'{Model}' modeli bu bilgisayarda yüklü değil. Komut satırında çalıştırın: ollama pull {Model}"
                : $"Ollama bir hata verdi ({(int)kod}).");
        }
        return yanit;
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

    /// <summary>
    /// Akıştaki bir satırı çözer: yazı parçası ve cevabın bitip bitmediği.
    /// Satırda "error" varsa (örn. model yüklenemedi) YapayZekaHatasi fırlatır.
    /// </summary>
    public static (string Parca, bool Bitti) AkisSatiriniCoz(string satir)
    {
        try
        {
            using JsonDocument belge = JsonDocument.Parse(satir);
            JsonElement kok = belge.RootElement;

            if (kok.TryGetProperty("error", out JsonElement hata))
            {
                throw new YapayZekaHatasi("Ollama bir hata verdi: " + hata.GetString());
            }

            string parca = kok.TryGetProperty("message", out JsonElement mesaj)
                           && mesaj.TryGetProperty("content", out JsonElement icerik)
                ? icerik.GetString() ?? string.Empty
                : string.Empty;
            bool bitti = kok.TryGetProperty("done", out JsonElement d) && d.ValueKind == JsonValueKind.True;
            return (parca, bitti);
        }
        catch (JsonException)
        {
            throw new YapayZekaHatasi("Ollama'dan gelen cevap okunamadı.");
        }
    }
}
