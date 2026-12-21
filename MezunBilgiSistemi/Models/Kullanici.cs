using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace MezunBilgiSistemi.Models
{
    // Sistemdeki mezunları ve yöneticileri tutan ana tablo modeli
    public class Kullanici
    {
        [Key] // Kullanıcının benzersiz kimlik numarası (Primary Key)
        public int KullaniciId { get; set; }

        [Required(ErrorMessage = "Ad Soyad alanı gereklidir.")] // Zorunlu metin alanı
        public string AdSoyad { get; set; } = string.Empty;

        [Required(ErrorMessage = "E-posta alanı gereklidir.")] // Zorunlu giriş/iletişim alanı
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Şifre alanı gereklidir.")] // Oturum açma şifresi
        public string Sifre { get; set; } = string.Empty;

        // Opsiyonel (?) kariyer bilgileri; boş bırakılabilir
        public string? CalistigiKurum { get; set; }
        public string? Unvan { get; set; }
        public int MezuniyetYili { get; set; } = 2023; // Varsayılan mezuniyet yılı

        // Neden eklendi: Mezunun giriş sonrası dolduracağı CV/bilgi formunda öğrenim durumunu (Önlisans / Lisans) tutmak için
        public string? OgrenimDurumu { get; set; }

        // Neden eklendi: İster dokümanına göre kayıt ilk oluştuğunda varsayılan onay durumunu "Beklemede" tutmak için
        [Required]
        public string OnayDurumu { get; set; } = "Beklemede"; // Beklemede | Onaylandı | Reddedildi

        // Neden eklendi: Yönetici kaydı reddettiğinde sebebini saklamak ve kullanıcı/rapor ekranlarında göstermek için
        public string? ReddetmeSebebi { get; set; }

        // Neden eklendi: Raporlarda başvuru/kayıt tarihi bilgisini gösterebilmek için
        public DateTime KayitTarihi { get; set; } = DateTime.Now;

        // Neden eklendi: Soft Delete (geçici silme) mekanizması ile kayıtları fiziksel silmeden gizlemek için
        public bool IsDeleted { get; set; } = false;

        // Neden eklendi: Kaydın ne zaman geçici olarak silindiğini takip etmek için
        public DateTime? DeletedAt { get; set; }

        // --- DURUM YARDIMCI TABLOSU İLİŞKİSİ (DURUMLAR: Yeni Giriş, Çalışıyor, İş Arıyor) ---
        // Neden eklendi: Kullanıcının durumunu ayrı bir lookup tablosunda (Durumlar) tutmak için
        public int? DurumId { get; set; }

        [ForeignKey("DurumId")]
        public virtual Durum? Durum { get; set; }

        // --- 1. YARDIMCI TABLO İLİŞKİSİ (DEPARTMANLAR) ---
        // Departmanlar tablosuna bağlanan Yabancı Anahtar (Foreign Key)
        public int? DepartmanId { get; set; }

        // Departman adına kod içinden erişmeyi sağlayan ilişki nesnesi
        public virtual Departman? Departman { get; set; }

        // --- 2. YARDIMCI TABLO İLİŞKİSİ (ŞEHİRLER) ---
        // Sehirler tablosuna bağlanan Yabancı Anahtar (Foreign Key)
        public int? SehirId { get; set; }

        // Şehir adına kod içinden erişmeyi sağlayan ilişki nesnesi
        public virtual Sehir? Sehir { get; set; }

        // --- YETKİ TABLOSU İLİŞKİSİ (ROLLER) ---
        // Roller tablosuna bağlanan Yabancı Anahtar (Foreign Key)
        public int? RolId { get; set; }

        // Kullanıcının yetki adını (Yönetici/Üye) okumayı sağlayan ilişki nesnesi
        public virtual Rol? Rol { get; set; }

        // Neden eklendi: Onaylanan kullanıcının yüklediği belgeleri tutan ilişki koleksiyonu
        public virtual ICollection<BelgeKaydi> Belgeler { get; set; } = new List<BelgeKaydi>();
    }
}