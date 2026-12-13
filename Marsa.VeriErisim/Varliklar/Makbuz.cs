namespace Marsa.VeriErisim.Varliklar;

/// <summary>
/// Maliyenin ödemeyi aldıktan sonra kestiği makbuz.
/// Her ödeme talebinin en fazla bir makbuzu olur (tam ödeme zorunlu).
/// </summary>
public class Makbuz
{
    public int Id { get; set; }

    public string MakbuzNo { get; set; } = string.Empty;

    public DateTime OdemeTarihi { get; set; }

    public decimal TutarUsd { get; set; }

    public int OdemeTalebiId { get; set; }
    public OdemeTalebi OdemeTalebi { get; set; } = null!;

    public int TahsilEdenKullaniciId { get; set; }
    public Kullanici TahsilEdenKullanici { get; set; } = null!;
}