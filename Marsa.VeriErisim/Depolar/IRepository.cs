namespace Marsa.VeriErisim.Depolar;

/// <summary>
/// Her tablo için temel işlemler (CRUD).
/// T: hangi varlık için çalışacağı (Gemi, Arac, Tuccar...).
/// </summary>
public interface IRepository<T> where T : class
{
    List<T> TumunuGetir();

    T? IdIleGetir(int id);

    void Ekle(T varlik);

    void Guncelle(T varlik);

    void Sil(T varlik);
}