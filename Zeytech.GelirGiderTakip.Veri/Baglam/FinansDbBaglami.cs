using Microsoft.EntityFrameworkCore;
using Zeytech.GelirGiderTakip.Cekirdek.Modeller;

namespace Zeytech.GelirGiderTakip.Veri.Baglam;

/// <summary>
/// Ana veritabanı bağlamı
/// </summary>
public class FinansDbBaglami : DbContext
{
    public FinansDbBaglami(DbContextOptions<FinansDbBaglami> options) : base(options)
    {
    }

    // DbSet'ler
    public DbSet<Kullanici> Kullanicilar { get; set; }
    public DbSet<Kategori> Kategoriler { get; set; }
    public DbSet<Kasa> Kasalar { get; set; }
    public DbSet<ParaBirimi> ParaBirimleri { get; set; }
    public DbSet<DovizKuru> DovizKurlari { get; set; }
    public DbSet<Islem> Islemler { get; set; }
    public DbSet<Butce> Butceler { get; set; }
    public DbSet<Abonelik> Abonelikler { get; set; }
    public DbSet<Hedef> Hedefler { get; set; }

    public DbSet<AktiviteLog> AktiviteLoglari { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Kullanici konfigürasyonu
        modelBuilder.Entity<Kullanici>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.KullaniciAdi).IsRequired().HasMaxLength(50);
            entity.HasIndex(e => e.KullaniciAdi).IsUnique();
            entity.Property(e => e.SifreHash).IsRequired();
            entity.Property(e => e.TamAd).IsRequired().HasMaxLength(100);
            entity.Property(e => e.Eposta).HasMaxLength(100);
            entity.Property(e => e.Rol).HasMaxLength(20);
        });

        // AktiviteLog konfigürasyonu
        modelBuilder.Entity<AktiviteLog>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.IslemTipi).IsRequired().HasMaxLength(100);
            entity.Property(e => e.Detay).HasMaxLength(1000);
            
            entity.HasOne(e => e.Kullanici)
                  .WithMany()
                  .HasForeignKey(e => e.KullaniciId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        // Kategori konfigürasyonu
        modelBuilder.Entity<Kategori>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Ad).IsRequired().HasMaxLength(100);
            entity.Property(e => e.Tur).IsRequired().HasMaxLength(10);
            entity.Property(e => e.RenkKodu).HasMaxLength(7);
            
            entity.HasOne(e => e.Olusturan)
                  .WithMany()
                  .HasForeignKey(e => e.OlusturanId)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        // Kasa konfigürasyonu
        modelBuilder.Entity<Kasa>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Ad).IsRequired().HasMaxLength(100);
            entity.Property(e => e.Aciklama).HasMaxLength(500);
            
            entity.HasOne(e => e.Olusturan)
                  .WithMany()
                  .HasForeignKey(e => e.OlusturanId)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        // ParaBirimi konfigürasyonu
        modelBuilder.Entity<ParaBirimi>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Kod).IsRequired().HasMaxLength(3);
            entity.HasIndex(e => e.Kod).IsUnique();
            entity.Property(e => e.Sembol).HasMaxLength(5);
        });

        // DovizKuru konfigürasyonu
        modelBuilder.Entity<DovizKuru>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.ParaBirimiKodu).IsRequired().HasMaxLength(3);
            entity.Property(e => e.Kur).HasPrecision(18, 4);
            entity.Property(e => e.Kaynak).HasMaxLength(50);
        });

        // Islem konfigürasyonu
        modelBuilder.Entity<Islem>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Tur).IsRequired().HasMaxLength(10);
            entity.Property(e => e.Tutar).HasPrecision(18, 2);
            entity.Property(e => e.TutarTL).HasPrecision(18, 2);
            entity.Property(e => e.Aciklama).HasMaxLength(500);

            entity.HasIndex(e => e.IslemTarihi);
            entity.HasIndex(e => e.KasaId);
            entity.HasIndex(e => e.KategoriId);
            
            entity.HasOne(e => e.Kategori)
                  .WithMany()
                  .HasForeignKey(e => e.KategoriId)
                  .OnDelete(DeleteBehavior.Restrict);
            
            entity.HasOne(e => e.Kasa)
                  .WithMany()
                  .HasForeignKey(e => e.KasaId)
                  .OnDelete(DeleteBehavior.Restrict);
            
            entity.HasOne(e => e.ParaBirimi)
                  .WithMany()
                  .HasForeignKey(e => e.ParaBirimiId)
                  .OnDelete(DeleteBehavior.Restrict);
            
            entity.HasOne(e => e.Olusturan)
                  .WithMany()
                  .HasForeignKey(e => e.OlusturanId)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        // Butce konfigürasyonu
        modelBuilder.Entity<Butce>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.AylikLimit).HasPrecision(18, 2);
            
            entity.HasOne(e => e.Kategori)
                  .WithMany()
                  .HasForeignKey(e => e.KategoriId)
                  .OnDelete(DeleteBehavior.Restrict);
            
            entity.HasOne(e => e.Olusturan)
                  .WithMany()
                  .HasForeignKey(e => e.OlusturanId)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        // Abonelik konfigürasyonu
        modelBuilder.Entity<Abonelik>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Ad).IsRequired().HasMaxLength(100);
            entity.Property(e => e.Tutar).HasPrecision(18, 2);
            
            entity.HasOne(e => e.ParaBirimi)
                  .WithMany()
                  .HasForeignKey(e => e.ParaBirimiId)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(e => e.Kategori)
                  .WithMany()
                  .HasForeignKey(e => e.KategoriId)
                  .OnDelete(DeleteBehavior.Restrict);
            
            entity.HasOne(e => e.Kasa)
                  .WithMany()
                  .HasForeignKey(e => e.KasaId)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(e => e.Olusturan)
                  .WithMany()
                  .HasForeignKey(e => e.OlusturanId)
                  .OnDelete(DeleteBehavior.Restrict);
        });

        // Hedef konfigürasyonu
        modelBuilder.Entity<Hedef>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Ad).IsRequired().HasMaxLength(100);
            entity.Property(e => e.HedefTutar).HasPrecision(18, 2);
            
            entity.HasOne(e => e.ParaBirimi)
                  .WithMany()
                  .HasForeignKey(e => e.ParaBirimiId)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(e => e.Kasa)
                  .WithMany()
                  .HasForeignKey(e => e.KasaId)
                  .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(e => e.Olusturan)
                  .WithMany()
                  .HasForeignKey(e => e.OlusturanId)
                  .OnDelete(DeleteBehavior.Restrict);
        });


    }
}


