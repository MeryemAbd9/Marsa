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

    /// <summary>Sadece Aktif hesap giriş yapabilir.</summary>
    public HesapDurumu Durum { get; set; } = HesapDurumu.Aktif;

    /// <summary>
    /// Şifre müdürün ürettiği geçici şifreyse true: kullanıcı programa girmeden önce kendi şifresini belirler.
    /// </summary>
    public bool SifreDegistirmeli { get; set; }

    /// <summary>
    /// "Şifremi unuttum" ile açılmış, müdürün onayını bekleyen şifre talebinin zamanı; açık talep yoksa null.
    /// Bir kullanıcının aynı anda tek açık talebi olur.
    /// </summary>
    public DateTime? SifreTalebiZamani { get; set; }

    /// <summary>
    /// Rol Tüccar ise, hangi tüccara ait olduğu.
    /// </summary>
    public int? TuccarId { get; set; }
    public Tuccar? Tuccar { get; set; }
}
