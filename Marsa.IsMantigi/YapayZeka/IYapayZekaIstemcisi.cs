namespace Marsa.IsMantigi.YapayZeka;

/// <summary>
/// Sohbetteki bir mesaj: kullanıcının sorusu veya asistanın cevabı.
/// </summary>
public record SohbetMesaji(bool KullaniciMi, string Metin);

/// <summary>
/// Yapay zekâ servisiyle konuşan istemcinin ortak arayüzü.
/// İki uygulaması var: GeminiIstemcisi (internet, anahtar) ve OllamaIstemcisi (bu bilgisayarda yerel model).
/// Asistan hangisiyle konuştuğunu bilmez (çok biçimlilik); testlerde sahte istemci kullanılır.
/// </summary>
public interface IYapayZekaIstemcisi
{
    /// <summary>Panelde gösterilecek ad, örn. "Yerel Ollama (qwen2.5:3b)".</summary>
    string Ad { get; }

    /// <summary>
    /// Sistem talimatı ve sohbet geçmişiyle (son mesaj kullanıcının sorusu) cevap ister.
    /// Servise ulaşılamazsa veya cevap okunamazsa anlaşılır Türkçe mesajla YapayZekaHatasi fırlatır.
    /// </summary>
    Task<string> CevapAlAsync(string sistemTalimati, IReadOnlyList<SohbetMesaji> mesajlar,
        CancellationToken iptal = default);
}
