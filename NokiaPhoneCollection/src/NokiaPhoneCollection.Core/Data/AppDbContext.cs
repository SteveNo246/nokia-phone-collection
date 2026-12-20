using Microsoft.EntityFrameworkCore;
using NokiaPhoneCollection.Core.Models;

namespace NokiaPhoneCollection.Core.Data;

public class AppDbContext : DbContext
{
    public DbSet<Phone> Phones => Set<Phone>();
    public DbSet<Firmware> FirmwareEntries => Set<Firmware>();

    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Phone>(entity =>
        {
            entity.HasKey(p => p.Id);
            entity.HasIndex(p => p.Model);
            entity.HasIndex(p => p.RmNumber);
            entity.HasIndex(p => p.OperatingSystem);
            entity.Property(p => p.Model).IsRequired().HasMaxLength(255);
            entity.Property(p => p.RmNumber).HasMaxLength(255);
            entity.Property(p => p.ProductCode).HasMaxLength(255);
            entity.Property(p => p.OperatingSystem).HasMaxLength(100);
            entity.Property(p => p.OsVersion).HasMaxLength(255);
            entity.Property(p => p.FirmwareVersion).HasMaxLength(500);
            entity.Property(p => p.Imei1).HasMaxLength(50);
            entity.Property(p => p.Imei2).HasMaxLength(50);
            entity.Property(p => p.Notes).HasMaxLength(2000);
            entity.Property(p => p.Color).HasMaxLength(100);
            entity.Property(p => p.Codename).HasMaxLength(255);
        });

        modelBuilder.Entity<Firmware>(entity =>
        {
            entity.HasKey(f => f.Id);
            entity.HasIndex(f => f.Type);
            entity.Property(f => f.Type).IsRequired().HasMaxLength(255);
            entity.Property(f => f.Code).IsRequired().HasMaxLength(255);
            entity.Property(f => f.Description).HasMaxLength(1000);
        });
    }
}
