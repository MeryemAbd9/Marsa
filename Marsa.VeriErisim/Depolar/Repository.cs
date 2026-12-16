using Microsoft.EntityFrameworkCore;

namespace Marsa.VeriErisim.Depolar;

/// <summary>
/// IRepository'nin genel uygulaması. Tüm tablolar için tek sınıf.
/// </summary>
public class Repository<T> : IRepository<T> where T : class
{
    protected readonly MarsaDbContext _db;
    protected readonly DbSet<T> _tablo;

    public Repository(MarsaDbContext db)
    {
        _db = db;
        _tablo = db.Set<T>();
    }

    public List<T> TumunuGetir()
    {
        return _tablo.ToList();
    }

    public T? IdIleGetir(int id)
    {
        return _tablo.Find(id);
    }

    public void Ekle(T varlik)
    {
        _tablo.Add(varlik);
        _db.SaveChanges();
    }

    public void Guncelle(T varlik)
    {
        _tablo.Update(varlik);
        _db.SaveChanges();
    }

    public void Sil(T varlik)
    {
        _tablo.Remove(varlik);
        _db.SaveChanges();
    }
}