using Marsa.VeriErisim.Varliklar;
using Microsoft.EntityFrameworkCore;

namespace Marsa.VeriErisim;

/// <summary>
/// Veritabanı ile C# sınıfları arasındaki köprü.
/// </summary>
public class MarsaDbContext : DbContext
{
    public MarsaDbContext(DbContextOptions<MarsaDbContext> options) : base(options)
    {
    }

    public DbSet<Rihtim> Rihtimlar => Set<Rihtim>();
    public DbSet<Acente> Acenteler => Set<Acente>();
    public DbSet<Gemi> Gemiler => Set<Gemi>();
    public DbSet<Tuccar> Tuccarlar => Set<Tuccar>();
    public DbSet<Arac> Araclar => Set<Arac>();
    public DbSet<Tarife> Tarifeler => Set<Tarife>();
    public DbSet<Ayar> Ayarlar => Set<Ayar>();
    public DbSet<Kullanici> Kullanicilar => Set<Kullanici>();
    public DbSet<OdemeTalebi> OdemeTalepleri => Set<OdemeTalebi>();
    public DbSet<OdemeTalebiKalemi> OdemeTalebiKalemleri => Set<OdemeTalebiKalemi>();
    public DbSet<Makbuz> Makbuzlar => Set<Makbuz>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        // Para ve ağırlık alanları: virgülden sonra 4 hane
        configurationBuilder.Properties<decimal>().HavePrecision(18, 4);
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Bir ödeme talebinin en fazla bir makbuzu olur
        modelBuilder.Entity<Makbuz>()
            .HasOne(m => m.OdemeTalebi)
            .WithOne(o => o.Makbuz)
            .HasForeignKey<Makbuz>(m => m.OdemeTalebiId);

        // Tekrar etmemesi gereken alanlar
        modelBuilder.Entity<Arac>().HasIndex(a => a.SasiNo).IsUnique();
        modelBuilder.Entity<Kullanici>().HasIndex(k => k.KullaniciAdi).IsUnique();
        modelBuilder.Entity<Ayar>().HasIndex(a => a.Anahtar).IsUnique();
        modelBuilder.Entity<Rihtim>().HasIndex(r => r.Numara).IsUnique();
        modelBuilder.Entity<OdemeTalebi>().HasIndex(o => o.TalepNo).IsUnique();
        modelBuilder.Entity<Makbuz>().HasIndex(m => m.MakbuzNo).IsUnique();

        // Vergi / Kimlik No: boş olabilir (eski kayıtlar), doluysa tekrar etmez
        modelBuilder.Entity<Tuccar>().Property(t => t.VergiKimlikNo).HasMaxLength(20);
        modelBuilder.Entity<Tuccar>().HasIndex(t => t.VergiKimlikNo).IsUnique().HasFilter("[VergiKimlikNo] IS NOT NULL");

        // Başlangıç verileri (rıhtımlar, ayarlar, tarifeler)
        BaslangicVerisi.Ekle(modelBuilder);

        // Bir kayıt silinince, ona bağlı kayıtlar otomatik silinmesin
        foreach (var iliski in modelBuilder.Model.GetEntityTypes().SelectMany(t => t.GetForeignKeys()))
        {
            iliski.DeleteBehavior = DeleteBehavior.Restrict;
        }
    }
}