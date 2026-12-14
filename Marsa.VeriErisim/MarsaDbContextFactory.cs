using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Marsa.VeriErisim;

/// <summary>
/// Migration komutları çalışırken MarsaDbContext'i oluşturur.
/// Bağlantı cümlesi koddan değil, ortam değişkeninden okunur.
/// </summary>
public class MarsaDbContextFactory : IDesignTimeDbContextFactory<MarsaDbContext>
{
    public MarsaDbContext CreateDbContext(string[] args)
    {
        string? baglanti = Environment.GetEnvironmentVariable("MARSA_BAGLANTI");

        if (string.IsNullOrWhiteSpace(baglanti))
        {
            throw new InvalidOperationException("MARSA_BAGLANTI ortam değişkeni bulunamadı.");
        }

        var secenekler = new DbContextOptionsBuilder<MarsaDbContext>()
            .UseSqlServer(baglanti)
            .Options;

        return new MarsaDbContext(secenekler);
    }
}