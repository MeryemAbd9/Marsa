namespace Marsa.IsMantigi.YapayZeka;

/// <summary>
/// Hangi yapay zekâ istemcisinin kullanılacağını seçer:
/// MARSA_YZ_ANAHTARI tanımlıysa Google Gemini, değilse bu bilgisayardaki Ollama.
/// İsteğe bağlı MARSA_YZ_MODEL ortam değişkeni model adını değiştirir.
/// </summary>
public static class YapayZekaSecici
{
    /// <summary>Gemini API anahtarının okunduğu Windows ortam değişkeni.</summary>
    public const string AnahtarDegiskeni = "MARSA_YZ_ANAHTARI";

    /// <summary>İsteğe bağlı model adı ortam değişkeni.</summary>
    public const string ModelDegiskeni = "MARSA_YZ_MODEL";

    /// <summary>Ortam değişkenlerine bakarak istemciyi oluşturur (uygulama açılırken bir kere).</summary>
    public static IYapayZekaIstemcisi Olustur() =>
        Sec(Environment.GetEnvironmentVariable(AnahtarDegiskeni), Environment.GetEnvironmentVariable(ModelDegiskeni));

    /// <summary>Anahtar doluysa Gemini, boşsa Ollama.</summary>
    public static IYapayZekaIstemcisi Sec(string? anahtar, string? model = null) =>
        string.IsNullOrWhiteSpace(anahtar)
            ? new OllamaIstemcisi(model)
            : new GeminiIstemcisi(anahtar, model);
}
