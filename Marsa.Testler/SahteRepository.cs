using System.Reflection;
using Marsa.VeriErisim.Depolar;

namespace Marsa.Testler;

/// <summary>
/// Testler için bellekte çalışan sahte depo. Gerçek veritabanına dokunmaz.
/// </summary>
public class SahteRepository<T> : IRepository<T> where T : class
{
    private static readonly PropertyInfo IdAlani = typeof(T).GetProperty("Id")!;

    private readonly List<T> _liste = new List<T>();

    public List<T> TumunuGetir() => _liste.ToList();

    public T? IdIleGetir(int id) => _liste.FirstOrDefault(v => IdOku(v) == id);

    // Veritabanı gibi, numarası olmayan kayda sıradaki Id verilir
    public void Ekle(T varlik)
    {
        if (IdOku(varlik) == 0)
        {
            IdAlani.SetValue(varlik, _liste.Select(IdOku).DefaultIfEmpty(0).Max() + 1);
        }
        _liste.Add(varlik);
    }

    public void Guncelle(T varlik) { }

    public void Sil(T varlik) => _liste.Remove(varlik);

    private static int IdOku(T varlik) => (int)IdAlani.GetValue(varlik)!;
}
