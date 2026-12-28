using System.Net;
using System.Text;
using Marsa.IsMantigi.YapayZeka;

namespace Marsa.Testler;

/// <summary>
/// Gemini ve Ollama istemcileri: istek biçimi, cevabın çözülmesi, hata mesajları ve anahtarın gizli kalması.
/// Gerçek ağa çıkılmaz; sahte HTTP işleyicisi kullanılır.
/// </summary>
public class YapayZekaIstemcisiTestleri
{
    private const string TestAnahtari = "TEST-ANAHTARI-1234567890";

    private static readonly List<SohbetMesaji> Mesajlar =
    [
        new SohbetMesaji(true, "Merhaba"),
        new SohbetMesaji(false, "Merhaba, nasıl yardımcı olabilirim?"),
        new SohbetMesaji(true, "Borcum ne kadar?")
    ];

    /// <summary>İsteği kaydeden ve verilen cevabı döndüren (veya hata fırlatan) sahte HTTP işleyicisi.</summary>
    private sealed class SahteIsleyici(Func<HttpResponseMessage> cevap) : HttpMessageHandler
    {
        public HttpRequestMessage? Istek { get; private set; }
        public string Govde { get; private set; } = string.Empty;

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage istek, CancellationToken iptal)
        {
            Istek = istek;
            Govde = istek.Content == null ? string.Empty : await istek.Content.ReadAsStringAsync(iptal);
            return cevap();
        }
    }

    private static Func<HttpResponseMessage> Cevap(HttpStatusCode kod, string json) =>
        () => new HttpResponseMessage(kod) { Content = new StringContent(json, Encoding.UTF8, "application/json") };

    private static Func<HttpResponseMessage> BaglantiYok() => () => throw new HttpRequestException("bağlantı reddedildi");

    // ---------- Gemini ----------

    [Fact]
    public async Task Gemini_AnahtarBasliktaAdresteDegilVeIstekDogruBicimde()
    {
        var isleyici = new SahteIsleyici(Cevap(HttpStatusCode.OK,
            """{"candidates":[{"content":{"parts":[{"text":"Borcunuz 145,30 USD."}]}}]}"""));
        var istemci = new GeminiIstemcisi(TestAnahtari, isleyici: isleyici);

        string cevap = await istemci.CevapAlAsync("Talimat", Mesajlar);

        Assert.Equal("Borcunuz 145,30 USD.", cevap);
        Assert.Equal(TestAnahtari, isleyici.Istek!.Headers.GetValues("x-goog-api-key").Single());
        Assert.DoesNotContain(TestAnahtari, isleyici.Istek.RequestUri!.ToString());
        Assert.EndsWith($"models/{GeminiIstemcisi.VarsayilanModel}:generateContent", isleyici.Istek.RequestUri.AbsolutePath);
        Assert.Contains("\"systemInstruction\"", isleyici.Govde);
        Assert.Contains("\"role\":\"model\"", isleyici.Govde);
        Assert.Contains("\"role\":\"user\"", isleyici.Govde);
    }

    [Fact]
    public void Gemini_DusunceParcalariAtlanir()
    {
        string json = """
            {"candidates":[{"content":{"parts":[
              {"text":"iç düşünce","thought":true},
              {"text":"Cevap "},{"text":"burada."}]}}]}
            """;

        Assert.Equal("Cevap burada.", GeminiIstemcisi.CevabiCoz(json));
    }

    [Theory]
    [InlineData("{}")]
    [InlineData("""{"candidates":[]}""")]
    [InlineData("""{"candidates":[{"content":{"parts":[{"text":"  "}]}}]}""")]
    [InlineData("okunamaz")]
    public void Gemini_BosVeyaBozukCevapAnlasilirHataVerir(string json)
    {
        Assert.Throws<YapayZekaHatasi>(() => GeminiIstemcisi.CevabiCoz(json));
    }

    [Theory]
    [InlineData(HttpStatusCode.Unauthorized, "anahtarı geçersiz")]
    [InlineData(HttpStatusCode.Forbidden, "anahtarı geçersiz")]
    [InlineData(HttpStatusCode.NotFound, "modeli bulunamadı")]
    [InlineData(HttpStatusCode.TooManyRequests, "limiti doldu")]
    [InlineData(HttpStatusCode.InternalServerError, "şu anda cevap vermiyor")]
    public async Task Gemini_HataKodlariTurkceMesajaCevrilir(HttpStatusCode kod, string beklenen)
    {
        var istemci = new GeminiIstemcisi(TestAnahtari, isleyici: new SahteIsleyici(Cevap(kod, "{}")));

        var hata = await Assert.ThrowsAsync<YapayZekaHatasi>(() => istemci.CevapAlAsync("Talimat", Mesajlar));

        Assert.Contains(beklenen, hata.Message);
    }

    [Fact]
    public async Task Gemini_HataMesajindaAnahtarAslaGorunmez()
    {
        // Servis hata metninde anahtarı geri yazsa bile
        string json = "{\"error\":{\"code\":400,\"message\":\"API key not valid: " + TestAnahtari + "\"}}";
        var istemci = new GeminiIstemcisi(TestAnahtari, isleyici: new SahteIsleyici(Cevap(HttpStatusCode.BadRequest, json)));

        var hata = await Assert.ThrowsAsync<YapayZekaHatasi>(() => istemci.CevapAlAsync("Talimat", Mesajlar));

        Assert.DoesNotContain(TestAnahtari, hata.Message);
        Assert.Contains("MARSA_YZ_ANAHTARI", hata.Message);
    }

    [Fact]
    public async Task Gemini_BaskaHatadaDaAnahtarGizlenir()
    {
        string json = "{\"error\":{\"code\":400,\"message\":\"Bad request for " + TestAnahtari + "\"}}";
        var istemci = new GeminiIstemcisi(TestAnahtari, isleyici: new SahteIsleyici(Cevap(HttpStatusCode.BadRequest, json)));

        var hata = await Assert.ThrowsAsync<YapayZekaHatasi>(() => istemci.CevapAlAsync("Talimat", Mesajlar));

        Assert.DoesNotContain(TestAnahtari, hata.Message);
        Assert.Contains("***", hata.Message);
    }

    [Fact]
    public async Task Gemini_InternetYoksaAnlasilirMesaj()
    {
        var istemci = new GeminiIstemcisi(TestAnahtari, isleyici: new SahteIsleyici(BaglantiYok()));

        var hata = await Assert.ThrowsAsync<YapayZekaHatasi>(() => istemci.CevapAlAsync("Talimat", Mesajlar));

        Assert.Contains("İnternet bağlantısı yok", hata.Message);
    }

    [Fact]
    public void Gemini_BosAnahtarKabulEdilmez()
    {
        Assert.Throws<ArgumentException>(() => new GeminiIstemcisi("  "));
    }

    // ---------- Ollama ----------

    [Fact]
    public async Task Ollama_IstekDogruBicimdeVeCevapCozulur()
    {
        var isleyici = new SahteIsleyici(Cevap(HttpStatusCode.OK, """{"message":{"role":"assistant","content":" Merhaba! "}}"""));
        var istemci = new OllamaIstemcisi(isleyici: isleyici);

        string cevap = await istemci.CevapAlAsync("Talimat", Mesajlar);

        Assert.Equal("Merhaba!", cevap);
        Assert.Equal("http://localhost:11434/api/chat", isleyici.Istek!.RequestUri!.ToString());
        Assert.Contains("\"model\":\"qwen2.5:3b\"", isleyici.Govde);
        Assert.Contains("\"stream\":false", isleyici.Govde);
        Assert.StartsWith("{\"model\":\"qwen2.5:3b\",\"messages\":[{\"role\":\"system\"", isleyici.Govde);
    }

    [Fact]
    public async Task Ollama_KapaliysaIkiYoluDaAnlatanMesaj()
    {
        var istemci = new OllamaIstemcisi(isleyici: new SahteIsleyici(BaglantiYok()));

        var hata = await Assert.ThrowsAsync<YapayZekaHatasi>(() => istemci.CevapAlAsync("Talimat", Mesajlar));

        Assert.Contains("MARSA_YZ_ANAHTARI", hata.Message);
        Assert.Contains("Ollama", hata.Message);
    }

    [Fact]
    public async Task Ollama_ModelYoksaIndirmeKomutunuSoyler()
    {
        var istemci = new OllamaIstemcisi(isleyici: new SahteIsleyici(Cevap(HttpStatusCode.NotFound, "{}")));

        var hata = await Assert.ThrowsAsync<YapayZekaHatasi>(() => istemci.CevapAlAsync("Talimat", Mesajlar));

        Assert.Contains("ollama pull qwen2.5:3b", hata.Message);
    }

    [Theory]
    [InlineData("okunamaz")]
    [InlineData("{}")]
    [InlineData("""{"message":{"content":""}}""")]
    public void Ollama_BozukCevapAnlasilirHataVerir(string json)
    {
        Assert.Throws<YapayZekaHatasi>(() => OllamaIstemcisi.CevabiCoz(json));
    }

    // ---------- Seçici ----------

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Secici_AnahtarYoksaOllama(string? anahtar)
    {
        IYapayZekaIstemcisi istemci = YapayZekaSecici.Sec(anahtar);

        Assert.IsType<OllamaIstemcisi>(istemci);
        Assert.Equal("Yerel Ollama (qwen2.5:3b)", istemci.Ad);
    }

    [Fact]
    public void Secici_AnahtarVarsaGeminiVeAdindaAnahtarYok()
    {
        IYapayZekaIstemcisi istemci = YapayZekaSecici.Sec(TestAnahtari);

        Assert.IsType<GeminiIstemcisi>(istemci);
        Assert.Equal($"Google Gemini ({GeminiIstemcisi.VarsayilanModel})", istemci.Ad);
        Assert.DoesNotContain(TestAnahtari, istemci.Ad);
    }

    [Fact]
    public void Secici_ModelDegistirilebilir()
    {
        Assert.Equal("Yerel Ollama (llama3.2)", YapayZekaSecici.Sec(null, "llama3.2").Ad);
        Assert.Equal("Google Gemini (ozel-model)", YapayZekaSecici.Sec(TestAnahtari, " ozel-model ").Ad);
    }
}
