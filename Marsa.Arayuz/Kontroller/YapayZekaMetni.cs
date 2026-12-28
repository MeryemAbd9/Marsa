using System.Text.RegularExpressions;

namespace Marsa.Arayuz.Kontroller;

/// <summary>
/// Yapay zekâ cevabındaki markdown işaretlerini (**kalın**, # başlık, - madde) düz yazıya çevirir;
/// WinForms yazısında bu işaretler olduğu gibi görünürdü.
/// </summary>
public static class YapayZekaMetni
{
    public static string Temizle(string metin)
    {
        string m = metin.Replace("\r\n", "\n");
        m = Regex.Replace(m, @"\*\*(.+?)\*\*", "$1");
        m = Regex.Replace(m, @"__(.+?)__", "$1");
        m = Regex.Replace(m, @"^#{1,6}\s*", "", RegexOptions.Multiline);
        m = Regex.Replace(m, @"^\s*[\*\-]\s+", "• ", RegexOptions.Multiline);
        m = Regex.Replace(m, @"\n{3,}", "\n\n");
        return m.Trim().Replace("\n", Environment.NewLine);
    }
}
