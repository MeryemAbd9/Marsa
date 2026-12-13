using Marsa.VeriErisim.Enumlar;

namespace Marsa.VeriErisim.Varliklar;

/// <summary>
/// Sisteme giriş yapan kullanıcı (çalışan veya tüccar).
/// </summary>
public class Kullanici
{
    public int Id { get; set; }

    public string AdSoyad { get; set; } = string.Empty;

    public string KullaniciAdi { get; set; } = string.Empty;

    /// <summary>
    /// Şifrenin kendisi değil, şifrelenmiş (hash) hali saklanır.
    /// </summary>
    public string SifreHash { get; set; } = string.Empty;

    public KullaniciRolu Rol { get; set; }

    public bool AktifMi { get; set; } = true;

    /// <summary>
    /// Rol Tüccar ise, hangi tüccara ait olduğu.
    /// </summary>
    public int? TuccarId { get; set; }
    public Tuccar? Tuccar { get; set; }
}