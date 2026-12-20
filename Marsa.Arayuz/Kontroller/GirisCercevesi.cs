namespace Marsa.Arayuz.Kontroller;

/// <summary>
/// Koyu temalı giriş alanı: yuvarlak çerçeve ve içinde metin kutusu veya açılır liste.
/// </summary>
public class GirisCercevesi : YuvarlakPanel
{
    private readonly Control _icKontrol;

    public GirisCercevesi(Control icKontrol)
    {
        _icKontrol = icKontrol;
        DolguRengi = Tema.Zemin;
        KenarRengi = Tema.Kenarlik;

        icKontrol.BackColor = Tema.Zemin;
        icKontrol.ForeColor = Tema.YaziAna;
        icKontrol.Font = new Font("Segoe UI", 10f);
        if (icKontrol is TextBoxBase kutu)
        {
            kutu.BorderStyle = BorderStyle.None;
        }
        Controls.Add(icKontrol);
    }

    // İç kontrol dikeyde ortalanır
    protected override void OnLayout(LayoutEventArgs e)
    {
        base.OnLayout(e);
        int bosluk = 10 * DeviceDpi / 96;
        _icKontrol.SetBounds(bosluk, (Height - _icKontrol.Height) / 2, Width - 2 * bosluk, _icKontrol.Height);
    }
}
