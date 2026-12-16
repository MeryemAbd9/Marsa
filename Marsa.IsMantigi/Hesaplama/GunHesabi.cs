namespace Marsa.IsMantigi.Hesaplama;

/// <summary>
/// Gün sayma kuralı: gün parçası tam gün sayılır.
/// </summary>
public static class GunHesabi
{
    public static int TamGunSayisi(DateTime baslangic, DateTime bitis)
    {
        if (bitis <= baslangic)
        {
            return 0;
        }

        TimeSpan sure = bitis - baslangic;
        return (int)Math.Ceiling(sure.TotalDays);
    }
}