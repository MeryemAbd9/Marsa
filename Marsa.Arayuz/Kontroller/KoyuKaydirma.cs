using System.Runtime.InteropServices;

namespace Marsa.Arayuz.Kontroller;

/// <summary>
/// Kaydırma çubuğunu Windows'un koyu temasıyla gösterir.
/// </summary>
public static class KoyuKaydirma
{
    [DllImport("uxtheme.dll", CharSet = CharSet.Unicode)]
    private static extern int SetWindowTheme(IntPtr pencere, string uygulamaAdi, string? altListe);

    /// <summary>Kontrolün penceresi her oluşturulduğunda koyu temayı uygular.</summary>
    public static void Uygula(Control kontrol)
    {
        kontrol.HandleCreated += (s, e) => SetWindowTheme(kontrol.Handle, "DarkMode_Explorer", null);
    }
}
