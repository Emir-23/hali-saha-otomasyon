using HaliSaha.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace HaliSaha.Data.Context;

public class HaliSahaDbContext : DbContext
{
    public HaliSahaDbContext(DbContextOptions<HaliSahaDbContext> options) : base(options)
    {
    }

    public DbSet<Kullanici> Kullanicilar => Set<Kullanici>();
    public DbSet<Saha> Sahalar => Set<Saha>();
    public DbSet<Musteri> Musteriler => Set<Musteri>();
    public DbSet<Rezervasyon> Rezervasyonlar => Set<Rezervasyon>();
    public DbSet<Urun> Urunler => Set<Urun>();
    public DbSet<Satis> Satislar => Set<Satis>();
    public DbSet<SatisDetay> SatisDetaylari => Set<SatisDetay>();
    public DbSet<Odeme> Odemeler => Set<Odeme>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Kullanici>(e =>
        {
            e.HasIndex(x => x.KullaniciAdi).IsUnique();
            e.Property(x => x.KullaniciAdi).HasMaxLength(50).IsRequired();
            e.Property(x => x.AdSoyad).HasMaxLength(100).IsRequired();
            e.Property(x => x.SifreHash).HasMaxLength(128).IsRequired();
        });

        modelBuilder.Entity<Saha>(e =>
        {
            e.Property(x => x.Ad).HasMaxLength(100).IsRequired();
            e.Property(x => x.SaatlikUcret).HasPrecision(18, 2);
        });

        modelBuilder.Entity<Musteri>(e =>
        {
            e.Property(x => x.AdSoyad).HasMaxLength(100).IsRequired();
            e.Property(x => x.Telefon).HasMaxLength(20).IsRequired();
            e.Property(x => x.Email).HasMaxLength(100);
        });

        modelBuilder.Entity<Rezervasyon>(e =>
        {
            e.Property(x => x.Tutar).HasPrecision(18, 2);
            e.HasOne(x => x.Saha).WithMany(x => x.Rezervasyonlar).HasForeignKey(x => x.SahaId);
            e.HasOne(x => x.Musteri).WithMany(x => x.Rezervasyonlar).HasForeignKey(x => x.MusteriId);
            e.HasOne(x => x.OlusturanKullanici).WithMany().HasForeignKey(x => x.OlusturanKullaniciId)
                .OnDelete(DeleteBehavior.SetNull);
            e.HasIndex(x => new { x.SahaId, x.Tarih, x.BaslangicSaati });
        });

        modelBuilder.Entity<Urun>(e =>
        {
            e.Property(x => x.Ad).HasMaxLength(100).IsRequired();
            e.Property(x => x.Kategori).HasMaxLength(50);
            e.Property(x => x.BirimFiyat).HasPrecision(18, 2);
        });

        modelBuilder.Entity<Satis>(e =>
        {
            e.Property(x => x.ToplamTutar).HasPrecision(18, 2);
            e.HasOne(x => x.Musteri).WithMany(x => x.Satislar).HasForeignKey(x => x.MusteriId)
                .OnDelete(DeleteBehavior.SetNull);
            e.HasOne(x => x.Rezervasyon).WithMany(x => x.Satislar).HasForeignKey(x => x.RezervasyonId)
                .OnDelete(DeleteBehavior.SetNull);
            e.HasOne(x => x.SatisiYapanKullanici).WithMany().HasForeignKey(x => x.SatisiYapanKullaniciId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<SatisDetay>(e =>
        {
            e.Property(x => x.BirimFiyat).HasPrecision(18, 2);
            e.Ignore(x => x.AraToplam);
            e.HasOne(x => x.Satis).WithMany(x => x.Detaylar).HasForeignKey(x => x.SatisId);
            e.HasOne(x => x.Urun).WithMany(x => x.SatisDetaylari).HasForeignKey(x => x.UrunId);
        });

        modelBuilder.Entity<Odeme>(e =>
        {
            e.Property(x => x.Tutar).HasPrecision(18, 2);
            e.HasOne(x => x.Rezervasyon).WithMany(x => x.Odemeler).HasForeignKey(x => x.RezervasyonId)
                .OnDelete(DeleteBehavior.SetNull);
            e.HasOne(x => x.Satis).WithMany(x => x.Odemeler).HasForeignKey(x => x.SatisId)
                .OnDelete(DeleteBehavior.SetNull);
            e.HasOne(x => x.AlanKullanici).WithMany().HasForeignKey(x => x.AlanKullaniciId)
                .OnDelete(DeleteBehavior.SetNull);
        });
    }
}
