namespace Marsa.VeriErisim.Enumlar;

/// <summary>
/// Kullanıcı hesabının durumu. Sadece Aktif hesap giriş yapabilir. Hesaplar silinmez; durumu değişir.
/// </summary>
public enum HesapDurumu
{
    /// <summary>Giriş yapabilir.</summary>
    Aktif = 1,

    /// <summary>Müdür pasif yaptı; giriş yapamaz.</summary>
    Pasif = 2,

    /// <summary>Tüccar kendisi kayıt oldu; müdür onaylayana kadar giriş yapamaz.</summary>
    OnayBekliyor = 3,

    /// <summary>Müdür kayıt başvurusunu reddetti; giriş yapamaz.</summary>
    Reddedildi = 4
}
