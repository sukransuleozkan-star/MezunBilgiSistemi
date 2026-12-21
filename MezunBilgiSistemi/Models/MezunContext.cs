// Entity Framework Core ORM kütüphanesi
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;

namespace MezunBilgiSistemi.Models
{
    // C# sınıfları ile MSSQL veritabanı arasındaki köprüyü kuran sınıf
    public class MezunContext : DbContext
    {
        // appsettings.json içindeki veritabanı bağlantı ayarlarını (Connection String) alan yapıcı metot
        public MezunContext(DbContextOptions<MezunContext> options) : base(options) { }

        // Veritabanında oluşturulacak tabloların tanımları (DbSet)
        public DbSet<Kullanici> Kullanicilar { get; set; }   // Ana kullanıcı/mezun tablosu
        public DbSet<Departman> Departmanlar { get; set; }   // 1. Yardımcı tablo (Bölümler)
        public DbSet<Sehir> Sehirler { get; set; }           // 2. Yardımcı tablo (Şehirler)
        public DbSet<Rol> Roller { get; set; }               // Yetki tablosu (Yönetici, Üye)

        // Neden eklendi: Entity Framework Core'un veritabanında Durumlar tablosunu oluşturup sorgulayabilmesi için
        public DbSet<Durum> Durumlar { get; set; }

        // Neden eklendi: Onaylanan kullanıcıların yüklediği belgeleri veritabanında saklamak için
        public DbSet<BelgeKaydi> Belgeler { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<BelgeKaydi>()
                .HasOne(b => b.Kullanici)
                .WithMany(k => k.Belgeler)
                .HasForeignKey(b => b.KullaniciId)
                .OnDelete(DeleteBehavior.Cascade);

            // Soft Delete sorgularının hızlanması için indeks
            modelBuilder.Entity<Kullanici>()
                .HasIndex(k => k.IsDeleted);
        }
    }
}