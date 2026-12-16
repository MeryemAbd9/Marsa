using Marsa.VeriErisim.Depolar;

namespace Marsa.Testler;

/// <summary>
/// Testler için bellekte çalışan sahte depo. Gerçek veritabanına dokunmaz.
/// </summary>
public class SahteRepository<T> : IRepository<T> where T : class
{
    private readonly List<T> _liste = new List<T>();

    public List<T> TumunuGetir() => _liste.ToList();

    public T? IdIleGetir(int id) => null;

    public void Ekle(T varlik) => _liste.Add(varlik);

    public void Guncelle(T varlik) { }

    public void Sil(T varlik) => _liste.Remove(varlik);
}