using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Marsa.VeriErisim;

/// <summary>
/// Migration komutları çalışırken MarsaDbContext'i oluşturur.
/// Bağlantı, uygulamayla aynı yerden gelir: MARSA_BAGLANTI, yoksa varsayılan LocalDB (Baglanti sınıfı).
/// </summary>
public class MarsaDbContextFactory : IDesignTimeDbContextFactory<MarsaDbContext>
{
    public MarsaDbContext CreateDbContext(string[] args)
    {
        var secenekler = new DbContextOptionsBuilder<MarsaDbContext>()
            .UseSqlServer(Baglanti.Getir())
            .Options;

        return new MarsaDbContext(secenekler);
    }
}
