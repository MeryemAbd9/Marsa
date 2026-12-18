using System.Drawing.Drawing2D;

namespace Marsa.Arayuz.Kontroller;

/// <summary>
/// Çizim yardımcıları (yuvarlak köşeli şekiller).
/// </summary>
public static class Sekiller
{
    public static GraphicsPath YuvarlakDikdortgen(Rectangle alan, int yaricap)
    {
        int cap = Math.Max(1, Math.Min(yaricap * 2, Math.Min(alan.Width, alan.Height)));

        var yol = new GraphicsPath();
        yol.AddArc(alan.X, alan.Y, cap, cap, 180, 90);
        yol.AddArc(alan.Right - cap, alan.Y, cap, cap, 270, 90);
        yol.AddArc(alan.Right - cap, alan.Bottom - cap, cap, cap, 0, 90);
        yol.AddArc(alan.X, alan.Bottom - cap, cap, cap, 90, 90);
        yol.CloseFigure();

        return yol;
    }
}